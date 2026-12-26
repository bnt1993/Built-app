using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using System.IO;
using System.Net;

namespace MailDesk
{
    public sealed class Engine
    {
        readonly object gate = new object();
        readonly Store disk;
        readonly State s;
        readonly string secret = Codec.Token();
        readonly Func<DateTime> clock;
        readonly bool desktop;
        readonly Action<Job,Store,Action> dispatch;
        public readonly Lan lan;
        public readonly string AdminUrl;
        public Func<string,string> ProbeSender;
        bool probing;
        public volatile bool outlookOpen;
        public volatile bool blocked;
        bool committing;
        const string Format = "yyyy-MM-dd'T'HH:mm:ss";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly Regex Email = new Regex(@"\A[A-Za-z0-9_+%-][A-Za-z0-9_.+%-]{0,63}@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)+\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
        public static string Stamp(DateTime date) { return date.ToString(Format,Inv); }
        static DateTime Parse(string value)
        {
            DateTime d;
            if (!DateTime.TryParseExact(value,new[]{Format,"yyyy-MM-dd'T'HH:mm"}, Inv,DateTimeStyles.None,out d))
                throw new Problem("Ngày giờ chưa hợp lệ.");
            return d;
        }
        static string Id() { return Guid.NewGuid().ToString("N"); }
        static string Field(string text, int max, string label, bool optional=false, bool multiline=false)
        {
            string v=(text??"").Trim();
            if (!optional && v.Length==0) throw new Problem("Cần nhập "+label+".");
            if (v.Length>max || v.Any(c=>Char.IsControl(c) && (!multiline || "\n\r\t".IndexOf(c)<0)))
                throw new Problem("Kiểm tra lại "+label+" (tối đa "+max+" ký tự).");
            return v;
        }
        static string[] Addresses(string list, int limit=20)
        {
            var a = (list??"").Split(new[]{',',';','\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                .Select(x=>x.Trim().ToLowerInvariant()).Where(x=>x!="").Distinct().ToArray();
            if (a.Length>limit || a.Any(x=>x.Length>254 || x.Contains("..") || x.Contains(".@") || !Email.IsMatch(x)))
                throw new Problem("Kiểm tra lại địa chỉ email. Ngăn cách bằng dấu chấm phẩy, tối đa "+limit+" địa chỉ.");
            return a;
        }
        static void Validate(Letter m, string allowed)
        {
            if (m==null) throw new Problem("Thiếu nội dung thư.");
            m.subject=Field(m.subject,180,"tiêu đề");
            m.body=Field(m.body,16000,"nội dung",false,true);
            var a=Addresses(m.to); var b=Addresses(m.cc); var c=Addresses(m.bcc);
            var all=a.Concat(b).Concat(c).ToArray();
            if (a.Length==0) throw new Problem("Cần có người nhận chính.");
            if (all.Length>20 || all.Distinct().Count()!=all.Length) throw new Problem("Tối đa 20 người nhận, không trùng giữa To, Cc và Bcc.");
            if (allowed!=null && all.Except(Addresses(allowed,100)).Any())
                throw new Problem("Có địa chỉ ngoài danh sách cho phép. Kiểm tra mục Cài đặt.");
            m.to=String.Join("; ",a); m.cc=String.Join("; ",b); m.bcc=String.Join("; ",c);
        }
        static void CheckAttachment(string name, byte[] data)
        {
            if (data.Length==0 || data.Length>8*1024*1024) throw new Problem("Tệp phải có dữ liệu và không quá 8 MB.");
            if (name==null || name.Length>110 || !Regex.IsMatch(name,@"\A[\p{L}\p{M}0-9_ ()-][\p{L}\p{M}0-9_ ().-]*\.(xlsx|pdf|png|jpg|jpeg|docx|csv|txt)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)
                || Regex.IsMatch(name,@"^(con|aux|nul|prn|com\d|lpt\d)\s*\.",RegexOptions.IgnoreCase))
                throw new Problem("Tên tệp không hợp lệ. Hỗ trợ XLSX, PDF, DOCX, PNG, JPG, CSV, TXT.");
            string ext=Path.GetExtension(name).ToLowerInvariant();
            Func<byte[],bool> starts=prefix=>data.Take(prefix.Length).SequenceEqual(prefix);
            bool valid = ext==".pdf" ? starts(new byte[]{37,80,68,70,45})
                : ext==".png" ? starts(new byte[]{137,80,78,71,13,10,26,10})
                : ext==".jpg" || ext==".jpeg" ? starts(new byte[]{255,216,255})
                : ext==".xlsx" || ext==".docx" ? starts(new byte[]{80,75,3,4})
                : !data.Contains((byte)0);
            if (!valid) throw new Problem("Nội dung tệp không khớp định dạng.");
        }
        public Engine(Store store, int port, Func<DateTime> now, Action<Job,Store,Action> send, bool isDesktop)
        {
            disk=store; clock=now; dispatch=send; desktop=isDesktop;
            AdminUrl="http://127.0.0.1:"+port+"/#"+secret;
            s=disk.Load();
            lan=new Lan(this);
            foreach (var j in s.jobs.Where(x=>x.state=="sending").ToList())
                Finish(j,"uncertain","Ứng dụng dừng khi đang xử lý. Kiểm tra Hộp thư đi và Thư đã gửi trước khi tạo lại.",clock());
            // A 1.0 sender check stopped before Send. Keep the original file, but require an explicit retry after upgrading.
            foreach (var j in s.jobs.Where(x=>x.state=="retry" && x.mode=="live" &&
                     x.message=="Không xác nhận được tài khoản Outlook. Đã dừng gửi.").ToList())
                Finish(j,"failed","Bản 1.0 chưa gọi lệnh gửi. Kiểm tra Outlook trong Cài đặt rồi chọn Thử lại một lần.",clock());
            Save();
            if (s.ip!="") {
                try { lan.Start(s.ip,s.pfx); } catch { lan.error="Không mở được LAN. Kiểm tra IP hoặc cổng 8744 rồi bật lại."; }
            }
        }
        void Save()
        {
            try { disk.Write(s); }
            catch {
                blocked=true;
                throw new Problem("Không lưu được dữ liệu. Đã dừng xử lý. Kiểm tra dung lượng đĩa và mở lại MailDesk.",503);
            }
            try { disk.Clean(s); } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        static readonly Access Owner = new Access { id="admin", name="Quản trị viên" };
        Access User(string bearer, bool local)
        {
            if (local) return Codec.Same(bearer,secret)?Owner:null;
            if (String.IsNullOrEmpty(bearer) || s.ip=="") return null;
            string hash=Codec.Hash(bearer);
            return s.users.FirstOrDefault(x=>Codec.Same(x.hash,hash));
        }
        public bool Authorized(string bearer,bool local) { lock(gate) return User(bearer,local)!=null; }
        object Snapshot(Access actor)
        {
            bool admin=actor==Owner;
            var jobs=s.jobs.Where(j=>admin || j.owner==actor.id).Select(j=>{
                if (admin) return j;
                var copy=j.Copy(); copy.mail=j.mail.Copy();
                copy.mail.bcc=""; copy.blob=null; copy.sender=""; return copy;
            }).ToList();
            var templates=s.templates.Where(t=>admin || t.published).Select(t=>{
                if (admin) return t;
                var copy=new Template {id=t.id,name=t.name,mail=t.mail.Copy(),published=true};
                copy.mail.bcc=""; return copy;
            }).ToList();
            SettingsView settings=null;
            if(admin) settings=new SettingsView {
                sender=s.sender, allowed=s.allowed, startup=desktop && Desktop.AutoStart(),
                ips=Lan.Addresses(), ip=s.ip, url=lan.Url, cert=lan.PublicCert, thumb=lan.Thumb, error=lan.error,
                users=s.users.Select(x=>new Access {id=x.id,name=x.name}).ToList()
            };
            return new SnapshotView { ok=true, admin=admin, user=actor.name, mode=s.mode, paused=s.paused,
                outlook=outlookOpen, now=Stamp(clock()), settings=settings, jobs=jobs, templates=templates };
        }
        byte[] CheckSender(string sender,string bearer,bool local)
        {
            string address;
            lock(gate) {
                if(User(bearer,local)!=Owner) throw new Problem("Chỉ quản trị viên trên máy chủ được kiểm tra Outlook.",403);
                if(blocked || committing || probing || ProbeSender==null) throw new Problem("Không thể kiểm tra ngay. Hãy thử lại sau.",503);
                var accounts=Addresses(sender,1);
                if(accounts.Length!=1) throw new Problem("Nhập địa chỉ gửi để kiểm tra.");
                address=accounts[0];
                probing=true;
            }
            try { return Codec.Encode(new Response{ok=true,message=ProbeSender(address)}); }
            finally { lock(gate) probing=false; }
        }

        public byte[] Handle(Request r,string bearer,bool local)
        {
            if(r!=null && r.action=="probe") return CheckSender(r.sender,bearer,local);
            lock(gate) {
                if(blocked) throw new Problem("Đã dừng do lỗi lưu trữ. Kiểm tra ổ đĩa và khởi động lại.",503);
                var actor=User(bearer,local);
                if (actor==null) throw new Problem("Phiên đã hết hạn. Mở lại từ khay hệ thống hoặc nhập mã truy cập.",401);
                if (r==null || r.action==null) throw new Problem("Thiếu thao tác.");
                if(r.action=="state") return Codec.Encode(Snapshot(actor));
                if(r.action=="trigger" || (actor==Owner && r.action=="enqueue"))
                    return Codec.Encode(Enqueue(r,actor));
                if(actor!=Owner) throw new Problem("Chỉ quản trị viên được phép thực hiện thao tác này.",403);
                object result=new Response {ok=true};
                switch(r.action) {
                    case "settings":
                        var addresses=Addresses(r.allowed,100);
                        var account=Addresses(r.sender,1);
                        if (r.mode!="live" && r.mode!="test") throw new Problem("Chế độ không hợp lệ.");
                        if (r.mode=="live" && (account.Length!=1 || addresses.Length==0))
                            throw new Problem("Nhập đúng tài khoản Outlook và danh sách người nhận trước khi bật gửi thật.");
                        string sender=account.FirstOrDefault()??"";
                        if ((s.mode!=r.mode || sender!=s.sender) && s.jobs.Any(j=>j.Pending()||j.state=="sending"))
                            throw new Problem("Hoàn tất hoặc hủy hàng đợi trước khi đổi chế độ hoặc tài khoản.");
                        string allowed=String.Join("; ",addresses);
                        if (r.mode=="live")
                            foreach(var j in s.jobs.Where(x=>x.Pending() || x.state=="sending")) Validate(j.mail,allowed);
                        if(desktop && r.startup!=Desktop.AutoStart()) Desktop.AutoStart(r.startup);
                        s.mode=r.mode; s.sender=sender; s.allowed=allowed;
                        break;
                    case "pause": s.paused=r.enabled; break;
                    case "template":
                        Validate(r.mail, r.enabled && s.mode=="live"?s.allowed:null);
                        if((r.mail.subject??"").Contains("{{ghichu}}")) throw new Problem("Chỉ dùng {{ghichu}} trong nội dung.");
                        string name=Field(r.name,64,"tên mẫu");
                        var template=s.templates.FirstOrDefault(t=>t.id==r.id);
                        if(template==null) {
                            if(!String.IsNullOrEmpty(r.id)) throw new Problem("Mẫu này đã bị xóa.");
                            if(s.templates.Count>=60) throw new Problem("Tối đa 60 mẫu thư.");
                            template=new Template{id=Id()}; s.templates.Insert(0,template);
                        }
                        template.name=name; template.mail=r.mail; template.published=r.enabled;
                        result=new Response {ok=true,id=template.id};
                        break;
                    case "delete": s.templates.RemoveAll(t=>t.id==r.id); break;
                    case "cancel":
                        var cancel=s.jobs.FirstOrDefault(j=>j.id==r.id && j.Pending());
                        if(cancel==null) throw new Problem("Thư đã được xử lý. Hãy làm mới danh sách.");
                        cancel.daily=false;
                        Finish(cancel,"canceled","Quản trị viên đã hủy.",clock());
                        break;
                    case "retry":
                        var previous=s.jobs.FirstOrDefault(j=>j.id==r.id && j.state=="failed");
                        if(previous==null || previous.mode!=s.mode || previous.sender!=s.sender)
                            throw new Problem("Chỉ thử lại được lỗi trước khi gửi với cùng tài khoản và chế độ.");
                        Validate(previous.mail,s.mode=="live"?s.allowed:null);
                        if(s.jobs.Count(x=>x.Pending())>=100) throw new Problem("Hàng đợi đã đầy.");
                        var retry=previous.Copy();
                        retry.id=Id(); retry.state="waiting"; retry.message="Thử lại thủ công";
                        retry.due=retry.originalDue=retry.created=Stamp(clock()); retry.finished=null;
                        retry.attempts=0; retry.daily=false;
                        previous.state="retried"; previous.blob=null; s.jobs.Insert(0,retry);
                        break;
                    case "lan":
                        if (r.enabled) {
                            if(!Lan.Addresses().Contains(r.ip)) throw new Problem("Chọn IP nội bộ của máy này.");
                            string pfx=r.ip==s.certIp?s.pfx:"";
                            try {
                                if(pfx=="") pfx=Lan.Certificate(r.ip);
                                lan.Start(r.ip,pfx);
                            } catch { throw new Problem("Không mở được HTTPS. Kiểm tra .NET Framework 4.8, IP và cổng 8744."); }
                            s.ip=s.certIp=r.ip; s.pfx=pfx;
                        } else { lan.Stop(); s.ip=""; s.users.Clear(); s.pfx=s.certIp=""; }
                        break;
                    case "grant":
                        if(s.ip=="" || lan.Url=="") throw new Problem("Bật LAN trước khi cấp mã.");
                        if(s.users.Count>=50) throw new Problem("Tối đa 50 mã.");
                        string label=Field(r.name,40,"tên nhân viên");
                        if(s.users.Any(u=>String.Equals(u.name,label,StringComparison.OrdinalIgnoreCase)) || label==Owner.name)
                            throw new Problem("Tên này đã được dùng.");
                        string token=Codec.Token();
                        s.users.Add(new Access {id=Id(),name=label,hash=Codec.Hash(token)});
                        result=new Response {ok=true,token=token};
                        break;
                    case "revoke": s.users.RemoveAll(u=>u.id==r.id); break;
                    default: throw new Problem("Thao tác không hợp lệ.");
                }
                Save();
                return Codec.Encode(result);
            }
        }
        object Enqueue(Request r,Access actor)
        {
            DateTime now=clock();
            if(!Regex.IsMatch(r.key??"",@"\A[a-zA-Z0-9_-]{12,96}\z")) throw new Problem("Cần mã yêu cầu duy nhất từ 12 đến 96 ký tự.");
            string key=actor.id+"/"+r.key;
            var known=s.keys.FirstOrDefault(k=>k.key==key);
            if(known!=null) return new Response {ok=true,id=known.id,duplicate=true};
            if (s.mode!=r.mode) throw new Problem("Chế độ đã thay đổi. Kiểm tra lại trước khi gửi.",409);
            if(s.jobs.Count(x=>x.Pending())>=100) throw new Problem("Hàng đợi đã đầy.");
            if(actor!=Owner && (s.keys.Count(k=>k.key.StartsWith(actor.id+"/") && Parse(k.created)>now.AddMinutes(-10))>=5
                || s.keys.Count(k=>k.key.StartsWith(actor.id+"/") && Parse(k.created)>now.AddDays(-1))>=30))
                throw new Problem("Đã đạt giới hạn gửi. Vui lòng thử lại sau.",429);
            DateTime due=String.IsNullOrEmpty(r.when)?now:Parse(r.when);
            if (due<now.AddMinutes(-1) || due>now.AddYears(1)) throw new Problem("Chọn giờ gửi từ hiện tại đến một năm tới.");
            Letter mail=r.mail;
            if(r.action=="trigger") {
                var template=s.templates.FirstOrDefault(t=>t.id==r.template && t.published);
                if(template==null) throw new Problem("Mẫu thư chưa được chia sẻ.");
                if(r.daily || !String.IsNullOrEmpty(r.when) || r.data!=null || r.mail!=null)
                    throw new Problem("Chỉ được kích hoạt mẫu thư đã duyệt.");
                mail=template.mail.Copy();
                string note=Field(r.note,1000,"ghi chú",true,true);
                if (note!="" && !mail.body.Contains("{{ghichu}}")) throw new Problem("Mẫu này không nhận ghi chú.");
                mail.body=mail.body.Replace("{{ghichu}}",note);
            }
            Validate(mail,s.mode=="live"?s.allowed:null);
            if (r.daily && String.IsNullOrEmpty(r.when)) throw new Problem("Chọn lần gửi đầu tiên.");
            var j=new Job {id=Id(), sender=s.sender, owner=actor.id, author=actor.name, state="waiting",
                mode=s.mode, created=Stamp(now), due=Stamp(due), originalDue=Stamp(due), mail=mail, daily=r.daily };
            if(r.data!=null || r.filename!=null) {
                byte[] raw;
                try { raw=Convert.FromBase64String(r.data??""); }
                catch(FormatException) { throw new Problem("Tệp không hợp lệ."); }
                CheckAttachment(r.filename,raw);
                if (r.daily) throw new Problem("Lịch hằng ngày chỉ áp dụng cho thư không đính kèm để tránh gửi báo cáo cũ.");
                disk.Attach(j,r.filename,raw);
            }
            s.keys.RemoveAll(k=>Parse(k.created)<now.AddDays(-30));
            s.keys.Add(new Receipt {key=key,id=j.id,created=j.created});
            s.jobs.Insert(0,j);
            Save();
            return new Response {ok=true,id=j.id,duplicate=false};
        }
        void Finish(Job j,string state,string message,DateTime now)
        {
            j.state=state; j.message=message; j.finished=Stamp(now);
            if (state!="failed") j.blob=null;
            if (j.daily && state!="uncertain") {
                DateTime next=Parse(j.originalDue).AddDays(1);
                while(next<=now) next=next.AddDays(1);
                var copy=j.Copy();
                copy.id=Id(); copy.state="waiting"; copy.created=Stamp(now); copy.finished=null;
                copy.due=copy.originalDue=Stamp(next); copy.attempts=0; copy.message=null;
                s.jobs.Insert(0,copy);
            }
            // Keep the last 300 completed jobs, independent of their creation order.
            var old=s.jobs.Where(x=>x.finished!=null).OrderByDescending(x=>x.finished).Skip(300).ToList();
            if (old.Count>0) s.jobs.RemoveAll(old.Contains);
        }
        public static string FormatText(string text,Job j)
        {
            DateTime date=Parse(j.originalDue);
            return text.Replace("{{ngay}}",date.ToString("dd/MM/yyyy",Inv))
                .Replace("{{gio}}",date.ToString("HH:mm",Inv)).Replace("{{ghichu}}","");
        }
        // Only called by the single STA worker. The durable claim precedes any Outlook operation.
        public void Tick()
        {
            Job j;
            lock(gate) {
                if (blocked || s.paused || committing || probing) return;
                DateTime now=clock();
                j=s.jobs.Where(x=>x.Pending() && Parse(x.due)<=now).OrderBy(x=>x.due).ThenBy(x=>x.created).FirstOrDefault();
                if (j==null) return;
                if (j.mode!=s.mode || j.sender!=s.sender || now-Parse(j.originalDue)>TimeSpan.FromHours(2)) {
                    Finish(j,"failed","Đã quá giờ hơn 2 tiếng hoặc cấu hình đã đổi. Không gửi tự động.",now);
                    Save(); return;
                }
                if (j.mode=="test") {
                    Finish(j,"simulated","Đã chạy thử. Không chuyển thư sang Outlook.",now); Save(); return;
                }
                Validate(j.mail,s.allowed);
                committing=true;
                j.state="sending"; j.attempts++;
                Save();
            }
            bool started=false, completed=false, permanent=false;
            string error="";
            try {
                dispatch(j,disk,delegate {started=true;});
                completed=true;
            } catch(Exception e) {
                permanent=e is Problem && ((Problem)e).Status==409;
                error=e is Problem?e.Message:"Lỗi Outlook (0x"+e.HResult.ToString("X8")+").";
            }
            lock(gate) {
                var now=clock();
                if (completed) Finish(j,"submitted","Đã chuyển cho Outlook. Xem Thư đã gửi hoặc Hộp thư đi để kiểm tra.",now);
                else if (started) Finish(j,"uncertain","Chưa rõ kết quả. Không tự gửi lại. Hãy kiểm tra trong Outlook. "+error,now);
                else if (!permanent && j.attempts<4) {
                    j.state="retry";
                    j.due=Stamp(now.AddSeconds(new[]{15,60,300}[j.attempts-1]));
                    j.message=error;
                }
                else Finish(j,"failed","Chưa gọi lệnh gửi. "+error,now);
                committing=false;
                Save();
            }
        }
    }
}

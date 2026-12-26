using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Net;
using System.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("MailDesk")]
[assembly: AssemblyDescription("Máy chủ thư nội bộ cho Outlook Classic")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace MailDesk
{
    public static class Outlook
    {
        public static bool IsOpen()
        {
            var instances=Process.GetProcessesByName("OUTLOOK");
            using(var current=Process.GetCurrentProcess()) {
                try { return instances.Any(p=>p.SessionId==current.SessionId); }
                catch(InvalidOperationException) { return false; }
                catch(System.ComponentModel.Win32Exception) { return false; }
                finally { foreach(var p in instances)p.Dispose(); }
            }
        }
        public static string Html(Job j)
        {
            string title=WebUtility.HtmlEncode(Engine.FormatText(j.mail.subject,j));
            string text=WebUtility.HtmlEncode(Engine.FormatText(j.mail.body,j))
                .Replace("\r\n","\n").Replace("\r","\n").Replace("\n","<br>");
            return "<html><body style='font:11pt Calibri,Arial;color:#182a45'><table width='100%' cellpadding='18' cellspacing='0'>"+
                "<tr><td bgcolor='#173955' style='font-size:15pt;color:white'><b>"+title+"</b></td></tr>"+
                "<tr><td bgcolor='#f4f8fb' style='line-height:1.55'>"+text+"</td></tr></table></body></html>";
        }
        // The count is the size of the entire profile, including accounts with no SMTP value.
        // Never treat an unreadable second account as a single-account profile.
        public static int MatchSender(IList<string> addresses,string requested)
        {
            if (String.IsNullOrWhiteSpace(requested)) throw new Problem("Nhập địa chỉ gửi trong Cài đặt.",409);
            int match=-1;
            for(int i=0;i<addresses.Count;i++) {
                if (!String.Equals((addresses[i]??"").Trim(),requested.Trim(),StringComparison.OrdinalIgnoreCase)) continue;
                if (match>=0) throw new Problem("Nhiều tài khoản Outlook cùng địa chỉ. Kiểm tra hồ sơ Outlook trước khi thử lại.",409);
                match=i;
            }
            if(match<0) throw new Problem("Không tìm thấy địa chỉ gửi trong Outlook Classic. Kiểm tra địa chỉ SMTP chính trong Cài đặt.",409);
            return match;
        }

        // Send() uses the session default. Only the sole verified account may rely on it.
        public static string BindSender(IList<string> addresses,string requested,Action<int> assign,Func<string> readBack)
        {
            int i=MatchSender(addresses,requested);
            if(addresses.Count>1) assign(i);
            return VerifyReadBack(addresses.Count,requested,readBack());
        }
        static string VerifyReadBack(int count,string requested,string actual)
        {
            if(actual==null && count==1)
                return "Đã xác minh tài khoản duy nhất trong Outlook. MailDesk sẽ dùng tài khoản mặc định này.";
            if(String.IsNullOrWhiteSpace(actual))
                throw new Problem("Outlook không trả về địa chỉ gửi trên thư mới. Kiểm tra tài khoản mặc định trong Outlook Classic.",409);
            if(!String.Equals(actual.Trim(),requested.Trim(),StringComparison.OrdinalIgnoreCase))
                throw new Problem("Outlook chọn tài khoản khác với địa chỉ đã nhập. Đã chặn gửi để tránh dùng sai hộp thư.",409);
            return "Đã xác minh đúng địa chỉ gửi trên thư mới trong Outlook Classic.";
        }

        static void AssignAccount(object item,object account)
        {
            // SendUsingAccount is an object reference. Force PROPERTYPUTREF rather than a value assignment.
            try {
                item.GetType().InvokeMember("SendUsingAccount",BindingFlags.PutRefDispProperty|BindingFlags.Public|BindingFlags.Instance,
                    null,item,new object[]{new DispatchWrapper(account)});
            } catch(Exception ex) {
                if (!(ex is COMException || ex is TargetInvocationException || ex is MissingMethodException || ex is ArgumentException)) throw;
                // Some Office dispatch implementations expose only the generic setter. Always check the result.
                item.GetType().InvokeMember("SendUsingAccount",BindingFlags.SetProperty|BindingFlags.Public|BindingFlags.Instance,
                    null,item,new object[]{account});
            }
        }

        // All COM operations stay on the desktop's STA. The probe never supplies a send callback.
        static string WithSender(string requested,Action<object,Func<object,object>,Action> prepare)
        {
            var refs=new List<object>();
            Func<object,object> hold=value=>{ if(value!=null)refs.Add(value); return value; };
            try {
                object app;
                try { app=Marshal.GetActiveObject("Outlook.Application"); }
                catch (COMException) {
                    if (!IsOpen()) throw new Problem("Mở Outlook Classic và đăng nhập trên máy chủ.");
                    app=Activator.CreateInstance(Type.GetTypeFromProgID("Outlook.Application",true));
                }
                dynamic outlook=hold(app);
                dynamic session=hold(outlook.Session);
                dynamic accounts=hold(session.Accounts);
                var profile=new List<object>();
                var addresses=new List<string>();
                int count=(int)accounts.Count;
                for(int n=1;n<=count;n++) {
                    object account=hold(accounts.Item(n));
                    profile.Add(account);
                    addresses.Add((string)((dynamic)account).SmtpAddress);
                }
                int index=MatchSender(addresses,requested);
                if ((int)((dynamic)profile[index]).AccountType==0 && (bool)session.Offline)
                    throw new Problem("Outlook đang ngoại tuyến.");
                object item=hold(outlook.CreateItem(0));
                Func<string> selected=delegate {
                    if ((int)accounts.Count!=count) throw new Problem("Danh sách tài khoản Outlook vừa thay đổi. Kiểm tra lại trong Cài đặt.",409);
                    object account=hold(((dynamic)item).SendUsingAccount);
                    return account==null ? null : ((string)((dynamic)account).SmtpAddress ?? "");
                };
                string status=BindSender(addresses,requested,i=>AssignAccount(item,profile[i]),selected);
                if(prepare!=null) prepare(item,hold,delegate {
                    // Check again after edits/attachments in case an add-in changed the sender.
                    string smtp=(string)((dynamic)profile[index]).SmtpAddress;
                    if (!String.Equals((smtp??"").Trim(),requested.Trim(),StringComparison.OrdinalIgnoreCase))
                        throw new Problem("Tài khoản Outlook đã thay đổi trong lúc soạn. Đã dừng gửi.",409);
                    VerifyReadBack(count,requested,selected());
                });
                return status;
            } finally {
                refs.Reverse();
                foreach(object value in refs) {
                    try { if(Marshal.IsComObject(value)) Marshal.ReleaseComObject(value); } catch {}
                }
            }
        }

        public static string Probe(string address)
        {
            return WithSender(address,null);
        }

        public static void Send(Job job, Store disk, Action beforeSend)
        {
            string folder=Path.Combine(disk.Root,"send-"+job.id);
            try {
                WithSender(job.sender,delegate(object item,Func<object,object> hold,Action verify) {
                    dynamic message=item;
                    message.To=job.mail.to;
                    if(job.mail.cc!="") message.CC=job.mail.cc;
                    if(job.mail.bcc!="") message.BCC=job.mail.bcc;
                    message.Subject=Engine.FormatText(job.mail.subject,job);
                    if(job.mail.styled) message.HTMLBody=Html(job);
                    else message.Body=Engine.FormatText(job.mail.body,job);
                    if (job.blob!=null) {
                        var filename=disk.Extract(job,folder);
                        dynamic attachments=hold(message.Attachments);
                        hold(attachments.Add(filename,1));
                    }
                    verify();
                    beforeSend();
                    message.Send();
                });
            } finally {
                try { if(Directory.Exists(folder)) Directory.Delete(folder,true); } catch {}
            }
        }
    }

    public static class Desktop
    {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        static string StartupCommand { get { return "\""+Application.ExecutablePath+"\" --tray"; } }
        public static bool AutoStart()
        {
            try { using(var key=Registry.CurrentUser.OpenSubKey(RunKey)) return key!=null && (string)key.GetValue("MailDesk")==StartupCommand; }
            catch { return false; }
        }
        public static void AutoStart(bool enabled)
        {
            try {
                using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                    if(enabled) key.SetValue("MailDesk",StartupCommand);
                    else key.DeleteValue("MailDesk",false);
                }
            } catch { throw new Problem("Windows không cho đổi chế độ tự khởi động. Giữ nguyên tùy chọn này."); }
        }
        static void Open(Engine e)
        {
            try { Process.Start(new ProcessStartInfo(e.AdminUrl){UseShellExecute=true}); }
            catch { MessageBox.Show("Không mở được trình duyệt mặc định.","MailDesk"); }
        }
        // An HTTP request must not run Outlook on a pool thread or hold the queue lock while waiting for the STA.
        static string RunProbe(Control dispatcher,string requested)
        {
            var task=new System.Threading.Tasks.TaskCompletionSource<string>();
            dispatcher.BeginInvoke((Action)delegate {
                if(task.Task.IsCompleted) return;
                try { task.TrySetResult(Outlook.Probe(requested)); }
                catch (Problem p) { task.TrySetException(p); }
                catch (Exception e) {
                    task.TrySetException(new Problem("Outlook không phản hồi như dự kiến (0x"+e.GetBaseException().HResult.ToString("X8")+"). Kiểm tra hộp thoại trong Outlook Classic."));
                }
            });
            try {
                if(task.Task.Wait(14000)) return task.Task.Result;
            } catch(AggregateException e) { throw e.GetBaseException(); }
            task.TrySetCanceled();
            throw new Problem("Outlook đang bận. Kiểm tra cửa sổ Outlook rồi thử lại.",503);
        }
        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            bool created;
            string id=System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            using (var notify=new EventWaitHandle(false, EventResetMode.AutoReset,@"Local\MailDesk-"+id,out created)) {
                if(!created) { notify.Set(); return; }
                var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MailDesk");
                try {
                    Directory.CreateDirectory(folder);
                    using(var lease=File.Open(Path.Combine(folder,"instance.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                    using(var icon=new NotifyIcon())
                    using(var menu=new ContextMenuStrip())
                    using(var dispatcher=new Control())
                    using(var timer=new System.Windows.Forms.Timer()) {
                        dispatcher.CreateControl();
                        var engine=new Engine(new Store(folder),8743,()=>DateTime.Now,Outlook.Send,true);
                        engine.ProbeSender=address=>RunProbe(dispatcher,address);
                        var server=new Server(engine,IPAddress.Loopback,8743,null);
                        server.Start();
                        menu.Items.Add("Mở MailDesk",null,(a,b)=>Open(engine));
                        menu.Items.Add("Thoát MailDesk",null,(a,b)=>Application.Exit());
                        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                        icon.Text="MailDesk • Outlook Classic"; icon.ContextMenuStrip=menu;
                        icon.DoubleClick+=(a,b)=>Open(engine);
                        icon.Visible=true;
                        int tick=0;
                        timer.Interval=1000;
                        timer.Tick+=(a,b)=>{
                            timer.Stop();
                            try {
                                if(notify.WaitOne(0)) Open(engine);
                                if(tick++%5==0) engine.outlookOpen=Outlook.IsOpen();
                                if(!engine.blocked) engine.Tick();
                            } catch {
                                engine.blocked=true;
                                icon.ShowBalloonTip(8000,"MailDesk đã tạm dừng","Kiểm tra dữ liệu và khởi động lại ứng dụng.",ToolTipIcon.Error);
                            } finally { timer.Start(); }
                        };
                        timer.Start();
                        if(!args.Contains("--tray")) Open(engine);
                        Application.Run();
                        timer.Stop(); icon.Visible=false;
                        server.Stop(); engine.lan.Stop();
                    }
                }
                catch(Exception ex) {
                    MessageBox.Show("Không khởi động được MailDesk. Kiểm tra cổng 8743, quyền truy cập thư mục dữ liệu và phiên đang mở.\n"+
                        folder+"\n"+ex.GetType().Name+" • 0x"+ex.HResult.ToString("X8"),"MailDesk",MessageBoxButtons.OK,MessageBoxIcon.Error);
                }
            }
        }
    }
}

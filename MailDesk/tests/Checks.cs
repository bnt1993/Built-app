using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using MailDesk;

// Run against the actual EXE, with a temporary data store and an injected fake Outlook adapter.
public class Checks
{
    static int assertions, calls;
    static DateTime now=new DateTime(2026,1,2,13,5,0);
    static string admin, folder, behavior="";
    static Store disk;
    static Engine service;
    static void Assert(bool ok,string tag)
    {
        if(!ok) throw new Exception(tag);
        assertions++;
    }
    static void Reject(Action action,int status=400)
    {
        try { action(); }
        catch(Problem ex) { Assert(ex.Status==status,ex.Message); return; }
        throw new Exception("Expected rejection: "+status);
    }
    static void Fake(Job job,Store store,Action before)
    {
        calls++;
        Assert(store.Load().jobs.Single(x=>x.id==job.id).state=="sending","durable claim");
        if(behavior=="sender mismatch") throw new Problem("sender mismatch",409);
        if(behavior=="unavailable") throw new Problem("Outlook closed");
        if(job.blob!=null) {
            string path=store.Extract(job,Path.Combine(folder,"send-test"));
            Assert(File.ReadAllText(path)=="Mẫu","attachment round trip");
        }
        before();
        if(behavior=="uncertain") throw new Exception();
    }
    static void Boot()
    {
        disk=new Store(folder);
        service=new Engine(disk,18743,()=>now,Fake,false);
        admin=service.AdminUrl.Split('#')[1];
    }
    static Response Post(Request r,string token=null)
    {
        return Codec.Decode<Response>(service.Handle(r,token??admin,token==null));
    }
    static SnapshotView Read(string token=null)
    {
        return Codec.Decode<SnapshotView>(service.Handle(new Request{action="state"},token??admin,token==null));
    }
    static Request Mail(string mode="live")
    {
        return new Request{action="enqueue",mode=mode,key=Codec.Token(),
            mail=new Letter{to="Test@example.org",subject="Bàn giao {{ngay}}",body="<b>hello</b> {{gio}}",styled=true}};
    }
    static void CheckHttp()
    {
        var probe=new TcpListener(IPAddress.Loopback,0);
        probe.Start();
        int port=((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        string root="http://127.0.0.1:"+port;
        var server=new Server(service,IPAddress.Loopback,port,null);
        server.Start();
        try {
            using(var web=new WebClient()) {
                web.Proxy=null;
                Assert(web.DownloadString(root+"/").Contains("MailDesk"),"embedded UI");
                Assert(web.DownloadString(root+"/app.js").Contains("function compose"),"embedded JS");
            }
            foreach (int expected in new[]{401,403,200}) {
                var req=(HttpWebRequest)WebRequest.Create(root+"/api");
                req.Proxy=null;req.ServicePoint.Expect100Continue=false;
                req.Method="POST"; req.ContentType="application/json"; req.Timeout=5000;
                req.Headers["Authorization"]="Bearer "+(expected==401?"wrong":admin);
                req.Headers["Origin"]=expected==403?"https://untrusted.example":root;
                var bytes=Encoding.UTF8.GetBytes("{\"action\":\"state\"}");
                req.ContentLength=bytes.Length;
                using(var output=req.GetRequestStream()) output.Write(bytes,0,bytes.Length);
                HttpWebResponse resp;
                try { resp=(HttpWebResponse)req.GetResponse(); }
                catch(WebException e) { resp=(HttpWebResponse)e.Response; }
                using(resp) Assert(resp!=null && (int)resp.StatusCode==expected,"HTTP "+expected);
            }
        } finally {server.Stop();}
    }
    static void CheckSender()
    {
        const string me="self@example.org", other="another@example.org";
        string[] single={me}, multi={other,me};
        int writes=0;
        Action<int> write=i=>{writes++;Assert(i==1,"SMTP match on second account");};
        var result=Outlook.BindSender(single," SELF@EXAMPLE.ORG ",write,()=>null);
        Assert(writes==0 && result.Contains("duy nhất"),"unset account on a new single-profile message");
        Outlook.BindSender(single,me,write,()=>" SELF@example.org ");
        Assert(writes==0,"do not change the single account");
        Reject(()=>Outlook.BindSender(single,other,write,()=>null),409);
        Reject(()=>Outlook.BindSender(single,me,write,()=>other),409);
        Reject(()=>Outlook.BindSender(single,me,write,()=>""),409);
        Reject(()=>Outlook.BindSender(new string[0],me,write,()=>null),409);
        Reject(()=>Outlook.BindSender(new[]{me,me},me,write,()=>me),409);
        Assert(writes==0,"never set an ambiguous mailbox");
        Outlook.BindSender(multi,me,write,()=>me);
        Reject(()=>Outlook.BindSender(multi,me,write,()=>null),409);
        Reject(()=>Outlook.BindSender(multi,me,write,()=>other),409);
        Reject(()=>Outlook.BindSender(new[]{null,me},me,write,()=>null),409);
        Assert(writes==4,"explicit binding for multi-account profiles");
        int probes=0;
        service.ProbeSender=value=>{probes++;return value;};
        var check=new Request{action="probe",sender=" SELF@example.org "};
        Reject(()=>Post(check,"unauthorized"),403);
        Reject(()=>Post(new Request{action="probe",sender=me+";"+other}),400);
        Assert(Post(check).message==me && probes==1 && calls==0 && Read().jobs.Count==0,"local probe never sends or enqueues");
    }
    static void CheckUpgrade()
    {
        var request=Mail();
        request.filename="Report.txt";request.data=Convert.ToBase64String(Encoding.UTF8.GetBytes("Mẫu"));
        string id=Post(request).id;
        var saved=disk.Load();
        var old=saved.jobs.Single(x=>x.id==id);
        old.state="retry";old.attempts=2;
        old.message="Không xác nhận được tài khoản Outlook. Đã dừng gửi.";
        disk.Write(saved);
        Boot();service.Tick();
        var recovered=Read().jobs.Single(x=>x.id==id);
        Assert(recovered.state=="failed" && recovered.blob!=null && calls==7,"old retries held with files");
        Post(new Request{action="retry",id=id});
        behavior="sender mismatch";service.Tick();
        var failed=Read().jobs.First();
        Assert(failed.state=="failed" && failed.attempts==1 && failed.blob==recovered.blob,"stop on a sender conflict");
        behavior="";
        Post(new Request{action="retry",id=failed.id});
        service.Tick();service.Tick();
        Assert(Read().jobs.First().state=="submitted" && calls==9,"one explicit retry with attachment");
        Reject(()=>Post(new Request{action="retry",id=failed.id}));
    }
    static void Test()
    {
        Boot();
        CheckHttp();
        CheckSender();
        Assert(Read().mode=="test" && !Read().paused && Read().admin,"safe defaults");
        Reject(()=>service.Handle(new Request{action="state"},"bad",true),401);
        var test=Mail("test"); var first=Post(test);
        Assert(Post(test).duplicate,"duplicate request");
        Boot();
        Assert(Post(test).id==first.id,"durable idempotency");
        service.Tick();
        Assert(Read().jobs.First().state=="simulated" && calls==0,"dry run");
        var settings=new Request{action="settings",mode="live",sender="test@example.org",allowed="test@example.org;second@example.org"};
        Post(settings);
        Reject(()=>Post(Mail("test")),409);
        var bad=Mail();bad.mail.cc="other@example.org"; Reject(()=>Post(bad));
        bad.mail.cc="";bad.mail.bcc="third@example.org"; Reject(()=>Post(bad));
        bad.mail.bcc=bad.mail.to; Reject(()=>Post(bad));
        bad.mail.bcc="";bad.mail.subject="a\r\nBCC: a"; Reject(()=>Post(bad));
        bad=Mail();bad.mail.to="a@b"; Reject(()=>Post(bad));
        bad=Mail();bad.filename="..\\evil.pdf";bad.data="YWJj";Reject(()=>Post(bad));
        bad.filename="a.png";Reject(()=>Post(bad));
        bad.filename="a.exe";Reject(()=>Post(bad));
        var ok=Mail(); ok.filename="Ghi chú.txt";ok.data=Convert.ToBase64String(Encoding.UTF8.GetBytes("Mẫu"));
        Post(ok);service.Tick();
        Assert(calls==1 && Read().jobs.First().state=="submitted","normal submission");
        Assert(Outlook.Html(Read().jobs.First()).Contains("&lt;b&gt;hello&lt;/b&gt; 13:05"),"encoded HTML");
        Assert(!Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(folder,"maildesk.dat"))).Contains("example.org"),"encrypted storage");
        var daily=Mail(); daily.when=Engine.Stamp(now.AddHours(1));daily.daily=true;
        Post(daily);
        Reject(()=>Post(new Request{action="settings",mode="test"}));
        service.Tick();Assert(calls==1,"not due");
        Post(new Request{action="pause",enabled=true}); now=now.AddHours(1);
        service.Tick(); Assert(calls==1,"paused");
        Post(new Request{action="pause"});service.Tick();
        var next=Read().jobs.First();
        Assert(calls==2 && next.daily && next.due==Engine.Stamp(now.AddDays(1)),"next day");
        Post(new Request{action="cancel",id=next.id});
        Assert(!Read().jobs.Any(x=>x.Pending()),"cancel recurrence");
        behavior="unavailable";Post(Mail());
        foreach(int delta in new[]{15,60,300}) {
            service.Tick();Assert(Read().jobs.First().due==Engine.Stamp(now.AddSeconds(delta)),"backoff");
            now=now.AddSeconds(delta);
        }
        service.Tick();Assert(Read().jobs.First().state=="failed","capped");
        behavior="uncertain";
        var retry=new Request{action="retry",id=Read().jobs.First().id};
        Post(retry);Reject(()=>Post(retry));service.Tick();service.Tick();
        Assert(Read().jobs.First().state=="uncertain" && calls==7,"never retry post-send");
        Post(Mail());now=now.AddHours(3);service.Tick();
        Assert(calls==7 && Read().jobs.First().state=="failed","stale mail");
        var state=disk.Load(); state.jobs[0].state="sending";state.jobs[0].finished=null;
        string user=Codec.Token();
        state.ip="127.0.0.1"; // Invalid LAN binding, so the test never starts a LAN listener.
        state.users.Add(new Access{id="op",name="Operator",hash=Codec.Hash(user)});
        disk.Write(state);Boot();service.Tick();
        Assert(Read().jobs.First().state=="uncertain"&&calls==7,"interrupted dispatch");
        Assert(!Read(user).admin&&Read(user).settings==null&&!Read(user).jobs.Any(),"operator privacy");
        Reject(()=>Post(Mail(),user),403);Reject(()=>Post(settings,user),403);
        CheckUpgrade();
        service.ProbeSender=_=>{throw new Exception("operator must not probe");};
        Reject(()=>Post(new Request{action="probe",sender="self@example.org"},user),403);
        var template=Mail().mail;template.bcc="second@example.org";template.body="Note {{ghichu}}";
        var t=Post(new Request{action="template",name="Kho",mail=template,enabled=true});
        Assert(Read(user).templates.Single().mail.bcc=="","private bcc");
        var trigger=new Request{action="trigger",mode="live",key=Codec.Token(),template=t.id,note="Demo",mail=bad.mail};
        Reject(()=>Post(trigger,user));trigger.mail=null;
        Assert(Post(trigger,user).ok&&Post(trigger,user).duplicate,"trigger once");
        Assert(Read(user).jobs.Single().mail.bcc=="" && Read().jobs.First().mail.bcc=="second@example.org","protected mail");
        for(int n=0;n<4;n++) { trigger.key=Codec.Token();Post(trigger,user); }
        trigger.key=Codec.Token(); Reject(()=>Post(trigger,user),429);
        Post(new Request{action="revoke",id="op"});
        Reject(()=>Read(user),401);
        Assert(!Lan.Private(System.Net.IPAddress.Loopback) && Lan.Private(System.Net.IPAddress.Parse("10.0.0.9")),"LAN IP range");
        if(Environment.OSVersion.Platform==PlatformID.Win32NT) {
            string pfx=Lan.Certificate("192.168.1.100");
            using (var c=new X509Certificate2(Convert.FromBase64String(pfx),"",X509KeyStorageFlags.UserKeySet))
                Assert(c.HasPrivateKey && c.NotAfter>DateTime.Now,"Windows TLS certificate");
        }
        Console.WriteLine("PASS: "+assertions+" checks. No Outlook calls.");
    }
    public static void Main()
    {
        folder=Path.Combine(Path.GetTempPath(),"md-checks-"+Guid.NewGuid().ToString("N"));
        try { Test(); }
        finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
    }
}

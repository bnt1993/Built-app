using System;
using System.IO;
using System.Net;
using System.Threading;
using MailDesk;

// Loopback-only test process. Cannot dispatch real email.
public static class Host
{
    public static void Main(string[] args)
    {
        string dir=Path.Combine(Path.GetTempPath(),"md-"+Guid.NewGuid().ToString("N"));
        try {
            int port=Int32.Parse(args[0]);
            var engine=new Engine(new Store(dir),port,()=>DateTime.Now,
                (job,store,before)=>{throw new Problem("Test host: no Outlook.");},false);
            engine.ProbeSender=address=>{
                if(address!="test@example.org") throw new Problem("Tài khoản thử nghiệm không khớp.",409);
                return "Đã xác minh tài khoản mô phỏng.";
            };
            var server=new Server(engine,IPAddress.Loopback,port,null);
            server.Start();
            Console.WriteLine(engine.AdminUrl);
            for (int n=0;n<2700;n++) { engine.Tick(); Thread.Sleep(500); }
        } finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Net.NetworkInformation;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Authentication;
using System.Reflection;

namespace MailDesk
{
    public sealed class Lan
    {
        readonly Engine engine;
        Server server;
        public string Url="", PublicCert="", Thumb="", error="";
        public Lan(Engine service) { engine=service; }
        public static bool Private(IPAddress ip)
        {
            byte[] a=ip.GetAddressBytes();
            return a.Length==4 && (a[0]==10 || (a[0]==192 && a[1]==168) || (a[0]==172 && a[1]>=16 && a[1]<32));
        }
        public static string[] Addresses()
        {
            return NetworkInterface.GetAllNetworkInterfaces().Where(i=>i.OperationalStatus==OperationalStatus.Up)
                .SelectMany(i=>i.GetIPProperties().UnicastAddresses).Where(a=>Private(a.Address))
                .Select(a=>a.Address.ToString()).Distinct().ToArray();
        }
        public static string Certificate(string ip)
        {
            using (var rsa=new RSACng(2048)) {
                var request=new CertificateRequest("CN="+ip,rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
                var san=new SubjectAlternativeNameBuilder();
                san.AddIpAddress(IPAddress.Parse(ip));
                request.CertificateExtensions.Add(san.Build());
                request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,true));
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                    new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
                using (var cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddDays(365)))
                    return Convert.ToBase64String(cert.Export(X509ContentType.Pfx,""));
            }
        }
        public void Start(string ip,string pfx)
        {
            if (!Addresses().Contains(ip)) throw new InvalidOperationException();
            string url="https://"+ip+":8744/";
            if (server!=null && Url==url) return;
            var cert=new X509Certificate2(Convert.FromBase64String(pfx),"",X509KeyStorageFlags.UserKeySet);
            if (!cert.HasPrivateKey || cert.NotAfter<=DateTime.Now) throw new InvalidOperationException();
            var next=new Server(engine,IPAddress.Parse(ip),8744,cert);
            next.Start();
            Stop();
            server=next;
            PublicCert=Convert.ToBase64String(cert.RawData);
            using(var hash=SHA256.Create()) Thumb=Codec.Hex(hash.ComputeHash(cert.RawData));
            Url=url;
        }
        public void Stop()
        {
            if(server!=null) server.Stop();
            server=null; Url=PublicCert=Thumb=error="";
        }
    }

    // Small, single-request HTTP/1.1 endpoint. No filesystem routes, cookies, proxies or keep-alive.
    public sealed class Server
    {
        readonly Engine engine;
        readonly TcpListener listener;
        readonly X509Certificate2 cert;
        readonly string host;
        readonly Semaphore slots=new Semaphore(12,12);
        volatile bool running;
        readonly Dictionary<string,byte[]> assets=new Dictionary<string,byte[]>();
        static readonly Encoding ascii=Encoding.ASCII;
        public Server(Engine engine,IPAddress bind,int port,X509Certificate2 tls)
        {
            this.engine=engine;
            if ((tls==null && !IPAddress.IsLoopback(bind)) || (tls!=null && !Lan.Private(bind))) throw new ArgumentException();
            cert=tls; host=bind+":"+port;
            listener=new TcpListener(bind,port);
            listener.ExclusiveAddressUse=true;
            foreach (string name in new[]{"index.html","style.css","app.js","mark.svg"}) {
                using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                using(var buffer=new MemoryStream()) {
                    input.CopyTo(buffer); assets["/"+name]=buffer.ToArray();
                }
            }
        }
        public void Start()
        {
            listener.Start(24);
            running=true;
            var thread=new Thread(Accept){IsBackground=true}; thread.Start();
        }
        public void Stop() { running=false; listener.Stop(); }
        void Accept()
        {
            while (running) {
                try {
                    TcpClient client=listener.AcceptTcpClient();
                    if (!slots.WaitOne(0)) { client.Close(); continue; }
                    ThreadPool.QueueUserWorkItem(delegate {
                        try { Serve(client); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
                        finally { client.Close(); slots.Release(); }
                    });
                } catch (SocketException) { if (running) Thread.Sleep(250); }
                  catch (ObjectDisposedException) { break; }
                  catch (InvalidOperationException) { break; }
            }
        }
        void Serve(TcpClient c)
        {
            c.ReceiveTimeout=15000; c.SendTimeout=15000;
            IPAddress remote=((IPEndPoint)c.Client.RemoteEndPoint).Address;
            bool local=cert==null;
            if (local?!IPAddress.IsLoopback(remote):!Lan.Private(remote)) return;
            Stream stream=c.GetStream();
            using(var deadline=new Timer(_=>c.Close(),null,45000,Timeout.Infinite)) {
                if(!local) {
                    var ssl=new SslStream(stream,false);
                    ssl.AuthenticateAsServer(cert,false,SslProtocols.Tls12,false);
                    stream=ssl;
                }
                using(stream) {
                    try { Respond(new BufferedStream(stream,16384),stream,local); }
                    catch(Problem e) { Write(stream,e.Status,"application/json",Codec.Encode(new Response {error=e.Message})); }
                    catch(Exception) { Write(stream,500,"application/json",Codec.Encode(new Response {error="Không thể xử lý. Kiểm tra quyền ghi dữ liệu và cấu hình máy."})); }
                }
            }
        }
        static void Write(Stream stream,int status,string type,byte[] body)
        {
            string headers="HTTP/1.1 "+status+(status==200?" OK":" Error")+"\r\nConnection: close\r\nCache-Control: no-store\r\n"+
                "Content-Security-Policy: default-src 'self'; frame-ancestors 'none'; object-src 'none'; form-action 'none'; base-uri 'none'; img-src 'self' data:\r\n"+
                "X-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\n"+
                "Cross-Origin-Resource-Policy: same-origin\r\nContent-Type: "+type+"; charset=utf-8\r\nContent-Length: "+body.Length+"\r\n\r\n";
            var bytes=ascii.GetBytes(headers);
            stream.Write(bytes,0,bytes.Length); stream.Write(body,0,body.Length); stream.Flush();
        }
        void Respond(Stream input,Stream output,bool local)
        {
            var buffer=new byte[16384];
            int size=0;
            while(true) {
                int b=input.ReadByte();
                if (b<0) return;
                if (size==buffer.Length || b>126 || (b<32 && b!=13 && b!=10)) throw new Problem("HTTP");
                buffer[size++]=(byte)b;
                if(size>=4 && b==10 && buffer[size-2]==13 && buffer[size-3]==10 && buffer[size-4]==13) break;
            }
            string[] lines=ascii.GetString(buffer,0,size-4).Split(new[]{"\r\n"},StringSplitOptions.None);
            string[] request=lines[0].Split(' ');
            if(request.Length!=3 || request[2]!="HTTP/1.1") throw new Problem("HTTP");
            var h=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string line in lines.Skip(1)) {
                int p=line.IndexOf(':');
                if (p<1 || h.ContainsKey(line.Substring(0,p))) throw new Problem("HTTP");
                h.Add(line.Substring(0,p),line.Substring(p+1).Trim());
            }
            Func<string,string> get=key=>h.ContainsKey(key)?h[key]:"";
            if(get("Host")!=host || h.ContainsKey("Transfer-Encoding") ||
               (h.ContainsKey("Origin") && get("Origin")!=(local?"http://":"https://")+host))
                throw new Problem("Nguồn yêu cầu không hợp lệ.",403);
            string path=request[1]=="/"?"/index.html":request[1];
            if(request[0]=="GET" && assets.ContainsKey(path)) {
                Write(output,200,path.EndsWith(".js")?"text/javascript":path.EndsWith(".css")?"text/css":
                    path.EndsWith(".svg")?"image/svg+xml":"text/html",assets[path]); return;
            }
            if(request[0]!="POST" || path!="/api") throw new Problem("Không tìm thấy.",404);
            string auth=get("Authorization");
            if(!auth.StartsWith("Bearer ",StringComparison.Ordinal) || !engine.Authorized(auth.Substring(7),local))
                throw new Problem("Phiên truy cập đã hết hạn hoặc mã không hợp lệ.",401);
            int length;
            if(get("Content-Type").Split(';')[0]!="application/json" || !Int32.TryParse(get("Content-Length"),out length)
                 || length<=0 || length>(local?12*1024*1024:16384)) throw new Problem("Kiểm tra loại hoặc kích thước dữ liệu.",413);
            byte[] data=new byte[length];
            for(int done=0;done<length;) {
                int count=input.Read(data,done,length-done); if(count==0) return;
                done+=count;
            }
            Request r;
            try { r=Codec.Decode<Request>(data); } catch { throw new Problem("JSON không hợp lệ."); }
            if (!running) return;
            Write(output,200,"application/json",engine.Handle(r,auth.Substring(7),local));
        }
    }
}

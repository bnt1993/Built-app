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
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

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
        // All Outlook objects are acquired and released on one WinForms STA with a message loop.
        public static void Send(Job job, Store disk, Action beforeSend)
        {
            var refs=new List<object>();
            Func<object,object> hold=value=>{ refs.Add(value); return value; };
            string folder=Path.Combine(disk.Root,"send-"+job.id);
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
                object sender=null;
                for(int n=1;n<=(int)accounts.Count;n++) {
                    dynamic account=hold(accounts.Item(n));
                    if(String.Equals((string)account.SmtpAddress,job.sender,StringComparison.OrdinalIgnoreCase)) {
                        sender=account; break;
                    }
                }
                if(sender==null) throw new Problem("Không tìm thấy tài khoản gửi đã chọn trong Outlook Classic.");
                if ((int)((dynamic)sender).AccountType==0 && (bool)session.Offline)
                    throw new Problem("Outlook đang ngoại tuyến.");
                dynamic message=hold(outlook.CreateItem(0));
                message.SendUsingAccount=sender;
                dynamic selected=hold(message.SendUsingAccount);
                if(selected==null || !String.Equals((string)selected.SmtpAddress,job.sender,StringComparison.OrdinalIgnoreCase))
                    throw new Problem("Không xác nhận được tài khoản Outlook. Đã dừng gửi.");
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
                beforeSend();
                message.Send();
            }
            finally {
                refs.Reverse();
                foreach(object value in refs) {
                    try { if(value!=null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value); } catch {}
                }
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
                    using(var timer=new System.Windows.Forms.Timer()) {
                        var engine=new Engine(new Store(folder),8743,()=>DateTime.Now,Outlook.Send,true);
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

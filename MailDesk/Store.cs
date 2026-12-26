using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;

namespace MailDesk
{
    public sealed class Request
    {
        public string action, id, key, sender, allowed, mode, ip, name, template, note, when;
        public bool daily, enabled, startup;
        public Letter mail;
        public string filename, data;
    }
    public sealed class Letter
    {
        public string to, cc, bcc, subject, body;
        public bool styled;
        public Letter Copy() { return (Letter)MemberwiseClone(); }
    }
    public sealed class Template
    {
        public string id, name;
        public Letter mail;
        public bool published;
    }
    public sealed class Job
    {
        public string id, owner, author, sender, mode, state, created, due, originalDue, finished, message;
        public string filename, blob;
        public int bytes, attempts;
        public bool daily;
        public Letter mail;
        public Job Copy() { return (Job)MemberwiseClone(); }
        public bool Pending() { return state == "waiting" || state == "retry"; }
    }
    public sealed class Access
    {
        public string id, name, hash;
    }
    public sealed class Receipt
    {
        public string key, id, created;
    }
    public sealed class State
    {
        public int version = 1;
        public string sender = "", allowed = "", mode = "test", ip = "", pfx = "", certIp = "";
        public bool paused;
        public List<Template> templates = new List<Template>();
        public List<Job> jobs = new List<Job>();
        public List<Access> users = new List<Access>();
        public List<Receipt> keys = new List<Receipt>();
    }
    public sealed class SettingsView
    {
        public string sender, allowed, ip, url, cert, thumb, error;
        public bool startup;
        public string[] ips;
        public List<Access> users;
    }
    public sealed class SnapshotView
    {
        public bool ok, admin, paused, outlook;
        public string user, mode, now;
        public SettingsView settings;
        public List<Job> jobs;
        public List<Template> templates;
    }
    public sealed class Response
    {
        public bool ok, duplicate;
        public string id, token, error, message;
    }
    public sealed class Problem : Exception
    {
        public int Status;
        public Problem(string reason, int status = 400) : base(reason) { Status = status; }
    }
    public static class Codec
    {
        public static byte[] Encode(object value)
        {
            using (var ms = new MemoryStream()) {
                new DataContractJsonSerializer(value.GetType()).WriteObject(ms, value);
                return ms.ToArray();
            }
        }
        public static T Decode<T>(byte[] data)
        {
            using (var ms = new MemoryStream(data))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(ms);
        }
        public static string Token()
        {
            var bytes = new byte[32];
            using (var g = RandomNumberGenerator.Create()) g.GetBytes(bytes);
            return Hex(bytes);
        }
        public static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
        public static string Hash(string value)
        {
            using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
        public static bool Same(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int r = 0;
            for (int i=0; i<a.Length; i++) r |= a[i] ^ b[i];
            return r == 0;
        }
    }
    // Only this Windows user can decrypt the state and attachment files.
    public sealed class Store
    {
        public readonly string Root;
        readonly string path;
        static readonly byte[] Salt = Encoding.UTF8.GetBytes("MailDesk/v1");
        public Store(string root)
        {
            Root = root;
            Directory.CreateDirectory(Root);
            path = Path.Combine(root, "maildesk.dat");
            if (File.Exists(path+".tmp")) File.Delete(path+".tmp");
            foreach (string dir in Directory.GetDirectories(Root, "send-*")) {
                Guid id;
                if (Guid.TryParseExact(Path.GetFileName(dir).Substring(5),"N",out id))
                    try { Directory.Delete(dir, true); } catch (IOException) { }
            }
        }
        static byte[] Protect(byte[] data)
        {
            return ProtectedData.Protect(data, Salt, DataProtectionScope.CurrentUser);
        }
        static byte[] Open(string file)
        {
            return ProtectedData.Unprotect(File.ReadAllBytes(file), Salt, DataProtectionScope.CurrentUser);
        }
        public State Load()
        {
            if (!File.Exists(path)) return new State();
            State s = Codec.Decode<State>(Open(path));
            if (s == null || s.version != 1) throw new InvalidDataException();
            return s;
        }
        public void Write(State s)
        {
            var tmp = path + ".tmp";
            byte[] bytes = Protect(Codec.Encode(s));
            using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) {
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }
        public void Attach(Job j, string name, byte[] data)
        {
            j.blob = Guid.NewGuid().ToString("N");
            j.filename = name;
            j.bytes = data.Length;
            File.WriteAllBytes(Path.Combine(Root, j.blob+".bin"), Protect(data));
        }
        public string Extract(Job j, string directory)
        {
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, j.filename);
            File.WriteAllBytes(file, Open(Path.Combine(Root, j.blob+".bin")));
            return file;
        }
        public void Clean(State s)
        {
            var active = new HashSet<string>(s.jobs.Where(j=>j.blob!=null).Select(j=>j.blob));
            foreach (string file in Directory.GetFiles(Root,"*.bin"))
            {
                Guid id;
                string key=Path.GetFileNameWithoutExtension(file);
                if (Guid.TryParseExact(key,"N",out id) && !active.Contains(key)) File.Delete(file);
            }
        }
    }
}

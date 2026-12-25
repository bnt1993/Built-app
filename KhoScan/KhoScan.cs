using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using System.Collections.Generic;

[assembly: AssemblyTitle("KhoScan")]
[assembly: AssemblyProduct("KhoScan")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

internal static class KhoScan {
    static IEnumerable<string> Browsers() {
        string[] roots = {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
        foreach (string browser in new string[] { @"Microsoft\Edge\Application\msedge.exe", @"Google\Chrome\Application\chrome.exe" })
            foreach (string root in roots)
                if (!String.IsNullOrEmpty(root)) yield return Path.Combine(root, browser);
    }

    [STAThread]
    static int Main(string[] args) {
        bool test = args.Length == 1 && args[0] == "--check";
        try {
            string html = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "KhoScan.html");
            if (!File.Exists(html)) throw new FileNotFoundException("Không tìm thấy KhoScan.html. Hãy cài lại ứng dụng.");
            string url = new Uri(html).AbsoluteUri;
            foreach (string browser in Browsers()) {
                if (!File.Exists(browser)) continue;
                if (test) return 0;
                var launch = new ProcessStartInfo(browser, "--app=\"" + url + "\" --window-size=1280,880");
                launch.UseShellExecute = false;
                Process.Start(launch);
                return 0;
            }
            throw new InvalidOperationException("Vui lòng cài Microsoft Edge hoặc Google Chrome để dùng KhoScan.");
        } catch (Exception e) {
            if (!test) MessageBox.Show(e.Message, "KhoScan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}

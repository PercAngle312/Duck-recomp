using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

// Compile this class separately into a scratch folder as a small stand-in for
// DuckDodgers.exe. Never build over a real game executable.
internal static class StubGame {
    static int Main(string[] args) {
        if (args.Length != 1 || !File.Exists(args[0]) || !File.Exists(@"userdata\graphics.json")) return 1;
        Console.WriteLine("valid argument");
        Console.Error.WriteLine("valid stderr");
        return 0;
    }
}

internal static class TestProcess {
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.SetEnvironmentVariable("DUCK_USER_DATA",null);
        Session session = new Session(AppDomain.CurrentDomain.BaseDirectory);
        session.rom = Path.GetFullPath(args[0]);
        if (!Session.Supported(session.rom) || !session.HasGame)
            throw new Exception("Pass a verified USA .z64 and build the test process first.");
        using (var form = new Launcher(session)) {
            form.Opacity = 0;
            form.ShowInTaskbar = false;
            form.Show();
            bool hidden=false;
            form.VisibleChanged+=delegate{if(!form.Visible)hidden=true;};
            for(int i=0;i<2;i++) {
                hidden=false;
                form.AcceptButton.PerformClick();
                Stopwatch timeout = Stopwatch.StartNew();
                while(!hidden && timeout.ElapsedMilliseconds<15000){Application.DoEvents();Thread.Sleep(10);}
                if(!hidden) throw new Exception("Failed to hide the launcher.");
                while(!form.Visible && timeout.ElapsedMilliseconds < 20000) {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }
                if(!form.Visible) throw new Exception("Failed to restore the launcher.");
                string log = File.ReadAllText(session.Log);
                if(!log.Contains("valid argument") || !log.Contains("valid stderr")) throw new Exception("Logging failed.");
            }
            form.Close();
        }
        Console.WriteLine("OK  two launches, path quoting, game working directory, graphics config, stdout, stderr, exit and recovery");
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

internal static class TestLauncher {
    static void Check(bool condition, string name) {
        if (!condition) throw new Exception("Failed: " + name);
        Console.WriteLine("OK  " + name);
    }

    static void CheckSettings(string temp) {
        string file = Path.Combine(temp,"graphics.json");
        var a = GraphicsOptions.Read(file);
        Check(a.width == 1280 && a.height == 720 && a.vsync && a.fps == 0, "default settings");
        File.WriteAllText(file,"{\"window_width\":99999,\"render_fps\":77,\"custom\":42}");
        var b = GraphicsOptions.Read(file);
        Check(b.width == 1280 && b.fps == 0, "out of range values");
        b.width = 1920; b.height = 1080; b.fps = 3; b.msaa = 2; b.fullscreen = true; b.scale = 4;
        b.Write(file);
        var m = SettingsStore.Read(file);
        Check((int)m["render_fps"] == 120 && (int)m["msaa_samples"] == 4 && (int)m["custom"] == 42, "RT64 JSON values");
        var c = GraphicsOptions.Read(file);
        Check(c.fullscreen && c.msaa == 2 && c.fps == 3 && c.scale == 4 && c.width == 1920 && c.height == 1080, "F5 round trip");
        string bad = Path.Combine(temp,"bad.z64");
        File.WriteAllText(bad,"invalid");
        Check(!Session.Supported(bad), "reject wrong size");
        using (var writer = File.OpenWrite(bad)) writer.SetLength(16*1024*1024);
        Check(!Session.Supported(bad), "reject unrecognized image");
    }

    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.SetEnvironmentVariable("DUCK_USER_DATA",null);
        string temp = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(temp);
        CheckSettings(temp);
        var session = new Session(temp);
        session.Load();
        Check(!session.HasGame,"no game required for setup");
        if (args.Length > 1) {
            session.rom = Path.GetFullPath(args[1]);
            Check(Session.Supported(session.rom), "USA ROM SHA-256");
            session.game = Application.ExecutablePath; // verify arguments only
            var info = session.Command();
            Check(info.Arguments == "\"" + session.rom + "\"" && info.WorkingDirectory == Path.GetDirectoryName(session.game), "quoted ROM launch");
            session.game = Path.Combine(temp, Session.GameName);
        }
        using(var form = new Launcher(session)) {
            form.Opacity = 0.0;
            form.ShowInTaskbar = false;
            form.Show();
            for(int i=0;i<4;i++) {
                form.ShowTab(i);
                Application.DoEvents();
                using(var bmp = new Bitmap(form.Width,form.Height)) {
                    form.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                    bmp.Save(Path.Combine(temp,"view-"+i+".png"),ImageFormat.Png);
                }
            }
            for(int n=0;n<12;n++){
                form.ShowTab(n%2==0?3:1);
                foreach(Control c in form.Controls){
                    if(!c.Visible || !(c is CommandButton))continue;
                    if(c.BackColor.A!=255)throw new Exception("Transparent child can replay parent text");
                    c.Invalidate();c.Update();
                }
                Application.DoEvents();
            }
            Check(form.Visible,"repeated tab switches and isolated control redraws");
            form.ShowTab(1);
            foreach(Control control in form.Controls) {
                var field=control as Choice;
                var zone=control as ZoneSlider;
                if(zone!=null)zone.Value=zone.AccessibleName.StartsWith("Left")?7:28;
                if(field==null) continue;
                if(field.AccessibleName=="Button guide")field.SelectedIndex=1;
                if(field.AccessibleName=="FPS target") field.SelectedIndex=1;
                if(field.AccessibleName=="Window resolution") field.SelectedIndex=4;
                if(field.AccessibleName=="Anti-aliasing") field.SelectedIndex=3;
            }
            form.ShowTab(2);
            form.ShowTab(3);
            foreach(Control control in form.Controls)
                if(control.Text=="4K textures") ((Button)control).PerformClick();
            form.SaveAll();
            form.Close();
        }
        var verify = new Session(temp);
        verify.Load();
        Check(verify.guide==1 && verify.graphics.width==1920 && verify.graphics.msaa==3 && verify.graphics.fps==1,"UI settings persistence");
        Check(session.rom==verify.rom, "ROM path persistence");
        Check(verify.leftZone==7 && verify.rightZone==28, "dead zones persisted");
        Check(verify.upscale, "mod state persisted");
        Directory.CreateDirectory(Path.Combine(verify.Mods,"Demo"));
        File.WriteAllText(Path.Combine(verify.Mods,"Demo","rt64.json"),"{}");
        verify.packs.Add("Demo");
        verify.packs.Add("Missing");
        verify.Save();
        var loaded=new Session(temp);loaded.Load();
        Check(loaded.packs.Contains("Demo") && loaded.Installed().Count==1, "texture pack discovery");
        if (args.Length>1) {
            loaded.game=Application.ExecutablePath;
            var opts=loaded.Command().EnvironmentVariables;
            Check(opts["DUCK_LEFT_ZONE"]=="7" && opts["DUCK_RIGHT_ZONE"]=="28","dead zones passed");
            Check(opts["DUCK_PACKS"]=="Demo" && opts["DUCK_TEXTURE_4K"]=="1" && opts["DUCK_TRACE"]==null,"only installed mods passed");
            loaded.upscale=false;loaded.packs.Clear();
            opts=loaded.Command().EnvironmentVariables;
            Check(opts["DUCK_PACKS"]==null && opts["DUCK_TEXTURE_4K"]==null && opts["DUCK_TRACE"]==null,"mods disabled");
        }
        foreach(float factor in new[] {.75f,1.25f,1.5f}) {
            using(var form=new Launcher(verify,factor)) {
                form.Opacity=0; form.ShowInTaskbar=false;
                form.Show();
                form.ShowTab(1);
                Application.DoEvents();
                using(var bmp = new Bitmap(form.Width,form.Height)) {
                    form.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                    bmp.Save(Path.Combine(temp,"size-"+(int)(100*factor)+".png"),ImageFormat.Png);
                }
                foreach(Control c in form.Controls)
                    if(c.Bounds.Right>form.ClientSize.Width || c.Bounds.Bottom>form.ClientSize.Height)
                        throw new Exception(c.AccessibleName+" is off-screen");
                Console.WriteLine("OK  controls fit at "+factor+"x");
                form.Close();
            }
        }
    }
}

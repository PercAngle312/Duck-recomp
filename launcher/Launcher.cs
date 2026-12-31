using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal sealed class Launcher : Form {
    readonly Session session;
    readonly Bitmap picture=Art.Picture();
    CommandButton settings,mods;
    Bitmap scene;
    internal Bitmap Scene { get { return scene; } }
    ZoneSlider left, right;
    Choice guide;
    readonly List<Control>[] pages={new List<Control>(),new List<Control>(),new List<Control>(),new List<Control>()};
    readonly ToolTip hints=new ToolTip {InitialDelay=500,ReshowDelay=100,AutoPopDelay=4500};
    readonly List<Size> dimensions=new List<Size>();
    readonly CheckedListBox packs=new CheckedListBox();
    CommandButton browse,action,save,hd;
    Choice size, display, scale, aspect, samples, rate, vsync, filter, textures;
    int page;
    bool loading,dirty,active,checking;
    string feedback="";
    readonly float zoom;
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr handle,int msg,IntPtr w,IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int length);
    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);int round=2;
        DwmSetWindowAttribute(Handle,33,ref round,4);
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}
    }
    public Launcher(Session session,float testZoom=0) {
        this.session=session;
        Text="Duck Dodgers";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;
        BackColor=Art.Page;
        Font=Art.Face(15,false);
        KeyPreview=true; AllowDrop=true;
        SuspendLayout();
        action=ButtonAt(-1,"Play",29,649,278,74,Launch,"play");
        settings=ButtonAt(-1,"Settings",788,26,120,47,delegate{ShowTab(1);},"tab");
        mods=ButtonAt(-1,"Mods",925,26,88,47,delegate{ShowTab(3);},"tab");
        IconAt(-1,"Minimize",1265,27,36,delegate{WindowState=FormWindowState.Minimized;});
        IconAt(-1,"Close",1308,27,36,Close);
        browse=ButtonAt(1,"Game file",1071,608,258,34,PickRom,"file");
        ButtonAt(-1,"Restore defaults",779,676,136,45,delegate {
            if(page==3){
                hd.Selected=session.upscale=false;
                session.packs.Clear();ReloadPacks();hd.Invalidate();
            }else{
                session.graphics=new GraphicsOptions();session.guide=0;session.leftZone=session.rightZone=15;
                ShowGraphics();
            }
            MarkChanged();
        });
        display = Option("Display mode",193,"Windowed","Borderless fullscreen");
        size = Option("Window resolution",228);
        foreach(Size dim in new[] { new Size(640,480),new Size(960,720),new Size(1280,720),new Size(1600,900),
             new Size(1920,1080),new Size(2560,1080),new Size(2560,1440),new Size(3440,1440),new Size(3840,2160) })
            AddDimension(dim);
        aspect = Option("Aspect ratio",263,"Original 4:3","Fit window","Widescreen 16:9","Ultrawide 21:9");
        scale = Option("Internal resolution",123,"Native","Fit window (integer)","2×   ·   480p","3×   ·   720p",
            "4.5×   ·   1080p","6×   ·   1440p","9×   ·   2160p");
        samples = Option("Anti-aliasing",298,"Off","2× MSAA","4× MSAA","8× MSAA");
        rate = Option("FPS target",158,"Original timing","60 FPS","90 FPS","120 FPS","144 FPS");
        vsync = Option("Vertical sync",403,"Off","On");
        filter = Option("Output scaling",333,"Nearest","Linear","Antialiased pixels");
        textures = Option("Texture filtering",368,"Standard","Three-point");
        display.SelectedIndexChanged+=delegate{size.Enabled=display.SelectedIndex==0;};
        hints.SetToolTip(size,"Borderless fullscreen uses the desktop resolution.");
        hints.SetToolTip(rate,"RT64 frame interpolation leaves game speed unchanged.");
        guide=Option("Button guide",485,"Xbox","PS5","Keyboard");
        ButtonAt(1,"View controls",1202,445,137,32,delegate{ShowTab(2);});
        ButtonAt(2,"Back to settings",1196,81,143,34,delegate{ShowTab(1);});
        left=Slider("Left stick dead zone",521);
        right=Slider("Right stick dead zone",556);
        hd=ButtonAt(3,"4K textures",1265,148,66,38,delegate{hd.Selected=session.upscale=!session.upscale;hd.Invalidate();MarkChanged();},"switch");
        hd.Selected=session.upscale;
        ButtonAt(3,"Open Mods",1228,301,110,35,delegate{
            Directory.CreateDirectory(session.Mods);
            Process.Start(new ProcessStartInfo(session.Mods){UseShellExecute=true});
        });
        ButtonAt(3,"Refresh",1143,301,85,35,ReloadPacks);
        packs.SetBounds(807,366,505,208);
        packs.BackColor=Color.FromArgb(28,29,33);packs.ForeColor=Color.White;packs.BorderStyle=BorderStyle.None;
        packs.IntegralHeight=false;packs.CheckOnClick=true;
        packs.ItemCheck+=delegate(object sender,ItemCheckEventArgs e) {
            if(loading)return;
            string id=(string)packs.Items[e.Index];
            if(e.NewValue==CheckState.Checked)session.packs.Add(id);else session.packs.Remove(id);
            MarkChanged();
        };
        pages[3].Add(packs);Controls.Add(packs);
        save=ButtonAt(-1,"Save settings",1132,676,200,45,SaveAll,"save");
        ShowGraphics();ShowTab(1);
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        using(var dc=Graphics.FromHwnd(IntPtr.Zero))
            zoom=testZoom>0?testZoom:Math.Min(dc.DpiX/96f,Math.Min((area.Width-20)/1380f,(area.Height-20)/760f));
        zoom=Math.Max(.55f,zoom);
        ClientSize=new Size(Pixels(1380),Pixels(760));
        packs.Font=Art.Face(17*zoom,false);
        foreach(Control c in Controls) {
            var button=c as CommandButton;
            var choice=c as Choice;
            if(button!=null) button.Zoom=zoom;
            if(choice!=null){choice.Font=Art.Face(16*zoom,false);}
            c.SetBounds(Pixels(c.Left),Pixels(c.Top),Pixels(c.Width),Pixels(c.Height));
        }
        scene=Background();
        ResumeLayout();
    }
    CommandButton IconAt(int pageIndex,string name,int x,int y,int size,Action click){
        var c=ButtonAt(pageIndex,name,x,y,size,size,click,"icon");hints.SetToolTip(c,name);return c;
    }
    void ReloadPacks() {
        var names=session.Installed();
        loading=true;
        try{
            packs.Items.Clear();
            foreach(var id in names)packs.Items.Add(id,session.packs.Contains(id));
            packs.Visible=page==3 && names.Count>0;
        }finally{loading=false;}
        Invalidate();
    }
    int Pixels(int value) { return (int)Math.Round(value*zoom); }

    CommandButton ButtonAt(int tab, string label, int x, int y, int w, int h, Action click, string style="plain") {
        var b = new CommandButton(label,style);
        b.SetBounds(x,y,w,h);
        b.Click += delegate { Safe(click); };
        if(tab >= 0) pages[tab].Add(b);
        Controls.Add(b);
        return b;
    }
    Choice Option(string title,int y,params string[] values) {
        bool toggle=title=="Vertical sync";
        var c=new Choice(title,y,toggle,values);
        c.SetBounds(toggle?1265:1071,y,toggle?66:258,30);
        pages[1].Add(c);Controls.Add(c);
        c.SelectedIndexChanged+=delegate{MarkChanged();};
        return c;
    }
    ZoneSlider Slider(string title,int y) {
        var s=new ZoneSlider(title){Changed=MarkChanged};
        s.SetBounds(1071,y,258,31);
        pages[1].Add(s);Controls.Add(s);
        return s;
    }
    void AddDimension(Size dim) {
        if (dimensions.Contains(dim)) return;
        dimensions.Add(dim);
        size.Items.Add(dim.Width + " × " + dim.Height);
    }
    void ShowGraphics() {
        loading = true;
        GraphicsOptions cfg = session.graphics;
        var dim = new Size(cfg.width,cfg.height);
        AddDimension(dim);
        display.SelectedIndex = cfg.fullscreen ? 1 : 0;
        size.SelectedIndex = dimensions.IndexOf(dim);
        scale.SelectedIndex = cfg.scale;
        aspect.SelectedIndex = cfg.aspect;
        samples.SelectedIndex = cfg.msaa;
        rate.SelectedIndex = cfg.fps;
        filter.SelectedIndex = cfg.filter;
        textures.SelectedIndex = cfg.threePoint ? 1 : 0;
        vsync.SelectedIndex = cfg.vsync ? 1 : 0;
        guide.SelectedIndex=session.guide;
        left.Value=session.leftZone;right.Value=session.rightZone;
        left.Invalidate();right.Invalidate();
        loading = false;
    }
    void ReadGraphics() {
        session.guide=guide.SelectedIndex;session.leftZone=left.Value;session.rightZone=right.Value;
        var dim = dimensions[size.SelectedIndex];
        session.graphics = new GraphicsOptions {
            width = dim.Width, height = dim.Height, scale = scale.SelectedIndex, aspect = aspect.SelectedIndex,
            msaa = samples.SelectedIndex, fps = rate.SelectedIndex, filter = filter.SelectedIndex,
            fullscreen = display.SelectedIndex == 1, vsync = vsync.SelectedIndex == 1, threePoint = textures.SelectedIndex == 1
        };
    }
    internal void ShowTab(int n) {
        page=n==0?1:n;
        settings.Selected=page!=3;mods.Selected=page==3;
        settings.Invalidate();mods.Invalidate();
        for(int i=1;i<4;i++)foreach(Control c in pages[i])c.Visible=i==page;
        if(page==3)ReloadPacks();
        AcceptButton=action;
        RefreshFooter();
    }
    void MarkChanged(){
        if(loading)return;
        dirty=true;feedback="";save.Text="Save settings";
        if(page==3)Invalidate();
    }
    void RefreshFooter(){
        bool chosen=!String.IsNullOrEmpty(session.rom);
        browse.Text=checking?"Checking game file…":chosen?Path.GetFileName(session.rom):"Choose game file";
        hints.SetToolTip(browse,chosen?session.rom:"Select the USA multilingual .z64");
        save.Text=feedback=="Settings saved"?"Saved":"Save settings";
        Invalidate();
    }
    void Safe(Action callback) {
        try {callback();}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Duck Dodgers",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    void PickRom(){ ChooseGame(false); }
    void ChooseGame(bool play) {
        if(checking||active)return;
        using(var dlg = new OpenFileDialog { RestoreDirectory=true, Filter="N64 ROM (*.z64)|*.z64", Title="Choose the USA multilingual ROM" })
            if(dlg.ShowDialog(this)==DialogResult.OK) CheckGame(dlg.FileName,play);
    }
    async void CheckGame(string file,bool play) {
        if(checking||active)return;
        checking=true;action.Enabled=browse.Enabled=false;
        UseWaitCursor=true; RefreshFooter();
        bool valid=false;
        try {
            valid=await Task.Run(()=>Session.Supported(file));
            if(IsDisposed||Disposing)return;
            if(valid) {
                if(session.rom!=file){session.rom=file;MarkChanged();}
            } else {
                if(session.rom==file){session.rom="";MarkChanged();}
                ShowTab(1);
                MessageBox.Show(this,"Choose the original USA multilingual 16 MiB .z64 file.","Game file unavailable");
            }
        }catch(Exception ex){valid=false;if(!IsDisposed)MessageBox.Show(this,ex.Message);}
        finally {
            checking=false;
            if(!IsDisposed && !Disposing){
                UseWaitCursor=false;action.Enabled=browse.Enabled=true;RefreshFooter();
            }
        }
        if(valid && play && !IsDisposed)Safe(StartVerified);
    }
    protected override void OnDragEnter(DragEventArgs e) {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        base.OnDragEnter(e);
    }
    protected override void OnDragDrop(DragEventArgs e) {
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if(files != null) Safe(delegate {
            if(files.Length!=1)throw new InvalidDataException("Drop a single .z64 game file here.");
            CheckGame(files[0],false);
        });
        base.OnDragDrop(e);
    }
    protected override void OnKeyDown(KeyEventArgs e) {
        if(e.Control && e.KeyCode==Keys.S) {Safe(SaveAll);e.Handled=e.SuppressKeyPress=true;}
        if(e.KeyCode==Keys.Escape && page!=1){ShowTab(1);e.Handled=e.SuppressKeyPress=true;}
        if(e.Control && e.KeyCode==Keys.Tab){Safe(delegate{ShowTab(page==3?1:3);});e.Handled=e.SuppressKeyPress=true;}
        base.OnKeyDown(e);
    }
    protected override void OnFormClosing(FormClosingEventArgs e) {
        if(active) { e.Cancel=true; return; }
        if(dirty) {
            var choice = MessageBox.Show(this,"Save changes before closing?","Duck Dodgers",MessageBoxButtons.YesNoCancel);
            if(choice == DialogResult.Cancel) e.Cancel=true;
            if(choice == DialogResult.Yes) { Safe(SaveAll); e.Cancel=dirty; }
        }
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing) {
        if (disposing) { if(scene!=null)scene.Dispose();if(picture!=null)picture.Dispose(); hints.Dispose(); }
        base.Dispose(disposing);
    }
    internal void SaveAll() {
        ReadGraphics();
        session.Save();
        dirty=false;
        feedback="Settings saved";
        RefreshFooter();
    }
    void Launch() {
        if(active||checking) return;
        if(!session.HasGame) throw new FileNotFoundException("Keep DuckDodgers.exe in the launcher folder. Extract the complete ZIP.");
        if(String.IsNullOrEmpty(session.rom)){ShowTab(1);ChooseGame(true);return;}
        CheckGame(session.rom,true);
    }
    void StartVerified(){
        ReadGraphics();
        var start = session.VerifiedCommand();
        SaveAll();
        var process = new Process { StartInfo=start };
        if (File.Exists(session.Log)) File.Copy(session.Log,session.Log+".previous",true);
        var writer = new StreamWriter(session.Log,false, new System.Text.UTF8Encoding(false)) { AutoFlush=true };
        DataReceivedEventHandler write = delegate(object sender, DataReceivedEventArgs args) {
            if(args.Data==null) return;
            lock(writer) {
                try {writer.WriteLine(args.Data);}
                catch(IOException) {}
            }
        };
        process.OutputDataReceived += write;
        process.ErrorDataReceived += write;
        try {
            process.Start();
        } catch {
            writer.Dispose();
            process.Dispose();
            throw;
        }
        active=true;
        Hide();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        ControllerGuide.Attach(process,Session.GuideNames[session.guide]);
        Task.Factory.StartNew(delegate {
            process.WaitForExit(); // Also drains the redirected pipes.
            int result=process.ExitCode;
            writer.Dispose();
            BeginInvoke((Action)delegate {
                active=false;
                process.Dispose();
                Show();
                Activate();
                Safe(delegate {
                    session.graphics=GraphicsOptions.Read(session.GraphicsFile);
                    ShowGraphics();
                });
                feedback=result==0 ? "Game closed" : "Game exited with code " + result + "   ·   See game.log";
                ShowTab(1);
                if(result!=0)MessageBox.Show(this,feedback,"Duck Dodgers",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            });
        });
    }
    Bitmap Background() {
        var surface=new Bitmap(ClientSize.Width,ClientSize.Height);
        using(var g=Graphics.FromImage(surface)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.ScaleTransform(zoom,zoom);
            using(var sky=new LinearGradientBrush(new Rectangle(0,0,1382,762),Color.FromArgb(14,14,32),Color.FromArgb(54,84,138),55f))
                g.FillRectangle(sky,0,0,1380,760);
            if(picture==null) {
                var rng=new Random(142);
                for(int i=0;i<480;i++) {
                    float d=(float)(rng.NextDouble()*1.8+.3);
                    g.FillEllipse(Brushes.White,rng.Next(1380),rng.Next(760),d,d);
                }
                using(var p=new GraphicsPath()){
                    p.AddEllipse(-365,365,1512,1290);
                    using(var b=new PathGradientBrush(p)){
                        b.CenterColor=Color.FromArgb(6,10,25);
                        b.SurroundColors=new[]{Color.FromArgb(138,201,255)};
                        b.Blend=new Blend{Positions=new[]{0f,.012f,.11f,1f},Factors=new[]{0f,.53f,.96f,1f}};
                        g.FillPath(b,p);
                    }
                }
                Art.Text(g,"Duck Dodgers",68,Color.White,40,34,700,104,true);
            } else if(Art.BuiltIn) {
                // The viewport frames the illustration inside the supplied cover.
                using(var haze=new Bitmap(18,24)){
                    using(var b=Graphics.FromImage(haze)){
                        b.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        b.DrawImage(picture,new Rectangle(0,0,18,24),360,28,593,608,GraphicsUnit.Pixel);
                    }
                    g.DrawImage(haze,new Rectangle(682,-38,780,846));
                }
                using(var shade=new SolidBrush(Color.FromArgb(133,5,10,24)))g.FillRectangle(shade,0,0,1380,760);
                g.DrawImage(picture,new Rectangle(0,0,764,760),31,18,950,769,GraphicsUnit.Pixel);
                using(var bar=new LinearGradientBrush(new Rectangle(759,-1,620,19),Color.FromArgb(12,50,98),Color.FromArgb(27,32,48),0f))
                    g.FillRectangle(bar,760,0,620,18);
                using(var fade=new LinearGradientBrush(new Rectangle(685,0,80,760),Color.Transparent,Color.FromArgb(138,7,15,31),0f))
                    g.FillRectangle(fade,686,0,78,760);
            } else {
                float f=Math.Max(1380f/picture.Width,760f/picture.Height);
                g.DrawImage(picture,(1380-picture.Width*f)/2,(760-picture.Height*f)/2,picture.Width*f,picture.Height*f);
            }
            using(var fade=new LinearGradientBrush(new Rectangle(0,460,1380,302),Color.FromArgb(0,5,7,16),Color.FromArgb(255,5,7,16),90f)) {
                fade.Blend=new Blend{Positions=new[]{0f,.28f,.65f,1f},Factors=new[]{0f,.27f,1f,1f}};
                g.FillRectangle(fade,0,461,1380,299);
            }
            using(var panel=Art.Round(758,17,604,726,17))
            using(var shade=new LinearGradientBrush(new Rectangle(758,17,604,726),Color.FromArgb(226,12,12,15),Color.FromArgb(213,22,21,24),48f))
            using(var line=new Pen(Color.FromArgb(179,Color.White),1f)) {
                g.FillPath(shade,panel);g.DrawPath(line,panel);
            }
        }
        return surface;
    }
    static void Rule(Graphics g,int y,int x=788) {
        using(var p=new Pen(Color.FromArgb(137,Color.White)))g.DrawLine(p,x,y,1329,y);
    }
    static void Section(Graphics g,int y,string title,string icon) {
        Art.Glyph(g,icon,Color.White,789,y+1,28);
        Art.Text(g,title,19,Color.White,833,y,274,29,true);
        Rule(g,y+31,833);
    }
    static void Label(Graphics g,string title,int y){
        Art.Text(g,title,17,Color.White,820,y,242,30,false);
    }
    static readonly Color dimText=Color.FromArgb(209,209,215);
    protected override void OnPaint(PaintEventArgs e) {
        if(scene==null)return;
        var g=e.Graphics;
        g.DrawImageUnscaled(scene,0,0);
        var state=g.Save();g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(page==1) {
            Section(g,82,"DISPLAY","Display");
            foreach(var c in pages[1])if(c is Choice)Label(g,c.AccessibleName,((Choice)c).row);
            Rule(g,440);
            Section(g,446,"CONTROLLER","Controls");
            Label(g,left.AccessibleName,521);
            Label(g,right.AccessibleName,556);
            Rule(g,596);
            Label(g,"Game file",610);
        } else if(page==3) {
            Section(g,86,"GRAPHICS","Display");
            Art.Text(g,hd.Selected?"On":"Off",16,dimText,1225,148,38,38,true);
            ModRow(g,145,"4K textures","Reconstruct and sharpen original tiles as you play.");
            Art.Text(g,"Hold F8 in game to see the original textures.",16,dimText,838,215,489,31,false);
            Rule(g,280);
            Section(g,304,"TEXTURE PACKS","Mods");
            if(packs.Items.Count==0) {
                Art.Box(g,Color.FromArgb(24,Color.White),789,365,540,209,12);
                Art.Glyph(g,"Mods",Color.White,815,447,37);
                Art.Text(g,"Add an RT64 texture pack",19,Color.White,873,430,434,31,true);
                Art.Text(g,"Put a .rtz, .zip or folder with rt64.json in Mods.",16,dimText,873,467,437,25,false);
                Art.Text(g,"Select Refresh, then check the pack to enable it.",16,dimText,873,494,437,25,false);
            }
            Art.Text(g,"The Mods folder is for optional RT64 packs.",16,dimText,790,602,530,38,false);
        } else {
            Section(g,83,"CONTROLS","Controls");
            string[][] rows={
                new[]{"Input","Xbox","PS5","Keyboard"},
                new[]{"Stick","Left stick","Left stick","W A S D"},
                new[]{"A","A","Cross","J"},new[]{"B","B or X","Circle or Square","K"},
                new[]{"Z","LT","L2","Space"},new[]{"L / R","LB / RB or RT","L1 / R1 or R2","Q / E"},
                new[]{"C buttons","Right stick","Right stick","U I P O"},
                new[]{"C up","Y","Triangle","I"},
                new[]{"D-pad","D-pad","D-pad","Arrows"},
                new[]{"Start","Menu","Options","Enter"}
            };
            int[] cols={799,906,1051,1213,1330};
            for(int i=0;i<rows.Length;i++) {
                int y=131+42*i;
                if(i%2==1)Art.Box(g,Color.FromArgb(22,Color.White),788,y,542,41,6);
                for(int j=0;j<4;j++)Art.Text(g,rows[i][j],16,Color.White,cols[j],y,cols[j+1]-cols[j]-3,41,i==0||j==0);
            }
            Art.Text(g,"F6 shows or hides the guide. F7 changes the layout.",16,dimText,790,571,540,30,false);
            Art.Text(g,"F5 graphics    ·    F8 hold to compare    ·    F11 fullscreen",16,dimText,790,606,540,30,false);
        }
        Rule(g,658);
        g.Restore(state);base.OnPaint(e);
    }
    static void ModRow(Graphics g,int y,string title,string note) {
        Art.Glyph(g,title,Color.White,792,y+6,30);
        Art.Text(g,title,21,Color.White,838,y,385,37,true);
        Art.Text(g,note,16,dimText,838,y+38,492,32,false);
    }
}

internal static class Program {
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [STAThread] static void Main() {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var session=new Session(AppDomain.CurrentDomain.BaseDirectory);
        try { session.Load(); }
        catch(Exception e) { MessageBox.Show(e.Message,"Duck Dodgers",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        using(var form=new Launcher(session)) Application.Run(form);
    }
}



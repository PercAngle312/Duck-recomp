using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

internal class CommandButton : Button {
    public bool Selected;
    public float Zoom=1;
    protected readonly string style;
    protected bool over;
    public CommandButton(string label,string style) {
        Text=AccessibleName=label; this.style=style;
        SetStyle(ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
        FlatStyle=FlatStyle.Flat;
        FlatAppearance.BorderSize=0;
        UseVisualStyleBackColor=false;
        BackColor=Color.FromArgb(17,18,24);
        Cursor=Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
    protected virtual string ValueText {get{return Text;}}
    public virtual int Percent {get{return 0;}}
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        // Draw only this control's slice. Repainting a transparent parent also
        // draws all of its GDI text into this child DC at the wrong origin.
        var host=Parent as Launcher;
        if(host!=null && host.Scene!=null)
            g.DrawImage(host.Scene, ClientRectangle, Bounds, GraphicsUnit.Pixel);
        else g.Clear(BackColor);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.ScaleTransform(Zoom,Zoom);
        int w=(int)Math.Round(Width/Zoom), h=(int)Math.Round(Height/Zoom);
        bool hot=over||(Focused&&ShowFocusCues);
        Color ink=Enabled?Color.White:Color.FromArgb(145,145,150);
        var outline=Color.FromArgb(hot?255:178,Color.White);
        if(style=="switch") {
            int tw=46,th=24,x=w-tw-3,y=(h-th)/2;
            Art.Box(g,Selected?Color.White:Color.FromArgb(94,95,99),x,y,tw,th,th/2);
            using(var b=new SolidBrush(Selected?Color.Black:Color.White))g.FillEllipse(b,x+(Selected?tw-th+3:3),y+3,th-6,th-6);
            if(hot)using(var p=Art.Round(x-2,y-2,tw+4,th+4,th/2+2))g.DrawPath(Pens.White,p);
        } else if(style=="zone") {
            int r=w-55,y=h/2,px=10+(int)Math.Round((r-10)*Percent/50.0);
            Art.Box(g,Color.FromArgb(100,255,255,255),10,y-2,r-10,5,2);
            if(px>13)Art.Box(g,Color.White,10,y-2,px-10,5,2);
            if(hot)g.DrawEllipse(Pens.White,px-10,y-10,20,20);
            g.FillEllipse(Brushes.White,px-7,y-7,14,14);
            Art.Text(g,Percent+"%",16,ink,w-40,0,42,h,false);
        } else if(style=="icon") {
            if(hot)Art.Box(g,Text=="Close"?Color.FromArgb(160,45,49):Color.FromArgb(45,Color.White),1,1,w-2,h-2,8);
            Art.Glyph(g,Text,ink,(w-24)/2,(h-24)/2,24);
        } else if(style=="play"){
            Art.Box(g,Color.FromArgb(hot?95:48,170,180,210),2,2,w-4,h-4,16);
            using(var shape=Art.Round(2,2,w-4,h-4,16))using(var pen=new Pen(Color.White,hot?2.6f:1.4f))g.DrawPath(pen,shape);
            Art.Glyph(g,"Play",ink,72,22,28);
            Art.Text(g,"Play",35,ink,115,0,130,h,true);
        } else if(style=="tab"){
            Art.Text(g,Text,27,Selected||hot?Color.White:Color.FromArgb(173,174,179),1,0,w-2,h,true);
            if(Selected)Art.Box(g,Color.White,2,h-3,Text=="Settings"?97:65,3,1);
        } else if(style=="pick"||style=="file"){
            Art.Box(g,hot?Color.FromArgb(54,Color.White):Color.FromArgb(92,Color.Black),1,1,w-2,h-2,6);
            using(var shape=Art.Round(1,1,w-2,h-2,6))using(var pen=new Pen(Enabled?outline:Color.FromArgb(75,Color.White),1))g.DrawPath(pen,shape);
            Art.Text(g,ValueText,16,ink,11,0,w-43,h,false);
            if(style=="file")Art.Glyph(g,"Browse",ink,w-30,(h-20)/2,20);
            else using(var pen=new Pen(ink,1.7f))g.DrawLines(pen,new[]{new Point(w-26,h/2-3),new Point(w-20,h/2+3),new Point(w-14,h/2-3)});
        } else {
            bool primary=style=="save";
            if(primary||hot)Art.Box(g,primary?(hot?Color.Gainsboro:Color.White):Color.FromArgb(30,Color.White),1,1,w-2,h-2,9);
            using(var f=Art.Face((primary?18:15)*Zoom,primary))
            using(var font=new Font(f,primary?FontStyle.Regular:FontStyle.Underline))
                TextRenderer.DrawText(g,Text,font,ClientRectangle,primary?Color.Black:ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
    }
}

internal sealed class MenuSkin : ToolStripProfessionalRenderer {
    public MenuSkin(){RoundedEdges=false;}
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
        using(var b=new SolidBrush(e.Item.Selected?Color.FromArgb(72,73,78):Color.FromArgb(24,25,29)))
            e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){e.Graphics.DrawRectangle(Pens.Gray,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
}

internal sealed class Choice : CommandButton {
    public readonly List<string> Items=new List<string>();
    public readonly int row;
    readonly ContextMenuStrip menu;
    public event EventHandler SelectedIndexChanged;
    int index;
    public int SelectedIndex {
        get{return index;}
        set{
            if(value<0 || value>=Items.Count) return;
            bool changed=value!=index;
            index=value;Selected=index==1;AccessibleDescription=ValueText;Invalidate();
            if(changed && SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
        }
    }
    protected override string ValueText {get{return index<Items.Count?Items[index]:"";}}
    public Choice(string name,int y,bool toggle,params string[] items):base(name,toggle?"switch":"pick") {
        row=y;Items.AddRange(items);
        menu=new ContextMenuStrip {ShowImageMargin=false,BackColor=Color.FromArgb(24,25,29),ForeColor=Color.White,Renderer=new MenuSkin()};
        Click+=delegate {
            if(toggle){ SelectedIndex=1-index;return; }
            menu.Items.Clear();
            menu.MinimumSize=new Size(Width,0);
            for(int i=0;i<Items.Count;i++) {
                int ii=i;
                var item=menu.Items.Add((i==index?"✓  ":"    ")+Items[i],null,delegate{SelectedIndex=ii;});
                item.ForeColor=Color.White;
                item.Font=Font;
            }
            menu.Show(this,0,Height);
        };
    }
    protected override void Dispose(bool disposing){if(disposing)menu.Dispose();base.Dispose(disposing);}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Left||key==Keys.Right){SelectedIndex+=key==Keys.Right?1:-1;return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
}
internal sealed class ZoneSlider : CommandButton {
    public int Value=15;
    public override int Percent {get{return Value;}}
    public Action Changed;
    public ZoneSlider(string label):base(label,"zone"){Cursor=Cursors.Hand;}
    void Set(int next) {
        var n=Math.Max(0,Math.Min(50,next));
        if(n==Value)return;
        Value=n;AccessibleDescription=Value+"%";Invalidate();if(Changed!=null)Changed();
    }
    void Track(int x){Set((int)Math.Round(50.0*(x-10*Zoom)/(Width-65*Zoom)));}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left)Track(e.X);}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture && e.Button==MouseButtons.Left)Track(e.X);}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Left||key==Keys.Right){Set(Value+(key==Keys.Left?-1:1));return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
}

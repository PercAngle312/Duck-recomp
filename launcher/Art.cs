using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;

internal static class Art {
    public static readonly Color Night = Color.FromArgb(9,14,25), Page = Color.FromArgb(15,23,40),
        Field = Color.FromArgb(31,43,65), Edge = Color.FromArgb(58,79,107),
        Sky = Color.FromArgb(140,222,255), White = Color.FromArgb(246,249,255), Muted = Color.FromArgb(181,197,216);
    public static Font Face(float size,bool bold) {
        return new Font(bold ? "Segoe UI Semibold" : "Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);
    }
    public static void Text(Graphics g,string text,float size,Color color,int x,int y,int w,int h,bool bold) {
        float z;
        using(var transform=g.Transform)z=transform.Elements[0];
        using(var font=Face(size*z,bold)) {
            var rect=new Rectangle((int)Math.Round(x*z),(int)Math.Round(y*z),(int)Math.Round(w*z),(int)Math.Round(h*z));
            TextRenderer.DrawText(g,text,font,rect,color,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|
                TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping);
        }
    }
    public static bool BuiltIn;
    public static Bitmap Picture(){
        BuiltIn=false;
        foreach(string f in new[]{"cover.png","cover.jpg","cover.jpeg"}) {
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,f);
            if(!File.Exists(path))continue;
            try { using(var pic=Image.FromFile(path)){
                BuiltIn=pic.Width==1280 && pic.Height==898 && f=="cover.jpg";
                return new Bitmap(pic);
            }} 
            catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
        }
        BuiltIn=true;
        using(var s=typeof(Art).Assembly.GetManifestResourceStream("Cover.jpg"))
        {
            if(s==null){BuiltIn=false;return null;}
            using(var pic=Image.FromStream(s)){
                BuiltIn=pic.Width==1280 && pic.Height==898;
                return new Bitmap(pic);
            }
        }
    }
    public static GraphicsPath Round(float x,float y,float w,float h,float r) {
        var p=new GraphicsPath(); float d=2*r;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
        return p;
    }
    public static void Box(Graphics g,Color c,float x,float y,float w,float h,float r) {
        using(var p=Round(x,y,w,h,r))using(var b=new SolidBrush(c))g.FillPath(b,p);
    }
    // Line icons in a 24 x 24 view box.
    public static void Glyph(Graphics g,string name,Color c,float x,float y,float side) {
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(side/24,side/24);
        using(var p=new Pen(c,1.8f))using(var b=new SolidBrush(c)) {
            p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
            switch(name) {
                case "Play":g.FillPolygon(b,new[]{new PointF(5,2),new PointF(21,12),new PointF(5,22)});break;
                case "Close":g.DrawLine(p,6,6,18,18);g.DrawLine(p,18,6,6,18);break;
                case "Minimize":g.DrawLine(p,5,12,19,12);break;
                case "Display":
                    using(var path=Round(2,3,20,14,1.5f))g.DrawPath(p,path);
                    g.DrawLine(p,12,17,12,21);g.DrawLine(p,8,21,16,21);break;
                case "Home":g.DrawLines(p,new[]{new Point(11,5),new Point(4,12),new Point(11,19)});g.DrawLine(p,4,12,21,12);break;
                case "Mods":
                    g.DrawPolygon(p,new[]{new Point(12,2),new Point(22,7),new Point(12,12),new Point(2,7)});
                    for(int i=0;i<2;i++)g.DrawLines(p,new[]{new Point(2,12+5*i),new Point(12,17+5*i),new Point(22,12+5*i)});
                    break;
                case "Controls":
                    using(var path=new GraphicsPath()){
                        path.AddBezier(2,12,3,6,4,4,9,6);path.AddLine(9,6,15,6);
                        path.AddBezier(15,6,20,4,21,6,22,12);path.AddBezier(22,12,25,23,18,18,16,15);
                        path.AddLine(16,15,8,15);path.AddBezier(8,15,6,18,-1,23,2,12);g.DrawPath(p,path);
                    }
                    g.DrawLine(p,5,10,9,10);g.DrawLine(p,7,8,7,12);g.FillEllipse(b,14,10,2,2);g.FillEllipse(b,17,8,2,2);break;
                case "Settings":
                    g.DrawEllipse(p,8.6f,8.6f,6.8f,6.8f);
                    var a=new PointF[32];
                    for(int i=0;i<32;i++){
                        double t=Math.PI*(i-.5)/16;double r=(i%4<2)?10.5:8;
                        a[i]=new PointF(12+(float)(Math.Cos(t)*r),12+(float)(Math.Sin(t)*r));
                    }
                    g.DrawPolygon(p,a);break;
                case "Browse":
                    g.DrawPolygon(p,new[]{new Point(2,5),new Point(9,5),new Point(11,7),new Point(22,7),new Point(22,19),new Point(2,19)});
                    g.DrawLine(p,2,10,22,10);break;
                case "4K textures":
                    using(var path=Round(2,3,20,18,3))g.DrawPath(p,path);
                    g.DrawEllipse(p,6,7,3,3);g.DrawLines(p,new[]{new Point(3,18),new Point(9,13),new Point(12,15),new Point(17,10),new Point(22,15)});break;
            }
        }
        g.Restore(state);
    }
}

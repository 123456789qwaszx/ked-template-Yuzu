// Run from the repository root. Each element is a separate sprite with straight alpha.
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using static System.Drawing.Color;

const string root = "Assets/Classic/UI/Common/Resources/Yuzu/";
if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
static Color C(string value) => ColorTranslator.FromHtml("#"+value);
static GraphicsPath Round(float x,float y,float w,float h,float radius)
{
    float d=Math.Min(2*radius,Math.Min(w,h));
    var p=new GraphicsPath();
    p.AddArc(x,y,d,d,180,90);
    p.AddArc(x+w-d,y,d,d,270,90);
    p.AddArc(x+w-d,y+h-d,d,d,0,90);
    p.AddArc(x,y+h-d,d,d,90,90);
    p.CloseFigure();
    return p;
}
static PointF[] Star(float x,float y,float radius) =>
    Enumerable.Range(0,10).Select(i=>{
        double a=Math.PI*i/5-Math.PI/2, r=radius*(i%2==0?1:.51);
        return new PointF(x+(float)(r*Math.Cos(a)),y+(float)(r*Math.Sin(a)));
    }).ToArray();

void Draw(string name,int w,int h,Action<Graphics> paint)
{
    if (args.Contains("--surfaces") && (name.StartsWith("icon-") || name.StartsWith("mouse-"))) return;
    if (args.Contains("--controls") && name is not ("mouse-right" or "mouse-middle" or "icon-feather" or "icon-unbind" or "icon-save" or "icon-load")) return;
    using var image=new Bitmap(w,h,PixelFormat.Format32bppArgb);
    using var g=Graphics.FromImage(image);
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.PixelOffsetMode=PixelOffsetMode.HighQuality;
    paint(g);
    image.Save(root+name+".png",ImageFormat.Png);
}

// Placeholder fills only. Preserve the prefab references, native size and slice insets.
void Surface(string name, int width, int height, int level)
{
    Draw(name,width,height,g=>g.Clear(FromArgb(level,level,level)));
}

Surface("pearl",180,80,255);
Surface("focus",180,80,194);
Surface("coral",180,80,82);
Surface("lagoon",180,80,88);
Surface("disabled",180,80,215);
Surface("navy",180,80,38);
Surface("panel",196,160,250);
Surface("inset",146,126,228);
Surface("tile",128,120,240);
Surface("handle",46,48,50);
Surface("tab",128,84,224);
Surface("tabOn",128,84,64);
Surface("choice",336,108,56);
Surface("choiceOn",336,108,250);
Surface("rail",64,16,201);
Surface("progress",64,16,96);
Surface("dock",252,80,46);
Surface("empty",320,180,210);
Surface("emptyTall",295,696,210);
Surface("dialogue",1600,289,247);
Surface("nameplate",320,80,70);
Draw("ring",110,80,g=>g.DrawRectangle(Pens.Black,1,1,107,77));
Draw("pulse",360,88,g=>g.FillRectangle(Brushes.Gray,0,36,360,16));

// White alpha masks let the same drawing work in the dock, menu and selection states.
void Icon(string name,Action<Graphics,Pen> paint) => Draw("icon-"+name,96,96,g=>{
    g.ScaleTransform(2,2);
    using var pen=new Pen(White,3.6f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
    paint(g,pen);
});
Icon("play",(g,p)=>g.FillPolygon(Brushes.White,new Point[]{new(11,5),new(42,24),new(11,43)}));
Icon("folder",(g,p)=>{g.DrawLines(p,new Point[]{new(5,38),new(5,10),new(20,10),new(24,15),new(39,15),new(39,19)});g.FillPolygon(Brushes.White,new Point[]{new(4,40),new(10,20),new(46,20),new(39,40)});});
Icon("resume",(g,p)=>{g.DrawArc(p,6,6,36,36,-147,295);g.DrawLines(p,new Point[]{new(8,4),new(8,15),new(19,15)});g.DrawLines(p,new Point[]{new(24,15),new(24,25),new(32,30)});});
Icon("flow",(g,p)=>{g.DrawLines(p,new Point[]{new(8,34),new(8,23),new(40,23),new(40,34)});g.DrawLine(p,24,12,24,22);foreach(var c in new Point[]{new(24,9),new(8,37),new(40,37)})g.FillEllipse(Brushes.White,c.X-6,c.Y-6,12,12);});
Icon("art",(g,p)=>{g.DrawRectangle(p,5,8,38,32);g.FillEllipse(Brushes.White,11,14,8,8);g.DrawLines(p,new Point[]{new(6,36),new(17,26),new(24,32),new(33,21),new(42,30)});});
Icon("book",(g,p)=>{g.DrawPolygon(p,new Point[]{new(4,9),new(14,9),new(24,13),new(34,9),new(44,9),new(44,37),new(34,37),new(24,41),new(14,37),new(4,37)});g.DrawLine(p,24,13,24,40);});
Icon("settings",(g,p)=>{g.DrawEllipse(p,9,9,30,30);g.DrawEllipse(p,18,18,12,12);p.Width=6;g.TranslateTransform(24,24);for(int i=0;i<8;i++){g.DrawLine(p,0,16,0,19);g.RotateTransform(45);}});
Icon("power",(g,p)=>{g.DrawArc(p,7,8,34,34,-57,294);g.DrawLine(p,24,4,24,24);});
Icon("lock",(g,p)=>{g.DrawArc(p,13,6,22,22,180,180);g.DrawRectangle(p,7,19,34,23);g.DrawLine(p,24,27,24,33);});
Icon("pin",(g,p)=>{g.DrawPolygon(p,new Point[]{new(14,6),new(34,6),new(31,21),new(39,29),new(9,29),new(17,21)});g.DrawLine(p,24,29,24,43);});
Icon("adjust",(g,p)=>{for(int i=0;i<3;i++){int x=i==1?30:16,y=10+i*14;g.DrawLine(p,5,y,x-5,y);g.DrawLine(p,x+5,y,43,y);g.DrawEllipse(p,x-5,y-5,10,10);}});
Icon("star",(g,p)=>g.FillPolygon(Brushes.White,Star(24,25,22)));
Icon("voice",(g,p)=>{using var mic=Round(17,4,14,25,7);g.FillPath(Brushes.White,mic);g.DrawArc(p,10,7,28,28,0,180);g.DrawLine(p,24,35,24,43);g.DrawLine(p,17,43,31,43);});
Icon("volume",(g,p)=>{g.FillPolygon(Brushes.White,new Point[]{new(3,17),new(12,17),new(23,7),new(23,41),new(12,31),new(3,31)});g.DrawArc(p,10,6,34,36,-53,106);g.DrawArc(p,19,14,16,20,-55,110);});
Icon("eye",(g,p)=>{g.DrawBezier(p,3,24,16,4,32,4,45,24);g.DrawBezier(p,3,24,16,44,32,44,45,24);g.FillEllipse(Brushes.White,17,17,14,14);});
Icon("home",(g,p)=>{g.DrawLines(p,new Point[]{new(4,24),new(24,6),new(44,24)});g.DrawLines(p,new Point[]{new(10,20),new(10,41),new(38,41),new(38,20)});g.DrawLine(p,24,29,24,40);});
Icon("note",(g,p)=>{g.DrawLines(p,new Point[]{new(15,35),new(15,12),new(39,7),new(39,30)});g.DrawLine(p,15,18,39,13);g.FillEllipse(Brushes.White,3,30,14,11);g.FillEllipse(Brushes.White,27,25,14,11);});
foreach(int direction in new[]{1,-1})
foreach(int count in new[]{1,2,3})
{
    Icon((direction==1?"next":"prev")+count,(g,p)=>{
        if(direction==-1){g.TranslateTransform(48,0);g.ScaleTransform(-1,1);}
        for(int i=0;i<Math.Min(count,2);i++)
        {
            int x=count==1?14:4+16*i;
            g.FillPolygon(Brushes.White,new Point[]{new(x,9),new(x+17,24),new(x,39)});
        }
        if(count==3)g.DrawLine(p,41,11,41,37);
    });
}

// Visual guide for the mouse bindings. Both diagrams share the same silhouette.
foreach(bool right in new[]{true,false})
Draw(right?"mouse-right":"mouse-middle",240,342,g=>{
    using var body=Round(24,10,192,312,96);
    using var shadow=Round(24,19,192,312,96);
    using var rim=new Pen(C("184879"),10){LineJoin=LineJoin.Round};
    using var shade=new SolidBrush(FromArgb(70,31,107,155));
    using var enamel=new LinearGradientBrush(new Rectangle(24,10,192,312),White,C("BEE9F8"),75);
    using var accent=new LinearGradientBrush(new Rectangle(120,10,96,125),C("FF92A3"),C("EB336C"),90);
    g.FillPath(shade,shadow);
    g.FillPath(enamel,body);
    if(right){
        g.SetClip(body);
        g.FillRectangle(accent,120,8,103,135);
        g.ResetClip();
    }
    g.DrawPath(rim,body);
    g.DrawLine(rim,120,10,120,143);
    g.DrawLine(rim,24,143,216,143);
    using var cavity=Round(93,39,54,90,27);
    using var wheel=Round(103,49,34,70,17);
    using var ink=new SolidBrush(C("184879"));
    using var sky=new SolidBrush(C("5ECEE4"));
    g.FillPath(ink,cavity);
    g.FillPath(right?sky:accent,wheel);
    using var grip=new Pen(FromArgb(188,White),3);
    for(int i=0;i<4;i++)g.DrawLine(grip,110,69+i*9,130,69+i*9);
    g.FillPolygon(sky,Star(120,242,26));
    g.FillPolygon(Brushes.White,Star(120,240,17));
});
Icon("feather",(g,p)=>{
    using var quill=new GraphicsPath();
    quill.AddBezier(8,36,6,24,19,5,43,4);
    quill.AddBezier(43,4,43,15,38,21,34,24);
    quill.AddLines(new Point[]{new(34,24),new(26,25),new(31,28),new(22,34),new(12,36)});
    quill.CloseFigure();
    g.FillPath(Brushes.White,quill);
    g.DrawBezier(p,4,44,10,33,22,24,35,12);
    g.CompositingMode=CompositingMode.SourceCopy;
    using var cut=new Pen(Transparent,2.5f);
    g.DrawLine(cut,11,34,36,11);
});
Icon("unbind",(g,p)=>{g.DrawEllipse(p,6,6,36,36);g.DrawLine(p,11,37,37,11);});
foreach(bool save in new[]{true,false})
Icon(save?"save":"load",(g,p)=>{
    g.DrawLines(p,new Point[]{new(5,31),new(5,40),new(43,40),new(43,31)});
    if(!save){g.TranslateTransform(0,36);g.ScaleTransform(1,-1);}
    g.DrawLine(p,24,4,24,31);
    g.DrawLines(p,new Point[]{new(12,19),new(24,31),new(36,19)});
});

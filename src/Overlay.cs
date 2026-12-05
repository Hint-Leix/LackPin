using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace LackPin {
internal static class Art {
 public static void Glyph(Graphics g, float x,float y,float size,float pin,Color ink,Color halo){
  var st=g.Save(); g.TranslateTransform(x,y+size*.056f*pin);g.ScaleTransform(size/24f,size/24f);g.RotateTransform(32*(1-pin));
  using(var path=new GraphicsPath()){
   path.StartFigure();path.AddLine(-5.3f,-8,5.3f,-8);path.StartFigure();path.AddLines(new[]{new PointF(-3.7f,-7.8f),new PointF(-3.1f,0),new PointF(-6,3.6f),new PointF(6,3.6f),new PointF(3.1f,0),new PointF(3.7f,-7.8f)});path.StartFigure();path.AddLine(0,3.9f,0,10);
   using(var p=new Pen(halo,3.6f)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;g.DrawPath(p,path);}
   using(var p=new Pen(ink,1.75f)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;g.DrawPath(p,path);}
  }g.Restore(st);
 }
 public static GraphicsPath Round(RectangleF r,float d){var p=new GraphicsPath();float k=Math.Min(d*2,Math.Min(r.Width,r.Height));p.AddArc(r.X,r.Y,k,k,180,90);p.AddArc(r.Right-k,r.Y,k,k,270,90);p.AddArc(r.Right-k,r.Bottom-k,k,k,0,90);p.AddArc(r.X,r.Bottom-k,k,k,90,90);p.CloseFigure();return p;}
}
// Retarget against the last displayed opacity, not against the idle polling interval.
internal sealed class Fade {
 float from,goal; long since; int duration;
 public void Reset(){from=goal=0;since=0;duration=0;}
 public float Step(float shown,float target,long now,int rise,int fall,bool animate){
  if(!animate){from=goal=target;since=now;duration=0;return target;}
  if(target!=goal){from=shown;goal=target;since=now;duration=target>shown?rise:fall;}
  if(duration==0||from==goal||now-since>=duration)return goal;
  float u=(float)Math.Max(0,now-since)/duration;
  return from+(goal-from)*(u*u*(3-2*u));
 }
}
// Travel, not opacity: a small overshoot on opening and a smooth return from the current position.
internal sealed class EdgeTravel {
 float from,goal;long since;int duration;
 public void Reset(){from=goal=0;since=0;duration=0;}
 public float Step(float current,bool open,long now,bool animate){
  float next=open?1:0;if(!animate){from=goal=next;duration=0;return next;}
  if(next!=goal){from=current;goal=next;since=now;duration=Math.Max(70,(int)((open?225:165)*Math.Min(1,Math.Abs(goal-from))));}
  if(duration==0||now-since>=duration||from==goal)return goal;
  float u=(float)Math.Max(0,now-since)/duration,m=u-1;
  float curve=open?1+2.45f*m*m*m+1.45f*m*m:u*u*(3-2*u);
  return from+(goal-from)*curve;
 }
}
internal class Overlay:NativeWindow,IDisposable {
 internal readonly IntPtr Target; readonly Engine e; public Rectangle Box; public bool On,Down,Hot,Floating; public float Alpha,State,Hover; Point origin; bool dark; long lastTheme=-10000;
 internal readonly Fade Visibility=new Fade(), Highlight=new Fade();
 internal readonly EdgeTravel Travel=new EdgeTravel();internal bool Pop,FromAbove;internal float Lift;
 // For a maximized window use the monitor's usable top edge, not desktop Y=0.
 // Move the intact button down from outside that edge and expose only its visible rows.
 internal int DropOffset {get{return (int)Math.Round((Box.Height+Math.Max(1,Box.Height/8))*Lift)-Box.Height;}}
 internal int SourceY {get{return FromAbove?Math.Min(Box.Height,Math.Max(0,-DropOffset)):0;}}
 internal Rectangle VisibleBox {get{if(!Pop)return Box;if(FromAbove){int y=DropOffset;return new Rectangle(Box.X,Box.Y+Math.Max(0,y),Box.Width,Box.Height-SourceY);}int seam=Math.Max(1,(int)Math.Round(Box.Height*.055)),height=Math.Max(0,Math.Min(Box.Height,(int)Math.Round((Box.Height-seam)*Lift)));return new Rectangle(Box.X,Box.Bottom-height,Box.Width,height);}}
 public Overlay(Engine engine,IntPtr target,bool pinned){e=engine;Target=target;State=pinned?1:0;CreateHandle(new CreateParams{Caption="LackPin Overlay",Style=unchecked((int)0x80000000),ExStyle=W.TOOL|W.NOACTSTYLE|W.LAYER});}
 public void Stop(){if(On)W.ShowWindow(Handle,0);On=false;Alpha=Hover=Lift=0;Travel.Reset();Hot=false;Visibility.Reset();Highlight.Reset();if(Down){Down=false;if(W.GetCapture()==Handle)W.ReleaseCapture();}}
 public void Order(bool pin){if(W.Pinned(Handle)!=pin)W.SetWindowPos(Handle,pin?W.Top:W.NotTop,0,0,0,0,W.NOACT|W.NOMOVE|W.NOSIZE|W.NOOWNER);
  var prev=W.GetWindow(Target,3);if(prev!=Handle && prev!=Target){IntPtr after=prev;if(prev==IntPtr.Zero||(!pin&&W.Pinned(prev)))after=pin?W.Top:IntPtr.Zero;W.SetWindowPos(Handle,after,0,0,0,0,W.NOACT|W.NOMOVE|W.NOSIZE|W.NOOWNER);}}
#if VERIFY
 public Bitmap TestSurface;
#endif
 public void Draw(long t){var visible=VisibleBox;if(visible.Width<1||visible.Height<1)return;if(t-lastTheme>1000){int v;dark=W.DwmInt(Target,20,out v,4)==0&&v!=0;lastTheme=t;}
  using(var bm=new Bitmap(Box.Width,Box.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(bm)){g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.Transparent);
    // A nearly transparent hit rectangle keeps open line art clickable between strokes.
    using(var b=new SolidBrush(Color.FromArgb(5,100,110,110)))g.FillRectangle(b,0,0,bm.Width,bm.Height);
    float s=Box.Height/25f;var r=new RectangleF(1*s,1*s,bm.Width-2*s,bm.Height-2*s);
    if(Floating){using(var plate=Art.Round(r,8*s))using(var fill=new SolidBrush(dark?Color.FromArgb(246,47,54,54):Color.FromArgb(246,248,250,248)))using(var border=new Pen(Color.FromArgb(100,115,141,130),s)){g.FillPath(fill,plate);g.DrawPath(border,plate);}}
    using(var path=Art.Round(r,6*s))using(var b=new SolidBrush(Color.FromArgb((int)(Hover*(Down?57:33)),dark?Color.White:Color.FromArgb(55,103,93))))g.FillPath(b,path);
    Color a=dark?Color.FromArgb(231,235,234):Color.FromArgb(69,78,78),b1=dark?Color.FromArgb(133,230,202):Color.FromArgb(14,112,86);
    var c=Color.FromArgb((int)(a.R+(b1.R-a.R)*State),(int)(a.G+(b1.G-a.G)*State),(int)(a.B+(b1.B-a.B)*State));Art.Glyph(g,bm.Width*.5f,bm.Height*.49f,Math.Min(22*s,bm.Height*.87f),State*State*(3-2*State),c,Color.FromArgb(150,dark?Color.Black:Color.White));}
#if VERIFY
   if(TestSurface!=null)TestSurface.Dispose();TestSurface=(Bitmap)bm.Clone();
#endif
   var screen=W.GetDC(IntPtr.Zero);var mem=W.CreateCompatibleDC(screen);var hb=bm.GetHbitmap(Color.FromArgb(0));var old=W.SelectObject(mem,hb);
   try{// Crop the full-size artwork rather than scaling it. Hidden pixels have no native hit area.
    var p=new W.Pt(visible.X,visible.Y);var sz=new W.Sz(visible.Width,visible.Height);var src=new W.Pt(0,SourceY);var blend=new W.Blend{op=0,alpha=(byte)(255*Math.Max(0,Math.Min(1,Alpha))),format=1};W.UpdateLayeredWindow(Handle,screen,ref p,ref sz,mem,ref src,0,ref blend,2);}finally{W.SelectObject(mem,old);W.DeleteObject(hb);W.DeleteDC(mem);W.ReleaseDC(IntPtr.Zero,screen);}}
  if(!On){W.ShowWindow(Handle,8);On=true;Order(W.Pinned(Target));}
 }
 protected override void WndProc(ref Message m){switch(m.Msg){case 0x21:m.Result=(IntPtr)3;return;case 0x84:m.Result=(IntPtr)1;return;
 case 0x201: {W.Pt p;W.GetCursorPos(out p);origin=new Point(p.X,p.Y);Down=true;W.SetCapture(Handle);e.RefreshSoon();return;}
 case 0x200: if(Down){W.Pt p;W.GetCursorPos(out p);int d=Math.Max(4,Box.Height/6);if(Math.Abs(p.X-origin.X)>=d||Math.Abs(p.Y-origin.Y)>=d){Down=false;W.ReleaseCapture();Stop();if(!Floating)W.PostMessage(Target,0xA1,(IntPtr)2,W.Packed(p.X,p.Y));}}return;
 case 0x202: if(Down){Down=false;W.ReleaseCapture();W.Pt p;W.GetCursorPos(out p);if(VisibleBox.Contains(p.X,p.Y))e.Toggle(Target);}return;
 case 0x215: Down=false;break;}base.WndProc(ref m);}
 public void Dispose(){Stop();if(Handle!=IntPtr.Zero)DestroyHandle();}
}
}



using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
namespace LackPin {
internal sealed class Entry {
 internal IntPtr H; internal uint Pid,Tid; internal Overlay O; internal bool Changed,Original,Last;
 internal Rectangle Pos,Win; internal long Validate=-9999; internal bool HoverBand; internal int Slot; internal bool Custom,UsePop,Revealed; internal long EdgeSince=-1;
 internal Entry(IntPtr h){H=h;Tid=W.GetWindowThreadProcessId(h,out Pid);string cls=W.Class(h);Custom=cls.StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)||cls.StartsWith("Qt",StringComparison.Ordinal)||cls.StartsWith("Mozilla",StringComparison.Ordinal)||cls.StartsWith("WinUIDesktop",StringComparison.Ordinal)||(W.GetWindowLong(h,-16)&W.CAPTION)!=W.CAPTION;}
 internal bool Alive(){uint p;return Tid==W.GetWindowThreadProcessId(H,out p)&&p==Pid;}
}
internal class Pump:NativeWindow,IDisposable {
 internal Engine E;
 public Pump(Engine e){E=e;CreateHandle(new CreateParams{Caption="LackPin Control",Parent=(IntPtr)(-3)});}
 protected override void WndProc(ref Message m){if(m.Msg==0x8001){E.ShowDesk();return;}if(m.Msg==0x8002){E.Frame();return;}base.WndProc(ref m);}
 public void Dispose(){DestroyHandle();}
}
internal class Engine:ApplicationContext {
 internal const string Brand="LackPin";internal Pump Pump;internal Desk Desk;internal string Notice="";internal bool Testing;
 readonly Dictionary<IntPtr,Entry> entries=new Dictionary<IntPtr,Entry>(); readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer(); readonly Stopwatch clock=Stopwatch.StartNew(); long last; bool frame,ending,scheduled,animate; IntPtr moving; internal IntPtr Previous;
 delegate void EventFn(IntPtr hook,uint ev,IntPtr h,int obj,int child,uint tid,uint time);
 [DllImport("user32")]static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,EventFn cb,uint pid,uint tid,uint flags);
 [DllImport("user32")]static extern bool UnhookWinEvent(IntPtr h);EventFn cb;List<IntPtr> hooks=new List<IntPtr>();
 internal Engine(bool test){Testing=test;animate=W.Animations();Pump=new Pump(this);cb=OnNative;Hook(3,3);Hook(0xA,0xB);Hook(0x16,0x17);Hook(0x8001,0x8001);Hook(0x800B,0x800B);timer.Interval=80;timer.Tick+=delegate{Frame();};timer.Start();}
 void Hook(uint a,uint b){var h=SetWinEventHook(a,b,IntPtr.Zero,cb,0,0,0);if(h!=IntPtr.Zero)hooks.Add(h);}
 void OnNative(IntPtr hook,uint ev,IntPtr h,int obj,int child,uint tid,uint time){if(ending||h==IntPtr.Zero||obj!=0||child!=0)return;
  if(ev==0x8001){Entry item;if(entries.TryGetValue(h,out item)&&!W.IsWindow(h))Drop(h);return;}
  if(ev==0xA)moving=h;if(ev==0xB)moving=IntPtr.Zero;
  if(ev==3||entries.ContainsKey(h)){Entry t;if(entries.TryGetValue(h,out t))t.Validate=-9999;RefreshSoon();}}
 internal void RefreshSoon(){if(ending||scheduled)return;scheduled=true;W.PostMessage(Pump.Handle,0x8002,IntPtr.Zero,IntPtr.Zero);}
 static bool Eligible(IntPtr h){
  if(h==IntPtr.Zero||!W.IsWindowVisible(h)||W.IsIconic(h))return false;
  int ex=W.GetWindowLong(h,-20),style=W.GetWindowLong(h,-16);if((ex&(W.TOOL|W.NOACTSTYLE))!=0||(style&0x40000000)!=0)return false;
  int cloak;if(W.DwmInt(h,14,out cloak,4)==0&&cloak!=0)return false;
  if((style&W.CAPTION)==W.CAPTION)return true;
  // Only consider ordinary top-level app windows, not shell helpers, menus or owned popups.
  if(W.GetAncestor(h,2)!=h||W.GetWindow(h,4)!=IntPtr.Zero)return false;
  string cl=W.Class(h);if(cl=="Progman"||cl=="WorkerW"||cl=="Shell_TrayWnd"||cl=="Shell_SecondaryTrayWnd"||cl.StartsWith("#",StringComparison.Ordinal)||cl=="Windows.UI.Core.CoreWindow"||(W.Title(h).Length==0&&(ex&0x40000)==0))return false;
  W.R r;if(!W.GetWindowRect(h,out r)||r.Rect.Width<160||r.Rect.Height<80)return false;return true;
 }
 Entry Track(IntPtr h){Entry t;if(!entries.TryGetValue(h,out t)){t=new Entry(h);entries.Add(h,t);}return t;}
 void Drop(IntPtr h){Entry t;if(entries.TryGetValue(h,out t)){entries.Remove(h);if(t.O!=null)t.O.Dispose();}}
 internal void Toggle(IntPtr h){if(!Eligible(h))return;Entry t=Track(h);bool cur=W.Pinned(h);bool ok=W.SetWindowPos(h,cur?W.NotTop:W.Top,0,0,0,0,W.NOMOVE|W.NOSIZE|W.NOACT|W.NOOWNER);if(ok&&W.Pinned(h)!=cur){if(!t.Changed)t.Original=cur;t.Last=!cur;t.Changed=t.Last!=t.Original;Notice="";}else Notice="这个窗口未允许改变置顶状态。";t.Validate=-9999;RefreshSoon();if(Desk!=null)Desk.Sync();}
 // Do not draw on controls: the entire intended slot must report native draggable-caption hits.
 static bool ClearSlot(IntPtr h,Rectangle r){int x=r.X+2,R=r.Right-3,y=r.Y+3,B=r.Bottom-4,c=r.X+r.Width/2,m=r.Y+r.Height/2;return W.CaptionAt(h,c,m)&&W.CaptionAt(h,x,y)&&W.CaptionAt(h,R,y)&&W.CaptionAt(h,x,B)&&W.CaptionAt(h,R,B);}
 static bool UnderTarget(IntPtr target,Overlay own,W.Pt p){
 var h=W.GetAncestor(W.WindowFromPoint(p),2);return h==target||(own!=null&&h==own.Handle);
 }
 static int MeasureCaption(string title){using(var font=SystemFonts.CaptionFont)return TextRenderer.MeasureText(title,font,new Size(32000,100),TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;}
 static int Limit(int v,int a,int b){return Math.Max(a,Math.Min(b,v));}
 internal void Frame(){scheduled=false;if(frame||ending)return;frame=true;try{long now=clock.ElapsedMilliseconds;float dt=Math.Min(100,Math.Max(1,now-last));last=now;bool fast=false;
  W.Pt p;W.GetCursorPos(out p);IntPtr fg=W.GetForegroundWindow();if(Eligible(fg))Track(fg);
  foreach(var t in new List<Entry>(entries.Values)){if(!t.Alive()){Drop(t.H);continue;}bool pin=W.Pinned(t.H),active=t.H==fg;
   if(!active&&!pin&&(t.O==null||!t.O.On)){if(t.O!=null)t.O.Stop();if(!t.Changed)Drop(t.H);continue;}
   if(!Eligible(t.H)||moving==t.H){if(t.O!=null)t.O.Stop();continue;}
   W.R wr,vis;if(!W.GetWindowRect(t.H,out wr))continue;if(W.DwmRect(t.H,9,out vis,16)!=0)vis=wr;Rectangle rect=vis.Rect;
   var monitor=Screen.FromHandle(t.H);var work=monitor.WorkingArea;bool zoom=W.IsZoomed(t.H);if(!zoom&&rect.Left<=monitor.Bounds.Left&&rect.Top<=monitor.Bounds.Top&&rect.Right>=monitor.Bounds.Right&&rect.Bottom>=monitor.Bounds.Bottom){if(t.O!=null)t.O.Stop();continue;}if(zoom)rect=Rectangle.Intersect(rect,work);
   uint dpi=W.GetDpiForWindow(t.H);if(dpi<72)dpi=96;float s=dpi/96f;int bandH=W.GetSystemMetricsForDpi(4,dpi);int top=rect.Top;
   if(!pin&&(t.O==null||(!t.O.On&&!t.O.Down))&&(p.Y<top||p.Y>top+W.D(72,s)||p.X<rect.Left||p.X>=rect.Right)){if(t.O!=null)t.O.Stop();t.HoverBand=false;t.EdgeSince=-1;t.Revealed=false;continue;}
   W.R buttons;bool hasButtons=W.DwmRect(t.H,5,out buttons,16)==0&&buttons.r>buttons.l&&buttons.b>buttons.t&&(buttons.r-buttons.l)<rect.Width;
   int end=hasButtons?wr.l+buttons.l:rect.Right-W.D(140,s);if(hasButtons){int low=wr.t+buttons.b;if(low>top+W.D(15,s)&&low<top+W.D(66,s))bandH=low-top;}bandH=Limit(bandH,W.D(18,s),W.D(53,s));
   // Standard resizable windows have a top resize strip; never let the pin steal it.
   var tb=new W.Bar{size=Marshal.SizeOf(typeof(W.Bar)),state=new int[6]};if(W.GetTitleBarInfo(t.H,ref tb)&&(tb.state[0]&0x8000)==0&&tb.rect.t>=top&&tb.rect.t<top+W.D(18,s)&&tb.rect.b>tb.rect.t+W.D(13,s)&&tb.rect.b<=top+W.D(68,s)){top=tb.rect.t;bandH=Limit(tb.rect.b-top,W.D(17,s),W.D(50,s));}
   var band=new Rectangle(rect.X,rect.Top,rect.Width,Math.Max(top+bandH-rect.Top,W.D(44,s)));bool inBand=band.Contains(p.X,p.Y);bool onChip=t.O!=null&&t.O.On&&t.O.VisibleBox.Contains(p.X,p.Y)&&UnderTarget(t.H,t.O,p);bool over=(active||pin)&&((inBand&&UnderTarget(t.H,t.O,p))||onChip);bool want=pin||over||(t.O!=null&&t.O.Down);
   if(!over){t.EdgeSince=-1;t.Revealed=false;}
   if(!want&&!t.Win.IsEmpty&&t.Win!=rect){if(t.O!=null)t.O.Stop();t.HoverBand=false;continue;}
   if(!want&&(t.O==null||!t.O.On)){if(t.O!=null)t.O.Stop();t.HoverBand=false;continue;}
   if(want&&(now-t.Validate>(pin?550:280)||t.Win!=rect||(!t.HoverBand&&over))){t.Validate=now;t.Win=rect;int bh=Limit(bandH-W.D(3,s),W.D(16,s),W.D(27,s)),bw=Limit(bandH+W.D(3,s),W.D(22,s),W.D(33,s));int yy=top+(bandH-bh)/2;
    t.UsePop=zoom||t.Custom||W.ClientCoversCaption(t.H,rect,s);
    int safeLeft=rect.Left+W.D(40,s);if(!t.UsePop)safeLeft+=MeasureCaption(W.Title(t.H));
    int cx=rect.Left+(rect.Width-bw)/2, right=end-bw-W.D(7,s);Rectangle found=Rectangle.Empty;int slot=0;
    // The draggable area may be below the resize strip or between tabs, not exactly at either of two fixed points.
    if(!t.UsePop&&!W.IsHungAppWindow(t.H)){
     var search=Stopwatch.StartNew();for(int row=0;row<2&&found.IsEmpty&&search.ElapsedMilliseconds<36;row++){
      int h=row==0?bh:Math.Max(W.D(15,s),bh-W.D(8,s)),y=row==0?yy:yy+bh-h;
      int jump=bw+W.D(9,s);int[] points={cx,right,cx+jump,cx-jump,cx+2*jump,cx-2*jump,right-jump,rect.Left+W.D(52,s)};
      foreach(int x in points){if(x<safeLeft||x+bw>end-W.D(4,s))continue;var q=new Rectangle(x,y,bw,h);if(ClearSlot(t.H,q)){found=q;break;}if(search.ElapsedMilliseconds>=36)break;}
     }
    }
    if(found.IsEmpty){int h=W.D(26,s),w=W.D(34,s);int x=rect.Left+(rect.Width-w)/2;var outside=new Rectangle(x,rect.Top-h,w,h);
     if(!zoom&&rect.Width>W.D(100,s)&&work.Contains(outside)){found=outside;slot=1;}
     else if(rect.Width>W.D(160,s)){var inside=new Rectangle(x,zoom?work.Top:rect.Top+W.D(16,s),w,h);if(work.Contains(inside)){found=inside;slot=2;}}
    }
    if(t.Slot!=slot||t.Pos!=found){if(t.Slot!=slot&&t.O!=null)t.O.Stop();t.Revealed=false;t.EdgeSince=-1;}t.Slot=slot;t.Pos=found;}
   // In an unrecognised maximized title bar, reveal a temporary chip only on deliberate top-centre dwell.
   // Do not keep a permanent click target over a tab or a text field.
   bool detectedOver=over;if(t.Slot==2){int mx=rect.Left+rect.Width/2;bool arm=over&&Math.Abs(p.X-mx)<=W.D(46,s)&&p.Y>=rect.Top&&p.Y<rect.Top+W.D(16,s);bool bridge=over&&Math.Abs(p.X-mx)<=t.Pos.Width/2+W.D(8,s)&&p.Y>=rect.Top&&p.Y<t.Pos.Bottom;
    if(arm){if(t.EdgeSince<0)t.EdgeSince=now;if(now-t.EdgeSince>=450)t.Revealed=true;}else{t.EdgeSince=-1;if(!bridge&&!onChip)t.Revealed=false;}
    over=t.Revealed&&(onChip||arm||bridge);want=over||(t.O!=null&&t.O.Down);
   }else if(t.Slot==1){want=over||(t.O!=null&&t.O.Down);}
   t.HoverBand=detectedOver;if(t.Pos.IsEmpty){if(t.O!=null)t.O.Stop();continue;}if(t.O==null)t.O=new Overlay(this,t.H,pin);var o=t.O;bool relocate=o.Box!=t.Pos||o.Floating!=(t.Slot!=0);bool pop=t.UsePop&&t.Slot!=0;bool fromAbove=zoom&&t.Slot==2;if(o.Pop!=pop||o.FromAbove!=fromAbove){o.Stop();relocate=true;}o.Box=t.Pos;o.Floating=t.Slot!=0;o.Pop=pop;o.FromAbove=fromAbove;
   if((want&&(!o.On||relocate||now-t.Validate<5))||(!want&&o.On&&W.Pinned(o.Handle)!=pin))o.Order(pin);
   bool hot=o.VisibleBox.Contains(p.X,p.Y)&&UnderTarget(t.H,o,p);float aa=over||o.Down?1f:pin&&t.Slot==0?0.62f:0f,ss=pin?1:0,hh=hot?1:0;float a=o.Alpha,b=o.State,c=o.Hover;bool wasHot=o.Hot;o.Hot=hot;
   float prevLift=o.Lift;bool pending;
   if(pop){o.Lift=o.Travel.Step(prevLift,want,now,animate);o.Alpha=1;o.Hover=hh;pending=o.Lift!=(want?1:0);}
   else{o.Alpha=o.Visibility.Step(a,aa,now,220,320,animate);o.Hover=o.Highlight.Step(c,hh,now,150,220,animate);pending=o.Alpha!=aa;}
   o.State=Approach(b,ss,dt/170);
   if(pop?o.VisibleBox.Height==0:o.Alpha<=0){if(want)fast=true;else o.Stop();continue;}
   if(!o.On||relocate||prevLift!=o.Lift||a!=o.Alpha||b!=o.State||c!=o.Hover||wasHot!=hot)o.Draw(now);
   fast|=(pending||o.State!=ss||o.Hover!=hh||o.Down);}
  if(Previous!=fg){Previous=fg;if(Desk!=null)Desk.Sync();}timer.Interval=fast?15:65;
 } finally{frame=false;}}
 float Approach(float a,float b,float f){return !animate?b:a<b?Math.Min(b,a+f):Math.Max(b,a-f);}
 internal bool Registered {get{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){return k!=null&&String.Equals(k.GetValue("LackPin.Desktop") as string,Launch,StringComparison.OrdinalIgnoreCase);}}}
 static string Launch{get{return "\""+Application.ExecutablePath+"\" --background";}}
 internal void SetAuto(bool yes){if(Testing)return;using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(yes)k.SetValue("LackPin.Desktop",Launch);else k.DeleteValue("LackPin.Desktop",false);}}
 internal void ShowDesk(){if(Desk==null||Desk.IsDisposed){Desk=new Desk(this);Desk.FormClosed+=delegate{Desk=null;};}if(Desk.WindowState==FormWindowState.Minimized)Desk.WindowState=FormWindowState.Normal;Desk.Show();W.ShowWindow(Desk.Handle,5);Desk.Activate();Desk.Sync();}
 protected override void ExitThreadCore(){if(ending)return;ending=true;timer.Stop();foreach(var hook in hooks)UnhookWinEvent(hook);foreach(var t in new List<Entry>(entries.Values)){if(t.Changed&&t.Alive()&&W.Pinned(t.H)==t.Last)W.SetWindowPos(t.H,t.Original?W.Top:W.NotTop,0,0,0,0,W.NOMOVE|W.NOSIZE|W.NOOWNER|W.NOACT);Drop(t.H);}if(Desk!=null)Desk.Close();Pump.Dispose();timer.Dispose();base.ExitThreadCore();}
}
}







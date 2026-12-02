using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace LackPin {
internal static class Ink {
 internal static Color Paper=Color.FromArgb(249,249,245),Text=Color.FromArgb(31,48,46),Soft=Color.FromArgb(76,95,90),Line=Color.FromArgb(210,219,211),Green=Color.FromArgb(17,103,83),Mint=Color.FromArgb(224,240,229);
 internal static void T(Graphics g,string text,float x,float y,float sz,Color color,bool bold=false,bool mono=false){using(var f=new Font(mono?"Consolas":"Microsoft YaHei UI",sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))using(var b=new SolidBrush(color))using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()){fmt.FormatFlags|=StringFormatFlags.NoWrap;g.DrawString(text,f,b,x,y,fmt);}}
 internal static void R(Graphics g,float x,float y,float w,float h,float r,Color c,Color stroke){using(var p=Art.Round(new RectangleF(x,y,w,h),r))using(var b=new SolidBrush(c)){g.FillPath(b,p);if(stroke.A>0)using(var pen=new Pen(stroke,1))g.DrawPath(pen,p);}}
 internal static void L(Graphics g,float x,float y,float X,float Y,Color col,float w=1){using(var p=new Pen(col,w))g.DrawLine(p,x,y,X,Y);}
}
internal class ActionBtn:Button{
 readonly bool solid;bool hover,press;internal ActionBtn(string name,bool primary){solid=primary;Text=name;AccessibleName=name;AccessibleRole=AccessibleRole.PushButton;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);TabStop=true;}
 protected override void OnMouseEnter(EventArgs a){base.OnMouseEnter(a);hover=true;Invalidate();}protected override void OnMouseLeave(EventArgs a){base.OnMouseLeave(a);hover=false;press=false;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs a){base.OnMouseDown(a);press=true;Invalidate();}protected override void OnMouseUp(MouseEventArgs a){base.OnMouseUp(a);press=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Ink.Paper);g.SmoothingMode=SmoothingMode.AntiAlias;float s=W.GetDpiForWindow(Handle)/96f;if(s<=0)s=1;Color bg=solid?(press?Ink.Text:hover?Color.FromArgb(22,121,96):Ink.Green):(hover?Ink.Mint:Ink.Paper);Ink.R(g,s,s,Width-2*s,Height-2*s,7*s,bg,solid?Color.Transparent:Ink.Line);using(var f=new Font("Microsoft YaHei UI",13*s,FontStyle.Regular,GraphicsUnit.Pixel))TextRenderer.DrawText(g,Text,f,ClientRectangle,solid?Color.White:Ink.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);if(Focused&&ShowFocusCues){var b=ClientRectangle;b.Inflate(-(int)(5*s),-(int)(5*s));ControlPaint.DrawFocusRectangle(g,b);}}
}
internal class Desk:Form {
 internal readonly Engine E;internal Compare Other;readonly ActionBtn compare,hide; readonly CheckBox auto;bool closingToBack,loading;bool state;float ScaleNow{get{uint d=W.GetDpiForWindow(Handle);return d>0?d/96f:1;}}
 internal Desk(Engine e){E=e;Text="LackPin · 试用台";AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;BackColor=Ink.Paper;DoubleBuffered=true;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedSingle;compare=new ActionBtn("打开对照窗口  ↗",true);hide=new ActionBtn("转入后台",false);Controls.Add(compare);Controls.Add(hide);
  auto=new CheckBox{Text="登录时自动启动",AutoSize=false,BackColor=Ink.Paper,ForeColor=Ink.Soft,AccessibleName="登录时自动启动"};Controls.Add(auto);compare.Click+=delegate{ShowOther();};hide.Click+=delegate{closingToBack=true;if(Other!=null)Other.Close();Close();};auto.CheckedChanged+=delegate{if(loading)return;try{E.SetAuto(auto.Checked);}catch(Exception){E.Notice="未能更改自启动选项。";Sync();}};Shown+=delegate{Sync();};}
 protected override void OnHandleCreated(EventArgs a){base.OnHandleCreated(a);if(compare!=null)LayoutUI();}
 void LayoutUI(){float s=ScaleNow;ClientSize=new Size(W.D(610,s),W.D(361,s));compare.SetBounds(W.D(32,s),W.D(243,s),W.D(153,s),W.D(40,s));hide.SetBounds(W.D(494,s),W.D(310,s),W.D(84,s),W.D(32,s));auto.SetBounds(W.D(32,s),W.D(309,s),W.D(151,s),W.D(34,s));var old=auto.Font;auto.Font=new Font("Microsoft YaHei UI",12*s,FontStyle.Regular,GraphicsUnit.Pixel);if(old!=Control.DefaultFont)old.Dispose();Invalidate();}
 protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0x2e0&&compare!=null&&IsHandleCreated)LayoutUI();}
 internal void Sync(){if(IsDisposed)return;state=W.Pinned(Handle);loading=true;try{auto.Checked=E.Registered;}catch{}finally{loading=false;}Invalidate();}
 internal void ShowOther(){if(Other==null||Other.IsDisposed){Other=new Compare(this);Other.FormClosed+=delegate{Other=null;};}if(Other.WindowState==FormWindowState.Minimized)Other.WindowState=FormWindowState.Normal;Other.Show();Other.Activate();}
 protected override void OnFormClosed(FormClosedEventArgs a){if(Other!=null)Other.Close();base.OnFormClosed(a);if(!closingToBack)E.ExitThread();}
 protected override void OnPaint(PaintEventArgs ev){base.OnPaint(ev);var g=ev.Graphics;float s=ScaleNow;g.ScaleTransform(s,s);g.SmoothingMode=SmoothingMode.AntiAlias;
  Ink.R(g,32,27,26,26,7,Ink.Green,Color.Transparent);Art.Glyph(g,45,40,18,1,Color.White,Color.Transparent);Ink.T(g,"LackPin",68,28,17,Ink.Text,true);Ink.T(g,"/   DESKTOP UTILITY",150,34,11,Ink.Soft,false,true);
  Ink.R(g,477,28,101,25,12,state?Ink.Mint:Color.FromArgb(237,240,233),Color.Transparent);using(var b=new SolidBrush(state?Ink.Green:Color.FromArgb(133,146,136)))g.FillEllipse(b,491,38,6,6);Ink.T(g,state?"本窗已置顶":"本窗未置顶",504,32,12,state?Ink.Green:Ink.Soft);
  Ink.L(g,32,68,578,68,Ink.Line);Ink.T(g,"01   /   交互试用",32,89,12,Ink.Green,true);Ink.T(g,"让窗口留在最前面。",30,113,29,Ink.Text,true);
  Ink.T(g,"把鼠标移到顶部标题栏，点击中央的图钉。",32,171,14,Ink.Soft);Ink.T(g,"再打开对照窗口，看看谁留在前面。",32,196,14,Ink.Soft);
  // Diagram: two miniature sheets; never looks like a second real pin control.
  Ink.R(g,431,111,130,91,8,Color.FromArgb(230,235,226),Color.FromArgb(180,195,180));Ink.L(g,431,129,560,129,Color.FromArgb(194,207,191));
  Ink.R(g,408,136,130,91,8,state?Color.FromArgb(219,239,222):Color.FromArgb(237,244,230),Color.FromArgb(130,159,139));Ink.L(g,409,156,537,156,Color.FromArgb(164,186,163));Art.Glyph(g,473,146,14,1,Ink.Green,Color.Transparent);
  Ink.T(g,"Aa",421,167,22,Ink.Green,false,true);Ink.L(g,454,180,517,180,Color.FromArgb(146,174,151),2);Ink.L(g,454,190,497,190,Color.FromArgb(173,193,172),2);Ink.L(g,422,209,481,209,Color.FromArgb(173,193,172),2);Ink.T(g,"FIG. 01  /  LAYERS",415,238,10,Ink.Soft,false,true);
  Ink.L(g,32,295,578,295,Ink.Line);Ink.T(g,E.Notice!=""?E.Notice:"找不到图钉？试试在窗口顶边正中停留半秒。",185,319,12,Ink.Soft);}
}
internal class Compare:Form {
 Desk main;public Compare(Desk host){main=host;Text="对照窗口";AutoScaleMode=AutoScaleMode.None;BackColor=Color.FromArgb(239,242,237);DoubleBuffered=true;ShowIcon=false;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.Manual;float s=W.GetDpiForWindow(host.Handle)/96f;ClientSize=new Size(W.D(383,s),W.D(205,s));Rectangle r=Screen.FromHandle(host.Handle).WorkingArea;Left=Math.Max(r.Left,Math.Min(r.Right-Width,host.Right-W.D(125,s)));Top=Math.Max(r.Top,Math.Min(r.Bottom-Height,host.Top+W.D(115,s)));}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;float s=W.GetDpiForWindow(Handle)/96f;g.ScaleTransform(s,s);g.SmoothingMode=SmoothingMode.AntiAlias;Ink.T(g,"02   /   层级对照",24,22,13,Ink.Green,true);Ink.T(g,"点一下这个窗口。",23,59,23,Ink.Text,true);Ink.T(g,"若试用台已置顶，两窗重叠的部分",24,111,14,Ink.Soft);Ink.T(g,"仍然会显示试用台。",24,136,14,Ink.Soft);}
}
}

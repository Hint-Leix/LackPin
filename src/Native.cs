using System;
using System.Text;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LackPin {
internal static class W {
 public static readonly IntPtr Top=new IntPtr(-1),NotTop=new IntPtr(-2);
 public const int NOACT=0x10,NOMOVE=2,NOSIZE=1,NOOWNER=0x200,NOZ=4,SHOW=0x40;
 public const int TOPMOST=8,TOOL=0x80,NOACTSTYLE=0x08000000,LAYER=0x80000;
 public const int CAPTION=0x00C00000;
 [StructLayout(LayoutKind.Sequential)] public struct Pt { public int X,Y; public Pt(int x,int y){X=x;Y=y;} }
 [StructLayout(LayoutKind.Sequential)] public struct Sz {public int w,h; public Sz(int x,int y){w=x;h=y;}}
 [StructLayout(LayoutKind.Sequential)] public struct R {public int l,t,r,b; public Rectangle Rect {get{return Rectangle.FromLTRB(l,t,r,b);}} }
 [StructLayout(LayoutKind.Sequential,Pack=1)] public struct Blend {public byte op,flags,alpha,format;}
 [StructLayout(LayoutKind.Sequential)] public struct Bar {public int size;public R rect;[MarshalAs(UnmanagedType.ByValArray,SizeConst=6)] public int[] state;}
#if VERIFY
 public static IntPtr TestFocus;
 public static IntPtr GetForegroundWindow(){return TestFocus;}
#else
 [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
#endif
 [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32")] public static extern bool IsWindow(IntPtr h);
 [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h,out R r);
 [DllImport("user32")] public static extern int GetWindowLong(IntPtr h,int idx);
 [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32")] public static extern IntPtr GetAncestor(IntPtr h,uint flag);
 [DllImport("user32")] public static extern IntPtr WindowFromPoint(Pt p);
 [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,int flags);
#if VERIFY
 public static Pt SimPointer;
 public static bool GetCursorPos(out Pt p){p=SimPointer;return true;}
#else
 [DllImport("user32")] public static extern bool GetCursorPos(out Pt p);
#endif
 [DllImport("user32")] public static extern bool GetTitleBarInfo(IntPtr h,ref Bar b);
 [DllImport("user32")] public static extern bool ShowWindow(IntPtr h,int cmd);
 [DllImport("user32")] public static extern IntPtr SetCapture(IntPtr h);
 [DllImport("user32")] public static extern bool ReleaseCapture();
 [DllImport("user32")] public static extern IntPtr GetCapture();
 [DllImport("user32")] public static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32")] public static extern int GetSystemMetricsForDpi(int metric,uint dpi);
 [DllImport("user32",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32",CharSet=CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32",CharSet=CharSet.Unicode)] public static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")] public static extern int DwmRect(IntPtr h,int attr,out R r,int bytes);
 [DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")] public static extern int DwmInt(IntPtr h,int attr,out int n,int bytes);
 [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32")] public static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr obj);
 [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Pt pos,ref Sz size,IntPtr dc,ref Pt src,uint key,ref Blend blend,uint flags);
 [DllImport("user32")] public static extern bool SystemParametersInfo(uint action,uint u,ref int value,uint f);
 public static bool Animations(){int yes=1;return !SystemParametersInfo(0x1042,0,ref yes,0)||yes!=0;}
 [DllImport("user32")] public static extern bool IsZoomed(IntPtr h);
 [DllImport("user32")] public static extern bool IsHungAppWindow(IntPtr h);
 public static string Class(IntPtr h){var s=new StringBuilder(160);GetClassName(h,s,s.Capacity);return s.ToString();}
 public static bool Pinned(IntPtr h){return (GetWindowLong(h,-20)&TOPMOST)!=0;}
 public static IntPtr Packed(int x,int y){return new IntPtr(unchecked((y<<16)|(x&65535)));}
 public static int D(float n,float s){return (int)Math.Round(n*s);}
 [DllImport("user32")]static extern bool ScreenToClient(IntPtr h,ref Pt p);
 [DllImport("user32")]static extern bool GetClientRect(IntPtr h,out R r);
 [DllImport("user32")]static extern IntPtr ChildWindowFromPointEx(IntPtr h,Pt p,uint flags);
 // Some custom frames retain WS_CAPTION but extend their client surface into the caption.
 public static bool ClientCoversCaption(IntPtr h,Rectangle rect,float scale){var cp=new Pt(rect.Left+rect.Width/2,rect.Top+D(12,scale));R r;return ScreenToClient(h,ref cp)&&GetClientRect(h,out r)&&r.Rect.Contains(cp.X,cp.Y);}
 public static bool CaptionAt(IntPtr h,int x,int y){var cp=new Pt(x,y);R r;
 if(ScreenToClient(h,ref cp)&&GetClientRect(h,out r)&&r.Rect.Contains(cp.X,cp.Y)){var child=ChildWindowFromPointEx(h,cp,1|2|4);if(child!=IntPtr.Zero&&child!=h)return false;}IntPtr v;return SendMessageTimeout(h,0x84,IntPtr.Zero,Packed(x,y),3,30,out v)!=IntPtr.Zero && v.ToInt64()==2;}
 public static string Title(IntPtr h){var s=new StringBuilder(320);GetWindowText(h,s,s.Capacity);return s.ToString();}
}
}




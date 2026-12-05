using System;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
[assembly: AssemblyTitle("LackPin")]
[assembly: AssemblyProduct("LackPin")]
[assembly: AssemblyVersion("0.2.4.0")]
namespace LackPin {
static class Program {
 [DllImport("user32")] static extern bool AllowSetForegroundWindow(uint pid);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 [STAThread] static void Main(string[] args){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool background=Array.IndexOf(args,"--background")>=0;bool first;using(var one=new Mutex(true,@"Local\LackPin.Desktop.C91E.v1",out first)){
   if(!first){if(!background){IntPtr p=FindWindowEx((IntPtr)(-3),IntPtr.Zero,null,"LackPin Control");if(p!=IntPtr.Zero){uint pid;W.GetWindowThreadProcessId(p,out pid);AllowSetForegroundWindow(pid);W.PostMessage(p,0x8001,IntPtr.Zero,IntPtr.Zero);}}return;}
   using(var engine=new Engine(false)){if(!background)engine.ShowDesk();Application.Run(engine);}
  }}
}}

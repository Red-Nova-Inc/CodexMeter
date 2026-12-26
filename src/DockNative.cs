using System;using System.Drawing;using System.Diagnostics;using System.IO;using System.Runtime.InteropServices;using System.Text;using System.Windows.Forms;
namespace Meter {
public struct DockSpot{public Rectangle R;public bool Inside;public DockSpot(Rectangle r,bool i){R=r;Inside=i;}}
public static class DockLayout{
static int Clamp(int n,int lo,int hi){return Math.Max(lo,Math.Min(n,Math.Max(lo,hi)));}
public static DockSpot Place(Rectangle rect,Rectangle work,int dpi,bool zoom,int corner,int extra=0){
double scale=Math.Max(96,Math.Min(480,dpi))/96d;Func<int,int> px=v=>(int)Math.Round(v*scale);Rectangle host=Rectangle.Intersect(rect,work);if(host.IsEmpty||host.Width<px(100)||host.Height<px(75))return new DockSpot(Rectangle.Empty,true);
int gap=px(7),w=px(Chip.FW),h=px(Chip.FH+extra),x,y;bool left=(corner==1||corner==3),bottom=corner>=2;
int farR=rect.Right+gap,farL=rect.Left-gap-w;bool canR=!zoom&&farR+w<=work.Right&&farR>=work.Left,canL=!zoom&&farL>=work.Left&&farL+w<=work.Right;
if(canR||canL){x=canR?farR:farL;y=bottom?host.Bottom-h-px(10):host.Top+px(53);return new DockSpot(new Rectangle(x,Clamp(y,work.Top,work.Bottom-h),w,Math.Min(h,work.Height)),false);}
w=Math.Min(px(Chip.CW),host.Width);h=Math.Min(px(Chip.CH+extra),host.Height);x=left?host.Left+gap:host.Right-gap-w;y=bottom?host.Bottom-h-px(12):host.Top+px(53);
return new DockSpot(new Rectangle(Clamp(x,host.Left,host.Right-w),Clamp(y,host.Top,host.Bottom-h),w,h),true);}
public static bool Visible(bool enabled,bool known,bool minimized,bool cloaked,bool isRoot,bool foreground,bool pinMatches){return enabled&&known&&!minimized&&!cloaked&&isRoot&&foreground&&pinMatches;}
}
internal class Target{public IntPtr H;public uint Pid;public Rectangle Bounds,Work;public int Dpi;public bool Zoom;}
internal static class Native{
[StructLayout(LayoutKind.Sequential)] struct RECT{public int l,t,r,b;public Rectangle Rect{get{return Rectangle.FromLTRB(l,t,r,b);}}}
[StructLayout(LayoutKind.Sequential)]struct MONITOR{public int cb;public RECT monitor,work;public uint flags;}
[DllImport("user32")]internal static extern IntPtr GetForegroundWindow();
[DllImport("user32")]internal static extern IntPtr GetAncestor(IntPtr h,int flag);
[DllImport("user32")]static extern IntPtr GetWindow(IntPtr h,int cmd);
[DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32")]internal static extern bool IsWindow(IntPtr h);
[DllImport("user32")]static extern bool IsIconic(IntPtr h);
[DllImport("user32")]static extern bool IsZoomed(IntPtr h);
[DllImport("user32")]static extern bool GetWindowRect(IntPtr h,out RECT r);
[DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")]static extern int Frame(IntPtr h,int a,out RECT r,int cb);
[DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")]static extern int Cloak(IntPtr h,int a,out int r,int cb);
[DllImport("user32")]static extern IntPtr MonitorFromWindow(IntPtr h,int flag);
[DllImport("user32",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr h,ref MONITOR m);
[DllImport("user32")]static extern uint GetDpiForWindow(IntPtr h);
[DllImport("user32")]internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
[DllImport("user32")]internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);
[DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int len);
[DllImport("kernel32")]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
[DllImport("kernel32",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,uint flags,StringBuilder s,ref int n);
[DllImport("kernel32")]static extern bool CloseHandle(IntPtr h);
internal delegate bool EnumProc(IntPtr h,IntPtr param);
[DllImport("user32")]internal static extern bool EnumWindows(EnumProc fn,IntPtr data);
static IntPtr cacheH;static uint cachePid;static bool match;static long cacheMs;static readonly Stopwatch sw=Stopwatch.StartNew();
internal static bool PathOK(string path,bool permitCompany){if(String.IsNullOrEmpty(path))return false;string n=Path.GetFileName(path);if(!n.Equals("ChatGPT.exe",StringComparison.OrdinalIgnoreCase)&&!n.Equals("Codex.exe",StringComparison.OrdinalIgnoreCase))return false;string p=path.Replace('/','\\').ToLowerInvariant();if((p.IndexOf(@":\program files\windowsapps\openai.codex_")==1||p.IndexOf(@":\program files\windowsapps\openai.chatgpt_")==1)&&p.Contains(@"__2p2nqsd0c76g0\app\")&&!p.Contains(@"\resources\"))return true;if(!permitCompany)return false;try{string company=FileVersionInfo.GetVersionInfo(path).CompanyName??"";return company.StartsWith("OpenAI",StringComparison.OrdinalIgnoreCase)&&!p.EndsWith(@"\resources\codex.exe")&&!p.Contains(@"\codex\bin\");}catch{return false;}}
static bool Identity(IntPtr h,uint pid){long ms=sw.ElapsedMilliseconds;if(h==cacheH&&pid==cachePid&&ms-cacheMs<3000)return match;cacheH=h;cachePid=pid;cacheMs=ms;match=false;
var name=new StringBuilder(160);GetClassName(h,name,name.Capacity);var cls=name.ToString();if(!(cls.StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)||cls.Contains("WinUI")||cls.Contains("WINDOWS_UI")||cls.Contains("ApplicationFrame")||cls.StartsWith("HwndWrapper",StringComparison.Ordinal)))return false;
var ph=OpenProcess(0x1000,false,pid);if(ph==IntPtr.Zero)return false;try{int n=1024;var path=new StringBuilder(n);if(QueryFullProcessImageName(ph,0,path,ref n))match=PathOK(path.ToString(),true);}finally{CloseHandle(ph);}return match;}
internal static Target Read(IntPtr h){if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||GetAncestor(h,2)!=h||GetWindow(h,4)!=IntPtr.Zero)return null;int cloaked=0;try{if(Cloak(h,14,out cloaked,4)==0&&cloaked!=0)return null;}catch(DllNotFoundException){}uint pid;GetWindowThreadProcessId(h,out pid);if(!Identity(h,pid))return null;RECT r;if(!GetWindowRect(h,out r))return null;try{RECT x;if(Frame(h,9,out x,16)==0&&x.r>x.l&&x.b>x.t)r=x;}catch(DllNotFoundException){}var m=new MONITOR{cb=Marshal.SizeOf(typeof(MONITOR))};if(!GetMonitorInfo(MonitorFromWindow(h,2),ref m))return null;int dpi=96;try{uint d=GetDpiForWindow(h);if(d>0)dpi=(int)d;}catch(EntryPointNotFoundException){}if(r.r-r.l<200||r.b-r.t<120)return null;return new Target{H=h,Pid=pid,Bounds=r.Rect,Work=m.work.Rect,Dpi=dpi,Zoom=IsZoomed(h)};}
internal static bool Below(IntPtr chip,IntPtr host){int n=0;for(IntPtr h=GetWindow(chip,3);h!=IntPtr.Zero&&n++<128;h=GetWindow(h,3)){if(h==host)return true;}return false;} internal static int VisibleHostCount(){int count=0;EnumWindows((h,p)=>{if(Read(h)!=null)count++;return true;},IntPtr.Zero);return count;}
}
}

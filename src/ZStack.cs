using System;using System.Drawing;using System.Runtime.InteropServices;
namespace Meter{internal static class ZStack{
const int NOACT=0x10,NOOWNER=0x200,NOSIZE=1,NOMOVE=2,NOZ=4;internal static readonly IntPtr Top=IntPtr.Zero,TopMost=new IntPtr(-1),Ordinary=new IntPtr(-2);[StructLayout(LayoutKind.Sequential)]struct R{public int l,t,r,b;}
[DllImport("user32",EntryPoint="GetWindowLongW")]static extern int Style(IntPtr h,int index);
[DllImport("user32")]internal static extern IntPtr GetWindow(IntPtr h,int cmd);
[DllImport("user32")]static extern bool IsIconic(IntPtr h);
[DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32")]static extern bool GetWindowRect(IntPtr h,out R r);
[DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")]static extern int Cloak(IntPtr h,int attr,out int v,int size);
[DllImport("user32",EntryPoint="SetWindowLongPtrW",SetLastError=true)]static extern IntPtr Own64(IntPtr hwnd,int i,IntPtr owner);[DllImport("user32",EntryPoint="SetWindowLongW",SetLastError=true)]static extern int Own32(IntPtr hwnd,int i,int owner);internal static bool BindChip(IntPtr chip,IntPtr host){if(GetWindow(chip,4)!=host){if(IntPtr.Size==8)Own64(chip,-8,host);else Own32(chip,-8,host.ToInt32());}return GetWindow(chip,4)==host;}public static bool InTopBand(IntPtr h){return (Style(h,-20)&8)!=0;}
internal static bool NeedsRaise(IntPtr chip,IntPtr host,Rectangle r){bool top=InTopBand(host);if(InTopBand(chip)!=top)return true; // Foreground was checked by caller. Never elevate past a topmost window for an ordinary host.
IntPtr prev=chip;for(int i=0;i<512;i++){IntPtr h=GetWindow(prev,3);if(h==IntPtr.Zero||h==prev)break;prev=h;if(h==host)return true;if(!top&&InTopBand(h))break;if(!IsWindowVisible(h)||IsIconic(h)||GetWindow(h,4)!=IntPtr.Zero)continue;R b;if(!GetWindowRect(h,out b)||b.r<=r.Left||b.l>=r.Right||b.b<=r.Top||b.t>=r.Bottom)continue;int v=0;try{if(Cloak(h,14,out v,4)==0&&v!=0)continue;}catch(DllNotFoundException){}return true;}return false;}
public static bool Place(IntPtr h,IntPtr host,Rectangle r,bool move,bool raise){bool ht=InTopBand(host),ct=InTopBand(h);IntPtr after=ht?TopMost:ct?Ordinary:Top;int flags=NOACT|NOOWNER|(move?0:NOSIZE|NOMOVE)|(!raise&&ht==ct?NOZ:0);bool ok=Native.SetWindowPos(h,after,r.X,r.Y,r.Width,r.Height,flags);if(ok&&raise&&!ht&&NeedsRaise(h,host,r)){BindChip(h,IntPtr.Zero);bool up=Native.SetWindowPos(h,TopMost,0,0,0,0,NOACT|NOOWNER|NOSIZE|NOMOVE);bool back=Native.SetWindowPos(h,Ordinary,0,0,0,0,NOACT|NOOWNER|NOSIZE|NOMOVE);ok=up&&back&&!InTopBand(h);}return ok;}
static bool StillBelow(IntPtr chip,IntPtr host){for(int i=0;i<512;i++){chip=GetWindow(chip,3);if(chip==host)return true;if(chip==IntPtr.Zero)break;}return false;}public static void ReleaseBand(IntPtr h){if(InTopBand(h))Native.SetWindowPos(h,Ordinary,0,0,0,0,NOACT|NOOWNER|NOSIZE|NOMOVE);}
}
internal sealed class FrontSignal:IDisposable{private delegate void Notify(IntPtr hook,uint ev,IntPtr hwnd,int obj,int child,uint thread,uint time);
[DllImport("user32")]static extern IntPtr SetWinEventHook(uint a,uint b,IntPtr mod,Notify cb,uint p,uint t,uint flags);[DllImport("user32")]static extern bool UnhookWinEvent(IntPtr h);IntPtr token;Notify callback;bool closed;
public FrontSignal(Action wake){callback=(hook,ev,window,obj,child,thread,time)=>{if(!closed)try{wake();}catch(ObjectDisposedException){}catch(InvalidOperationException){}};token=SetWinEventHook(3,3,IntPtr.Zero,callback,0,0,0);}public void Dispose(){closed=true;if(token!=IntPtr.Zero){UnhookWinEvent(token);token=IntPtr.Zero;}GC.KeepAlive(callback);}
}}
using System;using System.Diagnostics;using System.Drawing;using System.Drawing.Drawing2D;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace Meter{
internal struct MascotPose{public float X,Y,Eye,Tilt,Hop;public static MascotPose Still{get{return new MascotPose{Eye=1};}}public void Draw(Graphics g,RectangleF r){BrandArt.DrawPose(g,r,X,Y,Eye,Tilt,Hop);}}
internal static class MascotMotion{
const int period=9000;static readonly int[] edges={1050,1430,3200,4260,6170,6550,6750,7070};static float Pulse(int t,int start,int span){if(t<=start||t>=start+span)return 0;double s=Math.Sin(Math.PI*(t-start)/span);return(float)(s*s);}
internal static MascotPose Frame(long ms,float gx,float gy){int t=(int)(ms%period);float blink=Math.Max(Pulse(t,1050,380),Math.Max(Pulse(t,6170,380),Pulse(t,6750,320)));float spring=Pulse(t,3200,1060);return new MascotPose{X=gx*5.1f,Y=gy*3.6f,Eye=1-.86f*blink,Tilt=-6.5f*spring,Hop=3.8f*spring};}
internal static int Wait(long ms){int t=(int)(ms%period);for(int i=0;i<edges.Length;i+=2){if(t<edges[i])return Math.Max(64,edges[i]-t);if(t<edges[i+1])return 64;}return period-t+edges[0];}
}
internal partial class Chip{
[DllImport("user32",SetLastError=true)]static extern bool SystemParametersInfo(int action,int p,out int value,int flags);
internal Func<bool> motionAllowed=()=>{int v;return SystemParametersInfo(0x1042,0,out v,0)&&v!=0;};
Timer animation;readonly Stopwatch age=new Stopwatch();float aimX,aimY,wantX,wantY;bool playing;internal int MascotPartialPaints;internal MascotPose face=MascotPose.Still;internal bool MotionRunning{get{return animation.Enabled;}}
void InitMascot(){animation=new Timer();animation.Tick+=(o,e)=>Advance();VisibleChanged+=(o,e)=>SyncMascot();MouseMove+=(o,e)=>{if(!playing)return;int w=Compact?CW:FW,h=Compact?CH:FH;float x=e.X*w/(float)Math.Max(1,ClientSize.Width)-22,y=e.Y*h/(float)Math.Max(1,ClientSize.Height)-18;double d=Math.Max(10,Math.Sqrt(x*x+y*y));Aim((float)(x/d),(float)(y/d));};MouseLeave+=(o,e)=>Aim(0,0);}
internal void Aim(float x,float y){if(!playing||Math.Abs(wantX-x)+Math.Abs(wantY-y)<.025)return;wantX=x;wantY=y;if(animation.Interval>64)animation.Interval=64;}
internal Rectangle MascotDirty{get{int w=Compact?CW:FW,h=Compact?CH:FH;float x=ClientSize.Width/(float)w,y=ClientSize.Height/(float)h;return Rectangle.FromLTRB((int)(9*x),(int)(5*y),(int)Math.Ceiling(35*x),(int)Math.Ceiling(31*y));}}
internal void SyncMascot(){if(animation==null||IsDisposed||Disposing)return;bool allowed=Visible&&Model!=null&&Model.B!=null&&Model.B.DockEnabled&&Model.B.AnimateMascot&&motionAllowed();if(playing==allowed)return;playing=allowed;animation.Stop();age.Reset();aimX=aimY=wantX=wantY=0;face=MascotPose.Still;if(allowed){age.Start();animation.Interval=MascotMotion.Wait(0);animation.Start();}if(Visible)Invalidate(MascotDirty);}
void Advance(){if(!playing||!Visible)return;long t=age.ElapsedMilliseconds;aimX+=(wantX-aimX)*.58f;aimY+=(wantY-aimY)*.58f;if(Math.Abs(wantX-aimX)<.025f)aimX=wantX;if(Math.Abs(wantY-aimY)<.025f)aimY=wantY;var f=MascotMotion.Frame(t,aimX,aimY);if(!f.Equals(face)){face=f;Invalidate(MascotDirty);}int next=aimX!=wantX||aimY!=wantY?64:MascotMotion.Wait(t);if(animation.Interval!=next)animation.Interval=next;}
void DrawMascot(Graphics g){face.Draw(g,new RectangleF(10,6,24,24));}
bool PaintJustMascot(PaintEventArgs e){var r=MascotDirty;if(!r.Contains(e.ClipRectangle)||r.Width<1||Model==null||Model.B==null)return false;MascotPartialPaints++;var g=e.Graphics;var state=g.Save();try{var p=Light?(Model.B.LightPalette??DockPalette.Light()):(Model.B.Palette??new DockPalette());using(var b=new SolidBrush(DockPalette.ColorOf(p.Get(0))))g.FillRectangle(b,r);g.PageUnit=GraphicsUnit.Pixel;g.ScaleTransform(ClientSize.Width/(float)(Compact?CW:FW),ClientSize.Height/(float)(Compact?CH:FH));DrawMascot(g);}finally{g.Restore(state);}return true;}}
}

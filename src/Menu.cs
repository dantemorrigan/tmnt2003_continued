using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
partial class Launcher {
 [DllImport("kernel32.dll")]static extern bool ReadProcessMemory(IntPtr process,IntPtr address,out int value,IntPtr count,out IntPtr done);
 [DllImport("user32.dll")]static extern bool GetCursorPos(out PointXY p);
 // Only sample gameplay mode and pause indicators in the matching local build launched by us.
 int GameWord(int address){
  int word;IntPtr done;
  if(!supported||child==null||address<65536)return 0;
  return ReadProcessMemory(child.Handle,new IntPtr(address),out word,new IntPtr(4),out done)?word:0;
 }
 bool menu=true;
 bool nativeEscape;
 static bool Battle(int phase,int flags){
  return (phase==0x411c48||phase==0x4114fa||phase==0x411468||phase==0x4114ab)&&(flags&0x60)==0;
 }
 static bool PassEscape(int phase,int flags){
  // The story controller polls DIK_ESCAPE directly. The pause dialog also accepts cancel.
  return Battle(phase,flags)||phase==0x41181d||(flags&0x20)!=0;
 }
 int forcedMode;
 long nextState;
 Window pointer;
 IntPtr pointerHandle;
 int px,py;
 bool toggleHeld;
 void ChangeMode(bool next){
  if(next!=menu){FlushClicks(true);Release(true);menu=next;Log(menu?"Input: menu":"Input: combat");}
 }
 void UpdateMode(long now){
  if(now>=nextState){
   nextState=now+95;
   int state=GameWord(0x60a438),task=GameWord(0x60eaec)!=0?GameWord(0x60eae8):0;
   int phase=GameWord(task+0x40),flags=GameWord(state+0x14);
   bool combat=Battle(phase,flags);
   // On unknown EXEs keep native Esc unless the player explicitly selected menu mode.
   nativeEscape=supported?PassEscape(phase,flags):forcedMode!=1;
   ChangeMode(forcedMode==0?!combat:forcedMode==1);
  }
  if(!menu||binds[7]==0||binds[11]==0){HidePointer();return;}
  PointXY pt;if(!GetCursorPos(out pt))return;
  var local=pt;var bounds=new int[4];
  if(!ScreenToClient(inputWindow,ref local)||!GetClientRect(inputWindow,bounds)||local.x<0||local.y<0||local.x>=bounds[2]||local.y>=bounds[3]){HidePointer();return;}
  if(pointer==null){
   var path=new System.Windows.Shapes.Path{Data=Geometry.Parse("M2,2 L4,23 L10,17 L15,27 L20,24 L14,15 L23,14 Z"),Fill=Color("BBFF56"),Stroke=Color("101B12"),StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round};
   pointer=new Window{Width=28,Height=30,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,Focusable=false,Topmost=true,IsHitTestVisible=false,ResizeMode=ResizeMode.NoResize,Content=path};
   pointerHandle=new WindowInteropHelper(pointer).EnsureHandle();
   SetWindowLong(pointerHandle,-20,GetWindowLong(pointerHandle,-20)|0x080000A0);
  }
  if(!pointer.IsVisible||px!=pt.x||py!=pt.y){
   px=pt.x;py=pt.y;
   SetWindowPos(pointerHandle,new IntPtr(-1),px-2,py-2,0,0,0x11);
   if(!pointer.IsVisible)pointer.Show();
  }
 }
 void HidePointer(){if(pointer!=null&&pointer.IsVisible)pointer.Hide();}
 void ResetMenu(){
  FlushClicks(true);
  if(pointer!=null){pointer.Close();pointer=null;}
  toggleHeld=escapeDown=escapeRouted=false;
  nativeEscape=true;menu=true;forcedMode=0;nextState=0;
 }
 // Wait for the game to update the highlighted item before sending Start.
 long pendingConfirm;
 [DllImport("user32.dll")]static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
 readonly long[] clickDeadline=new long[2];
 readonly bool[] pendingUp=new bool[2];
 void FinishClick(int index){
  if(!pendingUp[index])return;
  pendingUp[index]=false;
  mouse_event(index==0?4u:16u,0,0,0,new UIntPtr(0x544d4e54u));
 }
 void FlushClicks(bool all){
  if(all)pendingConfirm=0;
  if(pendingConfirm!=0&&clock.ElapsedMilliseconds>=pendingConfirm){
   pendingConfirm=0;if(menu&&Active())Press(9,false);
  }
  for(int i=0;i<2;i++){
   if(all||clock.ElapsedMilliseconds>=clickDeadline[i])FinishClick(i);
   if(all)clickDeadline[i]=0;
  }
 }
 bool MenuInput(int index,bool up,int delta){
  if(index==0){
   if(!up)pendingConfirm=clock.ElapsedMilliseconds+50;
   return true;
  }
  // The native right button still backs out of menus.
  if(index<2){
   if(!up){FinishClick(index);clickDeadline[index]=clock.ElapsedMilliseconds+45;return false;}
   if(clock.ElapsedMilliseconds<clickDeadline[index]){pendingUp[index]=true;return true;}
   return false;
  }
  if(!up){
   if(index==3||index==4){
    wheel+=delta;
    if(Math.Abs(wheel)<120)return true;
    wheel%=120;
   }
   Press(index+7,false);
  }
  return true;
 }
}

using System;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
partial class Launcher {
 const string InputPath="TMNTInput.ini";
 static string[] buttons { get { return T.Get("MouseButtons").Split('|'); } }
 static string[] actions { get { return T.Get("GameActions").Split('|'); } }
 const int VolumeKeys=12;
 static readonly int[] defaults={6,7,2,4,3,0,1,1,1,1,1,1,1};
 static readonly string[] inputNames={"Left","Right","Middle","WheelUp","WheelDown","X1","X2","Mouse","Escape","Konami","Continue","Cursor","VolumeKeys"};
 int[] binds,loaded;
 bool Dirty{get{return s.Dirty||!binds.SequenceEqual(loaded);}}
 void ReadInput(){
  binds=(int[])defaults.Clone();
  if(File.Exists(InputPath)){
   foreach(string line in File.ReadLines(InputPath)){
    int split=line.IndexOf('=');
    if(split<1)continue;
    string name=line.Substring(0,split).Trim();
    int i=Array.FindIndex(inputNames,key=>key.Equals(name,StringComparison.OrdinalIgnoreCase));
    int n;
    if(i>=0&&int.TryParse(line.Substring(split+1),out n)&&(i<7?n>=-1&&n<=7:n>=0&&n<=1))binds[i]=n;
   }
  }
  if(!supported)binds[10]=0;
  loaded=(int[])binds.Clone();
 }
 void SaveInput(){
  if(File.Exists(InputPath)&&binds.SequenceEqual(loaded))return;
  string tmp=InputPath+Guid.NewGuid()+".tmp";
  try{
   File.WriteAllLines(tmp,binds.Select((v,i)=>inputNames[i]+"="+v));
   if(File.Exists(InputPath))File.Replace(tmp,InputPath,null);else File.Move(tmp,InputPath);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 // DirectInput scan codes. Preserve the game's shared Esc and reserved slots 8 to 10.
 static readonly int[] keySlots={0,1,2,3,4,5,6,7,11,12,13,14,15};
 static readonly int[][] coop={
  // Dash, throw, special, cycle, shuriken, jump, light, heavy, start, up, right, down, left
  new[]{18,19,46,16,45,57,33,34,28,17,32,31,30},
  new[]{75,77,76,78,81,82,79,80,156,200,205,208,203}
 };
 static void ApplyCoop(Settings cfg){
  if(cfg.game==null)throw new InvalidDataException(T.Get("GameLayoutMissing"));
  for(int p=0;p<2;p++)for(int i=0;i<keySlots.Length;i++)
   cfg.Write(4+64*p+4*keySlots[i],coop[p][i]);
 }
 void CoopRow(){
  bool ready=Enumerable.Range(0,2).All(p=>keySlots.Select(k=>s.Read(4+64*p+4*k)).SequenceEqual(coop[p]));
  var preset=Btn(ready?T.Get("CoopReady"):T.Get("CoopAssign"),()=>{
   ApplyCoop(s);ShowPage();Changed();
  });
  preset.IsEnabled=!ready;
  Row(T.Get("CoopLayout"),preset);
 }
 void MousePage(){
  Choice(T.Get("MousePlayer"),binds[7].ToString(),T.Get("MousePlayerOptions"),v=>binds[7]=int.Parse(v));
  Choice(T.Get("MouseCursor"),binds[11].ToString(),T.Get("MouseCursorOptions"),v=>binds[11]=int.Parse(v));
  Note(T.Get("MouseMenuHelp"));
  if(s.game!=null)CoopRow();
  string list="-1="+T.Get("MouseUnbound")+"|"+string.Join("|",actions.Select((name,i)=>i+"="+name+(s.game==null?"":"   ·   "+KeyName(s.Read(4+4*i)))));
  var labels=buttons;
  for(int i=0;i<labels.Length;i++){
   int index=i;
   Choice(labels[i],binds[i].ToString(),list,v=>binds[index]=int.Parse(v));
  }
  Choice(T.Get("GameEscape"),binds[8].ToString(),T.Get("GameEscapeOptions"),v=>binds[8]=int.Parse(v));
  Choice(T.Get("SkipLogos"),binds[9].ToString(),T.Get("SkipLogoOptions"),v=>binds[9]=int.Parse(v));
  Note(T.Get(supported?"GameEscapeHelp":"GameEscapeFallback"));
  Row(T.Get("MouseSettings"),Btn(T.Get("MouseReset"),()=>{
   for(int i=0;i<binds.Length;i++)if(i!=10&&i!=VolumeKeys)binds[i]=defaults[i];
   ShowPage();Changed();
  }));
 }
 delegate IntPtr Callback(int n,IntPtr msg,IntPtr data);
 [DllImport("user32.dll")]static extern IntPtr SetWindowsHookEx(int kind,Callback proc,IntPtr module,uint thread);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr h,int n,IntPtr msg,IntPtr data);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr wParam,IntPtr lParam);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int vk);
 [StructLayout(LayoutKind.Sequential)]struct KeyStroke {
  public uint type;
  public KeyPayload key;
 }
 [StructLayout(LayoutKind.Sequential)]struct KeyPayload {
  public ushort vk,scan;
  public uint flags,time;
  public UIntPtr extra;
  public uint padding1,padding2;
 }
 [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,ref KeyStroke stroke,int size);
 [DllImport("user32.dll")]static extern uint MapVirtualKey(uint code,uint type);
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32.dll")]static extern uint GetPixel(IntPtr dc,int x,int y);
 [DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr h,ref PointXY pt);
 [StructLayout(LayoutKind.Sequential)]struct PointXY {public int x,y;}
 Callback keyboard,mouse;
 IntPtr kh,mh,inputWindow;
 DispatcherTimer inputTimer;
 int[] scans=new int[14];
 bool[] held=new bool[14];
 long[] until=new long[14];
 HashSet<int> pressed=new HashSet<int>();
 Stopwatch clock;
 bool escapeDown,escapeRouted;
 Action captureProgress {get;set;}
 bool captureHeld;
 int wheel;
 long nextLogo;
 bool Active(){return inputWindow!=IntPtr.Zero&&GetForegroundWindow()==inputWindow&&!IsIconic(inputWindow);}
 void Stroke(int scan,bool down){
  uint vk=MapVirtualKey((uint)(scan<128?scan:0xe000|(scan&127)),3);
  var stroke=new KeyStroke{type=1,key=new KeyPayload{vk=(ushort)vk,scan=(ushort)(scan&127),flags=8u|(scan>127?1u:0u)|(down?0u:2u)}};
  if(SendInput(1,ref stroke,Marshal.SizeOf(typeof(KeyStroke)))==0)Log("Input error "+Marshal.GetLastWin32Error());
 }
 void Press(int i,bool hold){
  int scan=scans[i];if(scan==0||!Active())return;
  held[i]=hold;until[i]=clock.ElapsedMilliseconds+(i>=7?100:48);
  if(pressed.Add(scan))Stroke(scan,true);
 }
 void Release(bool all){
  if(all){Array.Clear(held,0,held.Length);Array.Clear(until,0,until.Length);wheel=0;}
  if(pressed.Count==0)return;
  long now=clock.ElapsedMilliseconds;
  foreach(int scan in pressed.ToArray()){
   bool keep=false;
   for(int i=0;i<scans.Length;i++)if(scans[i]==scan&&(held[i]||until[i]>now))keep=true;
   if(!keep||all){Stroke(scan,false);pressed.Remove(scan);}
  }
 }
 IntPtr launcherWindow;
 readonly bool[] volumeHeld=new bool[3];
 bool RouteVolume(int index,bool up){
  // Let Windows process the keyboard command through the launcher's normal window procedure.
  const uint WM_APPCOMMAND=0x319;
  const int APPCOMMAND_VOLUME_MUTE=8;
  if(up){
   bool routed=volumeHeld[index];
   volumeHeld[index]=false;
   return routed;
  }
  if(index==0&&volumeHeld[index])return true;
  var command=new IntPtr((APPCOMMAND_VOLUME_MUTE+index)<<16);
  volumeHeld[index]=launcherWindow!=IntPtr.Zero&&PostMessage(launcherWindow,WM_APPCOMMAND,launcherWindow,command);
  return volumeHeld[index];
 }
 IntPtr OnKey(int n,IntPtr msg,IntPtr data){
  if(n!=0||!Active())return CallNextHookEx(IntPtr.Zero,n,msg,data);
  int key=Marshal.ReadInt32(data);
  bool up=(msg.ToInt32()&1)!=0;
  if(key==0x74&&captureProgress!=null){
   // Queue one capture per press. File I/O must stay outside the keyboard hook.
   if(!up&&!captureHeld)w.Dispatcher.BeginInvoke(captureProgress);
   captureHeld=!up;
   return new IntPtr(1);
  }
  const int VK_VOLUME_MUTE=0xad,VK_VOLUME_UP=0xaf,LLKHF_INJECTED=0x10;
  if(key>=VK_VOLUME_MUTE&&key<=VK_VOLUME_UP&&binds[VolumeKeys]==1&&
     (Marshal.ReadInt32(data,8)&LLKHF_INJECTED)==0&&RouteVolume(key-VK_VOLUME_MUTE,up))return new IntPtr(1);
  if(key==122&&binds[7]==1){
   bool down=!up;
   if(down&&!toggleHeld){forcedMode=(forcedMode+1)%3;nextState=0;Log("Mouse mode "+forcedMode);}
   toggleHeld=down;return new IntPtr(1);
  }
  if(key==27&&binds[8]==1){
   // Keep the route chosen on key-down through autorepeat and scene changes.
   if(!up&&!escapeDown){
    escapeRouted=!nativeEscape&&GetAsyncKeyState(16)>=0&&GetAsyncKeyState(17)>=0&&GetAsyncKeyState(18)>=0;
    if(escapeRouted)Press(7,false);
   }
   escapeDown=!up;
   bool consume=escapeRouted;
   if(up)escapeRouted=false;
   if(consume)return new IntPtr(1);
  }
  return CallNextHookEx(IntPtr.Zero,n,msg,data);
 }
 IntPtr OnMouse(int n,IntPtr msg,IntPtr data){
  int m=msg.ToInt32();
  if(n==0&&m>=0x201&&m<=0x20c&&m!=0x203&&m!=0x206&&m!=0x209&&Active()){
   if((Marshal.ReadInt32(data,12)&1)!=0&&Marshal.ReadIntPtr(data,IntPtr.Size==8?24:20)==new IntPtr(0x544d4e54))return CallNextHookEx(IntPtr.Zero,n,msg,data);
   int delta=Marshal.ReadInt16(data,10);
   int index=m==0x20a?(delta>0?3:4):m>=0x20b?(delta==1?5:6):(m-0x201)/3;
   if(menu||scans[index]!=0){
    bool up=m==0x202||m==0x205||m==0x208||m==0x20c;
    var pt=new PointXY{x=Marshal.ReadInt32(data),y=Marshal.ReadInt32(data,4)};
    var area=new int[4];GetClientRect(inputWindow,area);ScreenToClient(inputWindow,ref pt);
    if(menu&&pt.x>=0&&pt.y>=0&&pt.x<area[2]&&pt.y<area[3])return MenuInput(index,up,delta)?new IntPtr(1):CallNextHookEx(IntPtr.Zero,n,msg,data);
    if(up&&held[index])held[index]=false;
    else if(up||pt.x<0||pt.y<0||pt.x>=area[2]||pt.y>=area[3])return CallNextHookEx(IntPtr.Zero,n,msg,data);
    else if(m==0x20a){
     wheel+=delta;
     if(Math.Abs(wheel)>=120){Press(index,false);wheel%=120;}
    }else Press(index,true);
    return new IntPtr(1);
   }
  }
  return CallNextHookEx(IntPtr.Zero,n,msg,data);
 }
 // Both company cards have a red wordmark on a white field. Never advance on a timer alone.
 bool Logo(){
  int[] r=new int[4];GetClientRect(inputWindow,r);
  if(r[2]<320||r[3]<200)return false;
  var dc=GetDC(inputWindow);if(dc==IntPtr.Zero)return false;
  try{return IsLogo((x,y)=>GetPixel(dc,r[2]*x/100,r[3]*y/100));}
  finally{ReleaseDC(inputWindow,dc);}
 }
 static bool IsLogo(Func<int,int,uint> pixel){
   foreach(int x in new[]{25,75})foreach(int y in new[]{23,78}){
    uint c=pixel(x,y);
    if(c==uint.MaxValue||(c&255)<195||((c>>8)&255)<195||((c>>16)&255)<195)return false;
   }
   int red=0;
   foreach(int y in new[]{39,42,45,50})for(int x=30;x<=70;x+=4){
    uint c=pixel(x,y);
    if((c&255)>95&&((c>>8)&255)<80&&((c>>16)&255)<90)red++;
   }
   return red>=4;

 }
 int MenuScan(int offset,int fallback){
  if(s.game==null)return fallback;
  int code=s.Read(offset);
  return keys.ContainsKey(code)?code:fallback;
 }
 void AssignScans(){
  for(int i=0;i<7;i++){
   int k=binds[i]<0||s.game==null?0:s.Read(4+4*binds[i]);
   scans[i]=keys.ContainsKey(k)?k:0;
  }
  scans[7]=scans[9]=MenuScan(48,28);
  scans[8]=28;
  scans[10]=MenuScan(52,17);scans[11]=MenuScan(60,31);
  scans[12]=MenuScan(64,30);scans[13]=MenuScan(56,32);
 }
 void BeginInput(IntPtr h,bool border){
  EndInput();inputWindow=h;clock=Stopwatch.StartNew();nextLogo=100;
  launcherWindow=new System.Windows.Interop.WindowInteropHelper(w).Handle;
  AssignScans();
  keyboard=OnKey;mouse=OnMouse;
  if(binds[7]==1)mh=SetWindowsHookEx(14,mouse,GetModuleHandle(null),0);
  if(binds[8]==1||binds[7]==1||binds[VolumeKeys]==1||captureProgress!=null)kh=SetWindowsHookEx(13,keyboard,GetModuleHandle(null),0);
  Log("Mouse="+(mh!=IntPtr.Zero)+" Esc="+(kh!=IntPtr.Zero&&binds[8]==1)+" Konami="+binds[9]+" VolumeKeys="+(kh!=IntPtr.Zero&&binds[VolumeKeys]==1));
  bool focused=Active();
  int gameId=child.Id;
  if(!focused&&border)DropTopmost(h,gameId);
  inputTimer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(10)};
  inputTimer.Tick+=(o,e)=>{
   if(!Active()){
    if(focused){
     focused=false;
     if(border)DropTopmost(h,gameId);
     Log("Game focus lost");
    }
    FlushClicks(true);HidePointer();
    Array.Clear(volumeHeld,0,volumeHeld.Length);
    toggleHeld=escapeDown=escapeRouted=captureHeld=false;
    nextState=0;
    if(pressed.Count>0||wheel!=0)Release(true);
    return;
   }
   if(!focused){
    focused=true;
    ResetStats();
    if(border)CheckWindow(h,gameId,true);
    Log("Game focus restored");
   }
   FlushClicks(false);Release(false);
   long now=clock.ElapsedMilliseconds;
   UpdateMode(now);
   if(binds[9]==1&&now<22000&&now>=nextLogo){
    nextLogo=now+150;
    if(Logo()&&Active()){Press(8,false);nextLogo=now+580;Log("Konami logo detected, skip requested");}
   }
  };
  inputTimer.Start();
 }
 void TestInput(){
  if(!PassEscape(0x411c48,8)||!PassEscape(0x41181d,8)||PassEscape(0,0)||PassEscape(0x411936,8)||Battle(0x41181d,8)||Battle(0x411c48,0x28))throw new Exception("pause routing");
  if(Marshal.SizeOf(typeof(KeyStroke))!=(IntPtr.Size==8?40:28))throw new Exception("input layout");
  if(IsLogo((x,y)=>0xffffffu)||IsLogo((x,y)=>0u)||!IsLogo((x,y)=>y==42?0x000098u:0xffffffu))throw new Exception("logo");
  var before=(byte[])s.game.Clone();
  ApplyCoop(s);page=5;ShowPage();AssignScans();
  clock=Stopwatch.StartNew();
  if(!MenuInput(0,false,0)||!MenuInput(0,true,0)||pendingConfirm<=0)throw new Exception("short click");
  FlushClicks(true);
  if(pendingConfirm!=0)throw new Exception("pending confirmation");
  if(MenuInput(1,true,0))throw new Exception("normal release");
  if(!scans.Take(9).SequenceEqual(new[]{33,34,46,45,16,18,19,28,28}))throw new Exception("mouse");
  var assigned=new HashSet<int>();
  for(int p=0;p<2;p++)foreach(int slot in keySlots){
   int scan=s.Read(4+64*p+4*slot);
   if(!keys.ContainsKey(scan)||!assigned.Add(scan))throw new Exception("key collision");
  }
  var once=(byte[])s.game.Clone();ApplyCoop(s);
  if(!once.SequenceEqual(s.game)||!Settings.Valid(s.game))throw new Exception("preset");
  binds[0]=7;binds[1]=-1;SaveInput();ReadInput();AssignScans();
  if(scans[0]!=34||scans[1]!=0)throw new Exception("custom mouse");
  s.game=before;  binds=(int[])defaults.Clone();SaveInput();ReadInput();
  page=0;ShowPage();
 }
 void EndInput(){
  if(inputTimer!=null)inputTimer.Stop();ResetMenu();
  if(mh!=IntPtr.Zero)UnhookWindowsHookEx(mh);
  if(kh!=IntPtr.Zero)UnhookWindowsHookEx(kh);
  kh=mh=inputWindow=launcherWindow=IntPtr.Zero;
  captureHeld=false;
  Array.Clear(volumeHeld,0,volumeHeld.Length);
  if(clock!=null)Release(true);
 }
}

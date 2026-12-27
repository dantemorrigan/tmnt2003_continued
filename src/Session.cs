using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Reflection;

partial class Launcher {
 const string LogFile="TMNTLauncher.log";
 static void Log(string line){
  try{
   if(File.Exists(LogFile)&&new FileInfo(LogFile).Length>2000000){File.Copy(LogFile,LogFile+".previous",true);File.WriteAllText(LogFile,"");}
   File.AppendAllText(LogFile,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+"  "+line+Environment.NewLine);
  }catch{try{File.AppendAllText(Path.Combine(Path.GetTempPath(),LogFile),line+Environment.NewLine);}catch{}}
 }
 void Animate(){
  if(!w.IsVisible||!SystemParameters.ClientAreaAnimation)return;
  var slide=new TranslateTransform();rows.RenderTransform=slide;
  slide.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(10,0,TimeSpan.FromMilliseconds(215)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
  rows.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.3,1,TimeSpan.FromMilliseconds(175)));
 }
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int v);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,[Out]int[] r);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,[Out]int[] r);
 [DllImport("user32.dll")]static extern int GetSystemMetrics(int n);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpi);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static void CheckWindow(IntPtr h,int id,bool adjust){
  int owner;GetWindowThreadProcessId(h,out owner);if(owner!=id)return;
  var prev=SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   int width=GetSystemMetrics(0),height=GetSystemMetrics(1);
   if(adjust){
    SetWindowLong(h,-20,GetWindowLong(h,-20)&~0x20301);
    SetWindowLong(h,-16,(GetWindowLong(h,-16)&~0xcf0000)|int.MinValue);
    SetWindowPos(h,IntPtr.Zero,0,0,width,height,0x64);
   }
   var r=new int[4];var c=new int[4];GetWindowRect(h,r);GetClientRect(h,c);
   Log("desktop="+width+"x"+height+" fit="+adjust+" window="+string.Join(",",r)+" client="+c[2]+"x"+c[3]);
  }finally{SetThreadDpiAwarenessContext(prev);}
 }
 // Optional read-only statistics from the locally installed RTSS SDK v2.
 static string Fps(int id){
  try{
   using(var m=MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2",MemoryMappedFileRights.Read))
   using(var a=m.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){
    if(a.ReadInt32(4)>>16!=2)return "n/a";
    for(int n=0;n<Math.Min(1024,a.ReadInt32(16));n++){
     long o=a.ReadInt32(12)+(long)n*a.ReadInt32(8);
     if(a.ReadInt32(o)!=id)continue;
     int dt=a.ReadInt32(o+272)-a.ReadInt32(o+268);
     if(dt>0)return (1000.0*a.ReadInt32(o+276)/dt).ToString("F1");
    }
   }
  }catch{}return "n/a";
 }
 Process child;
 void StartGame(){
  bool border=Mode()=="border";
  var start=new ProcessStartInfo(Path.GetFullPath(GameFile())){WorkingDirectory=Environment.CurrentDirectory,UseShellExecute=false};
  start.EnvironmentVariables["__COMPAT_LAYER"]=((start.EnvironmentVariables["__COMPAT_LAYER"]??"")+" HIGHDPIAWARE").Trim();
  Log("launch "+start.FileName+" mode="+Mode()+" resolution="+s.values[DX+"Resolution"]+" api="+s.values[G+"OutputAPI"]+" msaa="+s.values[DX+"Antialiasing"]+" limit="+s.values[X+"FPSLimit"]+" vsync="+s.values[DX+"ForceVerticalSync"]);
  child=Process.Start(start);
  if(child==null)throw new Exception("Не удалось запустить игру.");
  Log("PID="+child.Id);
  var watch=Stopwatch.StartNew();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
  IntPtr handle=IntPtr.Zero;int ticks=0;
  Find<Button>("Play").IsEnabled=Find<Button>("Save").IsEnabled=false;
  Status("Запускаем игру…");
  timer.Tick+=(o,e)=>{
   try{
    child.Refresh();AutoStory();
    if(child.HasExited){
     timer.Stop();EndInput();int code=child.ExitCode;child.Dispose();child=null;
     bool early=handle==IntPtr.Zero||watch.Elapsed.TotalSeconds<4;
     string msg=early?"Игра закрылась при запуске":code==0?"Игра закрыта":"Игра завершилась с ошибкой";
     msg+="  ·  0x"+code.ToString("X8");
     Log(msg+" duration="+watch.Elapsed);
     Find<Button>("Play").IsEnabled=Find<Button>("Save").IsEnabled=true;
     w.WindowState=WindowState.Normal;
     if(!Dirty)Reload();
     Status(msg+(early||code!=0?"  ·  Сервис → Журнал":""));return;
    }
    var h=child.MainWindowHandle;
    if(h==IntPtr.Zero){if(watch.Elapsed.TotalSeconds>12)Status("Ожидание окна игры…");return;}
    if(h!=handle){handle=h;ticks=0;BeginInput(h);Log("HWND="+h+" title="+child.MainWindowTitle);}
    ticks++;
    if(ticks==1||ticks==5||ticks==10)CheckWindow(h,child.Id,border&&ticks!=10);
    if(ticks==6){Status("Игра запущена.");w.WindowState=WindowState.Minimized;}
    if(ticks%10==0){Log("RTSS FPS="+Fps(child.Id));timer.Interval=TimeSpan.FromSeconds(1);}
   }catch(Exception err){Log(err.ToString());timer.Stop();EndInput();if(child!=null)child.Dispose();child=null;w.WindowState=WindowState.Normal;Status("Ошибка наблюдения. Откройте журнал в разделе «Сервис».");}
  };
  timer.Start();
 }
}

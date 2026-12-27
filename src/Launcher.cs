using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Markup;
using System.Reflection;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

class Settings {
 public const string Conf="dgVoodoo.conf", Dat="savesetting.dat", Copies="LauncherBackups";
 public byte[] original, game, raw;
 public Dictionary<string,string> values=new Dictionary<string,string>();
 Dictionary<string,string> initial;
 Dictionary<string,int> lines=new Dictionary<string,int>();
 string[] parts;
 static Encoding enc=Encoding.GetEncoding(28591);
 public static int Sum(byte[] data){return data.Take(928).Sum(b=>(int)b)&255;}
 public static bool Valid(byte[] data){return data!=null && data.Length==932 && BitConverter.ToInt32(data,0)==2 && data[928]==Sum(data);}
 public Settings():this(File.ReadAllBytes(Conf)){}
 public Settings(byte[] config){
  raw=config;
  parts=Regex.Split(enc.GetString(raw),"(\r\n|\n)");
  string section="";
  for(int i=0;i<parts.Length;i++){
   string line=parts[i].Trim();
   if(line.StartsWith("[")) section=line.Trim('[',']');
   var m=Regex.Match(line,@"^(\w+)\s*=\s*([^;]*)");
   if(!m.Success)continue;
   string key=section+"."+m.Groups[1].Value;
   lines[key]=i; values[key]=m.Groups[2].Value.Trim();
  }
  ValidateConfig(values);
  initial=new Dictionary<string,string>(values);
  if(File.Exists(Dat)){ original=File.ReadAllBytes(Dat); if(Valid(original))game=(byte[])original.Clone(); }
 }
 static void ValidateConfig(Dictionary<string,string> config){
  string[] required={
   "General.OutputAPI","General.FullScreenMode","General.ScalingMode","General.CenterAppWindow",
   "General.CaptureMouse","General.DisableScreenSaver","General.Brightness","General.Color","General.Contrast",
   "GeneralExt.WindowedAttributes","GeneralExt.FullscreenAttributes","GeneralExt.FPSLimit","GeneralExt.Resampling",
   "DirectX.AppControlledScreenMode","DirectX.Resolution","DirectX.Antialiasing","DirectX.Filtering",
   "DirectX.Mipmapping","DirectX.KeepFilterIfPointSampled","DirectX.ForceVerticalSync",
   "DirectX.DisableAltEnterToToggleScreenMode","DirectXExt.RTTexturesForceScaleAndMSAA"
  };
  var missing=required.Where(key=>!config.ContainsKey(key)).ToArray();
  if(missing.Length!=0)throw new InvalidDataException(T.Format("UiInvalidConf",string.Join(", ",missing)));
 }
 public byte[] Config(){
  var copy=(string[])parts.Clone();
  foreach(var pair in values){
   if(initial[pair.Key]==pair.Value)continue;
   int n=lines[pair.Key];
   copy[n]=Regex.Replace(parts[n],@"^(.*?=\s*)[^;]*(.*)$",m=>m.Groups[1].Value+pair.Value+(m.Groups[2].Length>0?" ":"")+m.Groups[2].Value);
  }
  return enc.GetBytes(string.Concat(copy));
 }
 public int Read(int offset){return BitConverter.ToInt32(game,offset);}
 public void Write(int offset,int value){
  BitConverter.GetBytes(value).CopyTo(game,offset);
  game[928]=(byte)Sum(game);
 }
 public bool Dirty{get{return values.Any(p=>initial[p.Key]!=p.Value)||(game!=null&&!game.SequenceEqual(original));}}
 static void Replace(string file,byte[] data){
  string tmp=file+"."+Guid.NewGuid()+".tmp";
  try{ File.WriteAllBytes(tmp,data); File.Replace(tmp,file,null); }
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public void Commit(byte[] conf,byte[] dat){
  if(Launcher.Playing())throw new Exception(T.Get("UiExitGame"));
  if(!raw.SequenceEqual(File.ReadAllBytes(Conf)) || (original==null?File.Exists(Dat):!original.SequenceEqual(File.ReadAllBytes(Dat))))
   throw new Exception(T.Get("UiFilesChanged"));
  bool c=!raw.SequenceEqual(conf), d=dat!=null && (original==null||!original.SequenceEqual(dat));
  if(!c&&!d)return;
  if(d && (game==null||!Valid(dat)))throw new Exception(T.Get("UiUnknownSettings"));
  string folder=Path.Combine(Copies,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fffffff"));
  Directory.CreateDirectory(folder);
  File.WriteAllBytes(Path.Combine(folder,Conf),raw);
  if(game!=null)File.WriteAllBytes(Path.Combine(folder,Dat),original);
  if(c)Replace(Conf,conf);
  try{if(d)Replace(Dat,dat);}
  catch{if(c)Replace(Conf,raw);throw;}
 }
}

partial class Launcher {
 Window w;
 Settings s;
 StackPanel rows,nav;
 int page,player,device;
 string[] pages { get { return new[]{T.Get("UiDisplay"),T.Get("UiGraphics"),T.Get("UiControls"),T.Get("UiProfiles"),T.Get("UiTools"),T.Get("UiMouse"),T.Get("UiStory")}; } }
 const string DX="DirectX.", G="General.", X="GeneralExt.";
 static Brush Color(string hex){return (Brush)new BrushConverter().ConvertFromString("#"+hex);}
 T Find<T>(string id) where T:class{return w.FindName(id) as T;}
 void Status(string text){Find<TextBlock>("Status").Text=text;}
 void Changed(){Status(Dirty?T.Get("UiChanged"):T.Get("UiSynced"));}
 void Run(Action action){try{action();}catch(Exception e){Log(e.ToString());MessageBox.Show(w,e.Message,"TMNT",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 Button Btn(string title,Action action){
  var b=new Button{Content=title};
  b.Click+=(o,e)=>Run(action);return b;
 }
 void Row(string title,FrameworkElement control){
  var panel=new DockPanel();
  control.Width=267; control.Height=37;DockPanel.SetDock(control,Dock.Right);panel.Children.Add(control);
  panel.Children.Add(new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,9,0)});
  rows.Children.Add(new Border{Background=Color("1B2428"),CornerRadius=new CornerRadius(8),Padding=new Thickness(15,8,9,8),Margin=new Thickness(0,0,0,6),Child=panel});
 }
 void Note(string text){
  rows.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Color("B6C8CA"),FontSize=14,Margin=new Thickness(3,9,4,14)});
 }
 void Choice(string title,string current,string options,Action<string> set){
  var box=new ComboBox();
  var ids=new List<string>();
  foreach(string opt in options.Split('|')){
   var fields=opt.Split('=');
   ids.Add(fields[0]); box.Items.Add(fields.Last());
  }
  int idx=ids.IndexOf(current);
  if(idx<0){idx=ids.Count;ids.Add(current);box.Items.Add(current);}
  box.SelectedIndex=idx;
  box.SelectionChanged+=(o,e)=>{if(box.SelectedIndex>=0){set(ids[box.SelectedIndex]);Changed();}};
  Row(title,box);
 }
 void Opt(string title,string key,string options=null){
  Choice(title,s.values[key],options??T.Get("UiOffOn"),v=>s.values[key]=v);
 }
 string Mode(){
  if(s.values[DX+"AppControlledScreenMode"]=="true")return "game";
  if(s.values[G+"FullScreenMode"]=="true")return s.values[X+"FullscreenAttributes"].Contains("fake")?"fake":"full";
  return s.values[X+"WindowedAttributes"].Contains("fullscreensize")?"border":"window";
 }
 void SetMode(string mode){
  s.values[DX+"AppControlledScreenMode"]=mode=="game"?"true":"false";
  if(mode=="game")return;
  s.values[G+"FullScreenMode"]=mode=="full"||mode=="fake"?"true":"false";
  s.values[X+"WindowedAttributes"]=mode=="border"?"borderless, fullscreensize":"";
  s.values[X+"FullscreenAttributes"]=mode=="fake"?"fake":"";
 }
 void Screen(){
  if(!supported)Note(T.Get("UiUnknown"));
  Opt(T.Get("UiResolution"),DX+"Resolution",T.Get("UiResolutions"));
  Choice(T.Get("UiMode"),Mode(),T.Get("UiModes"),SetMode);
  Opt(T.Get("UiScaling"),G+"ScalingMode",T.Get("UiScaleModes"));
  Opt(T.Get("UiLimit"),X+"FPSLimit",T.Get("UiLimitModes"));
  Opt(T.Get("UiVSync"),DX+"ForceVerticalSync",T.Get("UiForce"));
  Opt(T.Get("UiApi"),G+"OutputAPI",T.Get("UiApiModes"));
  Opt(T.Get("UiCenter"),G+"CenterAppWindow");
  if(s.game!=null)Note(T.Get("UiBase")+" "+s.Read(792)+" × "+s.Read(796)+T.Get("UiScaleHelp"));
 }
 void Graphics(){
  Opt(T.Get("UiMsaa"),DX+"Antialiasing",T.Get("UiMsaaModes"));
  Opt(T.Get("UiFilter"),DX+"Filtering",T.Get("UiFilters"));
  Opt(T.Get("UiResampling"),X+"Resampling",T.Get("UiResamplers"));
  Opt(T.Get("UiMip"),DX+"Mipmapping",T.Get("UiMipModes"));
  Opt(T.Get("UiPoint"),DX+"KeepFilterIfPointSampled");
  Opt(T.Get("UiRt"), "DirectXExt.RTTexturesForceScaleAndMSAA");
  Note(T.Get("UiMsaaHelp"));
  foreach(string pair in new[]{T.Get("UiBrightness"),T.Get("UiContrast"),T.Get("UiColor")}){
   var a=pair.Split('=');
   Opt(a[1],G+a[0],string.Join("|",Enumerable.Range(10,21).Select(n=>n*5+"="+n*5+" %")));
  }
 }
 static readonly Dictionary<int,string> keys=new Dictionary<int,string>();
 static void Keys(int first,string names){foreach(string name in names.Split(' '))keys[first++]=name.Replace('_',' ');}
 static Launcher(){
  Keys(2,"1 2 3 4 5 6 7 8 9 0 - + Backspace Tab Q W E R T Y U I O P [ ] Enter Ctrl_L A S D F G H J K L ; ' ~ Shift_L \\ Z X C V B N M , . / Shift_R Num* Alt_L Space CapsLock F1 F2 F3 F4 F5 F6 F7 F8 F9 F10");
  Keys(71,"Num7 Num8 Num9 Num- Num4 Num5 Num6 Num+ Num1 Num2 Num3 Num0 Num.");
  Keys(156,"Num_Enter Ctrl_R");Keys(181,"Num/");Keys(184,"Alt_R");
  Keys(199,"Home ↑ PageUp");Keys(203,"←");Keys(205,"→");Keys(207,"End ↓ PageDown Insert Delete");
 }
 string KeyName(int code){return keys.ContainsKey(code)?keys[code]:T.Get("UiCode")+" "+code;}
 void Controls(){
  if(s.game==null){Note(T.Get("UiMissingSettings"));return;}
  Choice(T.Get("UiPlayer"),player.ToString(),T.Get("UiPlayers"),v=>{player=int.Parse(v);ShowPage();});
  Choice(T.Get("UiDevice"),device.ToString(),T.Get("UiDevices"),v=>{device=int.Parse(v);ShowPage();});
  if(device==0)CoopRow();
  Note(device==0?T.Get("UiKeyboardHelp"):T.Get("UiPadHelp"));
  int start=4+64*(player+device*2);
  int[] slots=device==0?new[]{12,15,14,13,5,6,7,4,0,2,1,3,11}:new[]{5,6,7,4,0,2,1,3};
  string[] labels={T.Get("UiUp"),T.Get("UiRight"),T.Get("UiDown"),T.Get("UiLeft")};

  var taken=new HashSet<int>(keySlots.Select(k=>s.Read(4+64*(1-player)+4*k)));
  string options=device==0?string.Join("|",keys.Where(k=>!taken.Contains(k.Key)).OrderBy(k=>k.Key).Select(k=>k.Key+"="+k.Value)):string.Join("|",Enumerable.Range(0,32).Select(n=>n+T.Get("UiButton")+" "+(n+1)));
  foreach(int slot in slots){
   int pos=start+4*slot,old=s.Read(pos);
   string title=slot>=12?labels[slot-12]:slot==11?T.Get("UiStart"):actions[slot];
   Choice(title,old.ToString(),options,v=>{
    int value=int.Parse(v);
    foreach(int other in slots)if(s.Read(start+4*other)==value)s.Write(start+4*other,old);
    s.Write(pos,value);ShowPage();
   });
  }
 }
 void Profile(string res,bool safe){
  SetMode("border");
  s.values[DX+"Resolution"]=res;
  s.values[DX+"Antialiasing"]=safe?"off":"4x";
  s.values[DX+"Filtering"]=safe?"appdriven":"16";
  s.values[G+"OutputAPI"]="d3d11_fl11_0";
  s.values[G+"ScalingMode"]="stretched_ar";
  s.values[X+"FPSLimit"]="60";
  s.values[DX+"ForceVerticalSync"]="true";
  s.values["DirectXExt.RTTexturesForceScaleAndMSAA"]=safe?"false":"true";
  page=0;ShowPage();Animate();Changed();
 }
 void Profiles(){
  Note(T.Get("UiProfileHelp"));
  Row(T.Get("UiDesktop"),Btn(T.Get("UiSafe"),()=>Profile("desktop",true)));
  Note(T.Get("UiSafeHelp"));
  Row("1920 × 1080",Btn("Full HD",()=>Profile("1920x1080",false)));
  Row("2560 × 1440",Btn("QHD",()=>Profile("2560x1440",false)));
  Row("3840 × 2160",Btn("4K UHD",()=>Profile("3840x2160",false)));
  Note(T.Get("UiFixedHelp"));
 }
 bool Confirm(string message){return MessageBox.Show(w,message,"TMNT",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 void Service(){
  Note(T.Get(supported?"UiKnown":"UiUnknown"));
  Row("TMNT Continued   /   "+BuildVersion,Btn(T.Get("UiDownload"),DownloadLauncher));
  Row(T.Get("UiDiagnostics"),Btn(T.Get("UiLog"),()=>Process.Start("notepad.exe",Path.GetFullPath(LogFile))));
  Row(T.Get("UiDiscard"),Btn(T.Get("UiReload"),()=>{if(!Dirty||Confirm(T.Get("UiDiscardConfirm")))Reload();}));
  Choice(T.Get("WindowsVolumeKeys"),binds[VolumeKeys].ToString(),T.Get("WindowsVolumeOptions"),v=>binds[VolumeKeys]=int.Parse(v));
  Opt(T.Get("UiCapture"),G+"CaptureMouse");
  Opt(T.Get("UiScreensaver"),G+"DisableScreenSaver");
  Opt(T.Get("UiToggle"),DX+"DisableAltEnterToToggleScreenMode",T.Get("UiToggleModes"));
  Note(T.Get("UiBackups"));
  if(!Directory.Exists(Settings.Copies))return;
  foreach(string folder in Directory.GetDirectories(Settings.Copies).OrderByDescending(x=>x)){
   string conf=Path.Combine(folder,Settings.Conf),dat=Path.Combine(folder,Settings.Dat);
   if(!File.Exists(conf))continue;
   Row(Directory.GetCreationTime(folder).ToString("dd.MM.yyyy    HH:mm:ss"),Btn(T.Get("UiRestore"),()=>{
    if(!Confirm(T.Get("UiRestoreConfirm")))return;
    byte[] bytes=File.ReadAllBytes(conf);
    new Settings(bytes); // Validate the backup before replacing a working config.
    s.Commit(bytes,File.Exists(dat)?File.ReadAllBytes(dat):null);Reload();Status(T.Get("UiRestored"));
   }));
  }
 }
 void ShowPage(){
  double offset=Find<ScrollViewer>("Scroll").VerticalOffset;
  rows.Children.Clear();
  for(int i=0;i<pages.Length;i++){
   Button b=(Button)nav.Children[i];
   b.Background=Color(page==i?"2D4034":"161E21");
   b.Foreground=Color(page==i?"B1F669":"C2CFD1");
  }
  Find<TextBlock>("TitleText").Text=pages[page];
  Find<TextBlock>("Hint").Text=new[]{T.Get("UiDisplayHint"),T.Get("UiGraphicsHint"),T.Get("UiControlsHint"),T.Get("UiProfileHint"),T.Get("UiToolsHint"),T.Get("UiMouseHint"),T.Get("UiStoryHint")}[page];
  new Action[]{Screen,Graphics,Controls,Profiles,Service,MousePage,StoryPage}[page]();
  Find<ScrollViewer>("Scroll").ScrollToVerticalOffset(page==2?offset:0);
 }
 void CheckBuild(){
  supported=!File.Exists("TMNT.exe")?File.Exists("isolated.test"):Hash(File.ReadAllBytes("TMNT.exe"))==GameHash;
 }
 void Reload(){
  s=new Settings();
  if(child==null)CheckBuild();
  ReadInput();ShowPage();Changed();
 }
 void TranslateWindow(){
  w.Title=T.Get("UiWindow");
  Find<Button>("Play").Content=T.Get("UiPlay");
  Find<Button>("Save").Content=T.Get("UiApply");
  Find<Button>("Language").Content=T.Russian?"English":"Русский";
  for(int i=0;i<nav.Children.Count;i++)((Button)nav.Children[i]).Content=pages[i];
 }
 bool autoPlayed;
 void Save(bool play){
  if(child!=null)return;
  Log(play?"Play clicked":"Apply clicked");
  if(play&&s.values[X+"FPSLimit"]!="60"&&!Confirm(T.Get("UiUnsafeRate")))return;
  if(play&&Mode()=="border"&&s.game!=null&&(s.Read(792)>1280||s.Read(796)>720)){
   Log("Base resolution "+s.Read(792)+"x"+s.Read(796)+" -> 1280x720, forced output through dgVoodoo");
   if(s.values[DX+"Resolution"]=="unforced")s.values[DX+"Resolution"]=s.Read(792)+"x"+s.Read(796);
   s.Write(792,1280);s.Write(796,720);
  }
  if(play && (!File.Exists("TMNT.exe")||!File.Exists("D3D9.dll")))throw new Exception(T.Get("UiMissingFiles"));
  s.Commit(s.Config(),s.game);SaveInput();
  Reload();Status(T.Get("UiSaved"));
  if(play){
   AutoStory();StartGame();
  }
 }
 void Init(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
  using(var icon=Assembly.GetExecutingAssembly().GetManifestResourceStream("Shell.ico"))
   w.Icon=new IconBitmapDecoder(icon,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames.Last();
  w.MaxHeight=SystemParameters.WorkArea.Height;w.MaxWidth=SystemParameters.WorkArea.Width;
  Log("Launcher "+BuildVersion+"  Windows build="+Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuild","?")+" directory="+Environment.CurrentDirectory);Find<Image>("Poster").Source=w.Icon;
  rows=Find<StackPanel>("Rows");nav=Find<StackPanel>("Nav");
  for(int i=0;i<pages.Length;i++){
   int index=i;
   var b=Btn(pages[i],()=>{page=index;Find<ScrollViewer>("Scroll").ScrollToTop();ShowPage();Animate();});
   b.HorizontalContentAlignment=HorizontalAlignment.Left;
   b.Margin=new Thickness(0,2,0,2);b.Padding=new Thickness(16,13,0,13);nav.Children.Add(b);
  }
  TranslateWindow();
  Find<Button>("Language").Click+=(o,e)=>Run(()=>{
   T.Switch();TranslateWindow();ShowPage();Changed();
  });
  Find<Button>("Save").Click+=(o,e)=>Run(()=>Save(false));
  Find<Button>("Play").Click+=(o,e)=>Run(()=>Save(true));
  Reload();
  w.Closed+=(o,e)=>EndInput();
  w.Closing+=(o,e)=>{
   if(child!=null&&!child.HasExited&&Confirm(T.Get("UiHide"))){
    e.Cancel=true;w.WindowState=WindowState.Minimized;return;
   }
   if(Dirty&&!Confirm(T.Get("UiCloseConfirm")))e.Cancel=true;
  };
  var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  bool running=false;
  Action poll=()=>{
   bool active=Playing();
   if(child!=null||active==running)return;
   running=active;
   Find<Button>("Save").IsEnabled=Find<Button>("Play").IsEnabled=!active;
   if(active)Status(T.Get("UiRunning"));
   else if(!Dirty)Run(Reload);else Changed();
  };
  timer.Tick+=(o,e)=>poll();poll();timer.Start();
 }
 void Test(){
  if(s.game==null||Dirty||!s.Config().SequenceEqual(s.raw))throw new Exception("read");
  TestInput();for(page=0;page<pages.Length;page++)ShowPage();
  device=1;player=1;page=2;ShowPage();
  Profile("3840x2160",false);
  var root=(FrameworkElement)w.Content; w.Content=null; root.Resources=w.Resources; root.SetValue(TextElement.ForegroundProperty,Brushes.White); root.SetValue(TextElement.FontSizeProperty,15.0); root.SetValue(TextElement.FontFamilyProperty,new FontFamily("Segoe UI")); root.Measure(new Size(1010,760));root.Arrange(new Rect(0,0,1010,760));root.UpdateLayout();
  var bmp=new RenderTargetBitmap(1010,760,96,96,PixelFormats.Pbgra32);
  bmp.Render(root);
  page=5;ShowPage();root.UpdateLayout();
  var mousePreview=new RenderTargetBitmap(1010,760,96,96,PixelFormats.Pbgra32);mousePreview.Render(root);
  var mousePng=new PngBitmapEncoder();mousePng.Frames.Add(BitmapFrame.Create(mousePreview));
  using(var stream=File.Create("mouse.png"))mousePng.Save(stream);
  T.Switch();TranslateWindow();ShowPage();root.UpdateLayout();
  var russian=new RenderTargetBitmap(1010,760,96,96,PixelFormats.Pbgra32);russian.Render(root);
  var ruPng=new PngBitmapEncoder();ruPng.Frames.Add(BitmapFrame.Create(russian));
  using(var stream=File.Create("mouse.ru.png"))ruPng.Save(stream);
  T.Switch();TranslateWindow();
  page=6;ShowPage();Status(T.Get("UiUnlimited"));root.UpdateLayout();
  var storyPreview=new RenderTargetBitmap(1010,760,96,96,PixelFormats.Pbgra32);storyPreview.Render(root);
  var storyPng=new PngBitmapEncoder();storyPng.Frames.Add(BitmapFrame.Create(storyPreview));
  using(var stream=File.Create("story.png"))storyPng.Save(stream);
  TestSlots();page=0;ShowPage();w.Content=root;
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
  using(var file=File.Create("preview.png"))png.Save(file);
  byte[] initial=s.raw,original=s.original;
  s.Commit(s.Config(),s.game);Reload();
  if(s.values[DX+"Resolution"]!="3840x2160"||s.values["Glide.Resolution"]!="unforced"||Mode()!="border"||!original.SequenceEqual(s.game))throw new Exception("profile");
  device=0;player=0;page=2;ShowPage();
  var keyBox=(ComboBox)((DockPanel)((Border)rows.Children[12]).Child).Children[0];
  if(keyBox.Items.Contains("Num0")||keyBox.Items.Contains("Num Enter"))throw new Exception("P2 reservation");
  keyBox.SelectedItem="T";
  if(s.Read(4)!=20)throw new Exception("key selection");
  s.Commit(s.Config(),s.game);Reload();
  if(s.Read(4)!=20||!s.game.Skip(8).Take(920).SequenceEqual(original.Skip(8).Take(920)))throw new Exception("controls");
  s.Commit(initial,original);Reload();
  if(!s.raw.SequenceEqual(initial)||!s.game.SequenceEqual(original))throw new Exception("restore");
  Profile("desktop",true);s.Commit(s.Config(),s.game); Reload();
  if(s.values[DX+"Resolution"]!="desktop"||s.values[DX+"Antialiasing"]!="off"||Mode()!="border")throw new Exception("safe");
  s.Commit(initial,original);File.WriteAllText("result.txt","OK");
 }
 [STAThread] static int Main(string[] args){
  Environment.CurrentDirectory=AppDomain.CurrentDomain.BaseDirectory;
  bool test=args.Contains("--test")&&File.Exists("isolated.test")&&!File.Exists("TMNT.exe");
  try{
   if(args.Length==1&&args[0]=="--prepare-story"){
    var setup=new Launcher();setup.CheckBuild();setup.ReadInput();setup.GameFile();setup.SaveInput();return 0;
   }
   if(args.Length==1&&args[0]=="--coop"){
    var cfg=new Settings();ApplyCoop(cfg);cfg.Commit(cfg.raw,cfg.game);
    Log("Applied local co-op keyboard preset");return 0;
   }
   if(!test&&!PrepareGame())return 0;
   if(test)InstallDefaults();
   T.Init(test);
   var app=new Application();var launcher=new Launcher();launcher.Init();
   if(test)launcher.Test();else {if(args.Contains("--play"))launcher.w.ContentRendered+=(o,e)=>{if(!launcher.autoPlayed){launcher.autoPlayed=true;launcher.Run(()=>launcher.Save(true));}};app.Run(launcher.w);}
   return 0;
  }catch(Exception e){
   Log(e.ToString());if(test||args.Contains("--prepare-story"))File.WriteAllText("result.txt",e.ToString());else MessageBox.Show(e.Message,"TMNT Launcher");
   return 1;
  }
 }
}

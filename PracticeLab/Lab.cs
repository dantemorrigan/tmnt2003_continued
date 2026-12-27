using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

class LabProgram {
 [STAThread] public static int Main(string[] args){
  bool check=args.Contains("--check");
  try{
   var app=new Application();
   var tools=new Launcher();
   if(check){
    tools.VerifyFiles();
    tools.RunLab(app,true);
    return 0;
   }
   tools.RunLab(app);
   return 0;
  }catch(Exception e){
   if(check){
    try{
     string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PracticeLab");
     Directory.CreateDirectory(folder);
     File.WriteAllText(Path.Combine(folder,"check-error.txt"),e.ToString());
    }catch(IOException){}catch(UnauthorizedAccessException){}
   }
   else MessageBox.Show(e.Message,"TMNT Lab");
   return 1;
  }
 }
}

partial class Launcher {
 Window lab;
 ComboBox areaBox;
 CheckBox last,fragile,infinite;
 TextBlock report,live;
 Button startLab;
 bool f5Held;
 string[] AreaNames(){
  var names=L(
   "Drain|Streets|Alley|Rooftops|Stockman|Boxes|Antiques|Subway station|Train|Bridge|Scrapyard|Nano|Warehouse|Truck|Construction site|Steel beams|Turtlebot|Helicopter|Foot|Museum|Dinosaurs|Egypt|Courtyard|Japanese gallery|Cavern|Greenhouse|Outside the lab|Genetics|Computer room|Master|Entrance|Garden|Laboratory|Mouser hangar|Ruined hangar|Elevator hall|Shredder|Oroku Saki",
   "Канализация|Улицы|Переулок|Крыши|Стокман|Ящики|Антикварная лавка|Станция метро|Поезд|Мост|Свалка|Нано|Склад|Грузовик|Стройка|Балки|Черепахобот|Вертолёт|Фут|Музей|Динозавры|Египет|Внутренний двор|Японская галерея|Пещера|Оранжерея|У лаборатории|Генетика|Компьютерный зал|Мастер|Вход|Сад|Лаборатория|Ангар маузеров|Разрушенный ангар|Лифты|Шреддер|Ороку Саки").Split('|');
  int[] first={1,7,13,20,25,31};
  for(int i=0;i<names.Length;i++){
   int id=i+1,chapter=first.Count(n=>n<=id);
   string label=(id==6||id==19||id==30)?L("Dojo","Додзё"):chapter+"-"+(id-first[chapter-1]+1);
   names[i]=label+"    /    "+names[i];
  }
  return names;
 }
 public void VerifyFiles(){
  originalBuild=File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"TMNT.exe"));
  VerifyLab();
 }
 void Report(string message){report.Text=message;Log("Lab "+message);}
 void TryLab(Action work){
  try{work();}catch(Exception ex){Report(ex.Message);}
 }
 Button LabButton(string title,Action work){
  var button=new Button{Content=title,Margin=new Thickness(3),Padding=new Thickness(9),MinHeight=40};
  button.Click+=(o,e)=>TryLab(work);
  return button;
 }
 CheckBox Flag(string title,bool value){
  return new CheckBox{Content=title,IsChecked=value,Foreground=Brushes.White,Margin=new Thickness(3,7,3,6),VerticalContentAlignment=VerticalAlignment.Center};
 }
 void Restore(int id){
  Require(child==null&&!Playing(),T.Get("UiExitGame"));
  supported=true;
  CopyStory(Slot(id),SaveName);
  Report(L("Lab save restored. Choose Load in the game.","Копия восстановлена. В игре выберите «Загр.»."));
 }
 void UpdateLab(){
  bool running=child!=null&&!child.HasExited;
  startLab.IsEnabled=!running;
  if(!running){
   live.Text=L("Game closed","Игра закрыта")+"    /    "+L("Lab save","Сохранение")+"   "+(File.Exists(SaveName)?File.GetLastWriteTime(SaveName).ToString("HH:mm:ss"):"—");
   f5Held=false;return;
  }
  int root=GameWord(0x60a438);
  if(root<65536)return;
  int p=GameWord(root+0x40);
  live.Text="ID "+GameWord(root+0x13c)+"     /     HP "+(p>=65536?GameWord(p+0x30).ToString():"—")+"     /     ♥ "+GameWord(root+0x24)+"     /     "+Fps(child.Id)+" FPS";
  bool f5=Active()&&GetAsyncKeyState(0x74)<0;
  if(f5&&!f5Held)TryLab(Snapshot);
  f5Held=f5;
 }
 public void RunLab(Application app,bool verify=false){
  PrepareLab();Init();
  new WindowInteropHelper(w).EnsureHandle();
  app.ShutdownMode=ShutdownMode.OnMainWindowClose;
  lab=new Window{Title="TMNT 2003   /   Practice Lab",Width=630,Height=715,MinWidth=515,MinHeight=430,MaxHeight=SystemParameters.WorkArea.Height,
   FontFamily=new FontFamily("Segoe UI"),FontSize=15,Icon=w.Icon,Background=Color("101518"),Foreground=Brushes.White,WindowStartupLocation=WindowStartupLocation.CenterScreen};
  lab.Resources.MergedDictionaries.Add(w.Resources);
  app.MainWindow=lab;
  var stack=new StackPanel{Margin=new Thickness(26,20,26,18)};
  lab.Content=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  stack.Children.Add(new TextBlock{Text="TMNT   /   PRACTICE LAB",FontWeight=FontWeights.Bold,Foreground=Color("B1F669"),FontSize=24});
  live=new TextBlock{Margin=new Thickness(3,8,0,16),Foreground=Color("ABD1DC")};stack.Children.Add(live);
  areaBox=new ComboBox{ItemsSource=AreaNames(),SelectedIndex=0,Height=44,Margin=new Thickness(3)};
  stack.Children.Add(areaBox);
  var bosses=new UniformGrid{Columns=3};
  foreach(int id in new[]{1,37,38}){
   int selected=id-1;
   bosses.Children.Add(LabButton(AreaNames()[selected].Split('/')[1].Trim(),()=>areaBox.SelectedIndex=selected));
  }
  stack.Children.Add(bosses);
  last=Flag(L("One shared heart","Одно общее сердце"),true);
  fragile=Flag(L("1 HP for all turtles","1 HP у всех черепашек"),true);
  infinite=Flag(L("Unlimited continues and frozen countdown","Не тратить сердца и остановить таймер"),true);
  stack.Children.Add(last);stack.Children.Add(fragile);stack.Children.Add(infinite);
  startLab=LabButton(L("▶   Start test","▶   Запустить тест"),StartPractice);
  startLab.Background=Color("B1F669");startLab.Foreground=Color("101518");stack.Children.Add(startLab);
  stack.Children.Add(new TextBlock{Text=L("Choose Story, a turtle and the first stage. It loads your target. Exit the game to change targets.",
    "Выберите сюжет, черепашку и первый этап. Загрузится выбранная зона. Для смены зоны выйдите из игры."),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(3,8,3,16)});
  var saves=new UniformGrid{Columns=2};
  saves.Children.Add(LabButton(L("Back up lab save","Копия в слот 1"),()=>{supported=true;CopyStory(SaveName,Slot(1));Report(L("Lab slot 1 saved.","Записан тестовый слот 1."));}));
  saves.Children.Add(LabButton(L("Restore lab slot 1","Загрузить слот 1"),()=>Restore(1)));
  saves.Children.Add(LabButton(L("F5   Capture progress","F5   Снять прогресс"),Snapshot));
  saves.Children.Add(LabButton(L("Restore lab slot 5","Загрузить слот 5"),()=>Restore(5)));
  stack.Children.Add(saves);
  stack.Children.Add(new TextBlock{Text=L("F5 in combat saves campaign progress to test slot 5. Experimental. No position or mid-fight state. Only PracticeLab/Run is used.",
    "F5 в бою записывает прогресс кампании в слот 5. Экспериментально, без позиции и состояния боя. Используется только PracticeLab/Run."),TextWrapping=TextWrapping.Wrap,Foreground=Color("A9BEC3"),Margin=new Thickness(3,10,3,8)});
  report=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Color("B1F669"),Margin=new Thickness(3)};
  stack.Children.Add(report);
  lab.Closing+=(o,e)=>{if(child!=null&&!child.HasExited){e.Cancel=true;Report(T.Get("UiExitGame"));}};
  var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};
  int times=0;
  tick.Tick+=(o,e)=>{
   if(++times%10==0||f5Held||(Active()&&GetAsyncKeyState(0x74)<0))UpdateLab();
  };
  UpdateLab();
  if(verify){
   stack.Measure(new Size(565,Double.PositiveInfinity));
   stack.Arrange(new Rect(0,0,565,stack.DesiredSize.Height));
   Require(areaBox.Items.Count==38&&startLab.IsEnabled,"Lab UI");
   return;
  }
  tick.Start();app.Run(lab);
 }
}

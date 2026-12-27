using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Controls;
using System.Windows;
partial class Launcher {
 const string SaveName="savegame.dat", Store="StorySlots", Mod="TMNT-Continue.exe";
 const string GameHash="6D51922B33855BD5DA262E795A5156068B3C095DB642758ED0C4A076699DA8D4";
 bool supported;
 static string Hash(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");}
 static byte[] ExtendedStory(byte[] game){
  if(Hash(game)!=GameHash)throw new InvalidDataException("Версия TMNT.exe не поддерживает режим продолжений.");
  var copy=(byte[])game.Clone();
  // All three story joins/retries use the shared heart counter. Keep its current balance.
  copy[0x4276]=copy[0x4277]=copy[0x4278]=0x90;
  // Freeze elapsed seconds only in the continue prompt. Input and the rest of the game still advance.
  copy[0x1197b]=0x31;copy[0x1197c]=0xc0;copy[0x1197d]=0x90;
  return copy;
 }
 string GameFile(){
  var original=File.ReadAllBytes("TMNT.exe");
  supported=Hash(original)==GameHash;
  if(binds[10]==0)return "TMNT.exe";
  byte[] data=ExtendedStory(original);
  if(!File.Exists(Mod)){
   string tmp=Mod+"."+Guid.NewGuid()+".tmp";
   try{File.WriteAllBytes(tmp,data);File.Move(tmp,Mod);}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  if(!File.ReadAllBytes(Mod).SequenceEqual(data))throw new Exception("Неизвестная копия "+Mod+". Для запуска выберите обычные продолжения.");
  return Mod;
 }
 public static bool Playing(){
  bool active=false;
  foreach(var name in new[]{"TMNT","TMNT-Continue"})
   foreach(var p in Process.GetProcessesByName(name)){active=true;p.Dispose();}
  return active;
 }
 static string Slot(int index){return Path.Combine(Store,"slot-"+index+".dat");}
 static byte[] ReadSave(string path){
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   if(f.Length==0||f.Length>16777216)throw new InvalidDataException("Некорректный размер сохранения.");
   using(var reader=new BinaryReader(f))return reader.ReadBytes((int)f.Length);
  }
 }
 static void WriteSave(string path,byte[] data){
  Directory.CreateDirectory(Store);
  string tmp=path+"."+Guid.NewGuid()+".tmp";
  try{
   File.WriteAllBytes(tmp,data);
   if(File.Exists(path))File.Replace(tmp,path,Path.Combine(Store,"before-"+DateTime.UtcNow.Ticks+".dat"));
   else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void CopyStory(string from,string to){
  if(!File.Exists(from))throw new Exception("Сначала выберите «Сохр.» в главном меню игры.");
  var data=ReadSave(from);
  if(File.Exists(to)&&ReadSave(to).SequenceEqual(data))return;
  WriteSave(to,data);
 }
 void RestoreStory(string path){
  if(Playing())throw new Exception("Выйдите из игры перед восстановлением.");
  if(!Confirm("Сделать эту запись активной? Текущий прогресс на диске останется в истории. После запуска выберите «Загр.»."))return;
  if(Playing())return;
  CopyStory(path,SaveName);ShowPage();Status("Запись восстановлена. В меню игры выберите «Загр.».");
 }
 void SlotRow(int n){
  string path=Slot(n);
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  var save=Btn("Записать",()=>{
   if(File.Exists(path)&&!Confirm("Обновить слот "+n+"? Прежняя запись останется в истории."))return;
   CopyStory(SaveName,path);ShowPage();Status("Слот "+n+" обновлён.");
  });
  var load=Btn("Загрузить",()=>RestoreStory(path));
  save.Margin=new Thickness(0,0,4,0);save.Padding=load.Padding=new Thickness(4,3,4,3);
  save.IsEnabled=File.Exists(SaveName);load.IsEnabled=File.Exists(path)&&child==null;
  if(n!=0)grid.Children.Add(save);else grid.Columns=1;
  grid.Children.Add(load);
  Row((n==0?"Автокопия":"Слот "+n)+"   ·   "+(File.Exists(path)?File.GetLastWriteTime(path).ToString("dd.MM.yy  HH:mm:ss"):"пусто"),grid);
 }
 void StoryPage(){
  Choice("Продолжения в сюжете",binds[10].ToString(),"1=Без лимита и таймера|0=Обычные",v=>binds[10]=int.Parse(v));
  Note("После гибели нажмите Enter или Num Enter для второго игрока. В режиме без лимита сердца не расходуются, а таймер не идёт.");
  Note(File.Exists(SaveName)?"Слоты хранят последнее сохранение игры. Для загрузки закройте игру, выберите слот и после запуска нажмите «Загр.».":"Пока нет savegame.dat. Завершите уровень и сохранитесь через «Сохр.» в игре. Слоты не фиксируют позицию внутри зоны.");
  for(int i=0;i<=5;i++)SlotRow(i);
  if(Directory.Exists(Store)){
   foreach(string path in Directory.GetFiles(Store,"before-*.dat").OrderByDescending(f=>f).Take(8)){
    long ticks;
    if(!long.TryParse(Path.GetFileNameWithoutExtension(path).Substring(7),out ticks)||ticks<0||ticks>DateTime.MaxValue.Ticks)continue;
    Row("История   ·   "+new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yy  HH:mm:ss"),Btn("Вернуть",()=>RestoreStory(path)));
   }
  }
 }
 DateTime lastStory;
 void AutoStory(){
  try{
   if(!File.Exists(SaveName))return;
   var stamp=File.GetLastWriteTimeUtc(SaveName);
   if(stamp==lastStory||(!childExited&&DateTime.UtcNow-stamp<TimeSpan.FromSeconds(1)))return;
   CopyStory(SaveName,Slot(0));lastStory=stamp;Log("Story save archived");
  }catch(Exception ex){Log("Save unavailable: "+ex.Message);}
 }
 bool childExited{get{return child==null||child.HasExited;}}
 void TestSlots(){
  if(File.Exists(SaveName)||Directory.Exists(Store))throw new Exception("Use a fresh test folder");
  var first=new byte[]{7,2,4};var second=new byte[]{1,3,5};
  WriteSave(SaveName,first);CopyStory(SaveName,Slot(1));WriteSave(SaveName,second);AutoStory();
  for(int n=2;n<=5;n++)CopyStory(SaveName,Slot(n));
  CopyStory(Slot(1),SaveName);
  for(int n=2;n<=5;n++)if(!ReadSave(Slot(n)).SequenceEqual(second))throw new Exception("independent slots");
  if(Directory.GetFiles(Store,"before-*.dat").Length!=2)throw new Exception("save history");
  if(!ReadSave(SaveName).SequenceEqual(first)||!ReadSave(Slot(0)).SequenceEqual(second))throw new Exception("slots");
 }
}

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
  if(Hash(game)!=GameHash)throw new InvalidDataException(T.Get("StoryUnsupported"));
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
  if(!File.ReadAllBytes(Mod).SequenceEqual(data))throw new Exception(T.Format("StoryCopyUnknown",Mod));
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
   if(f.Length==0||f.Length>16777216)throw new InvalidDataException(T.Get("StoryInvalidSize"));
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
 // The supported PC build stores an 8-bit sum at the start of its eight-byte trailer.
 const int StoryLength=0x1168, StoryChecksum=0x1160;
 static bool ValidStory(byte[] data){
  return data.Length==StoryLength && data[0]==3 &&
   data[StoryChecksum]==(data.Take(StoryChecksum).Sum(value=>(int)value)&255);
 }
 void CopyStory(string from,string to){
  if(!File.Exists(from))throw new Exception(T.Get("StoryMissing"));
  var data=ReadSave(from);
  if(supported&&!ValidStory(data))throw new InvalidDataException(T.Get("StoryInvalidData"));
  if(File.Exists(to)&&new FileInfo(to).Length==data.Length&&ReadSave(to).SequenceEqual(data))return;
  WriteSave(to,data);
 }
 void RestoreStory(string path){
  if(Playing())throw new Exception(T.Get("StoryExitFirst"));
  if(!Confirm(T.Get("StoryRestorePrompt")))return;
  if(Playing())return;
  CopyStory(path,SaveName);ShowPage();Status(T.Get("StoryRestored"));
 }
 void SlotRow(int n){
  string path=Slot(n);
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  var save=Btn(T.Get("StorySave"),()=>{
   if(File.Exists(path)&&!Confirm(T.Format("StoryOverwritePrompt",n)))return;
   CopyStory(SaveName,path);ShowPage();Status(T.Format("StorySaved",n));
  });
  var load=Btn(T.Get("StoryLoad"),()=>RestoreStory(path));
  save.Margin=new Thickness(0,0,4,0);save.Padding=load.Padding=new Thickness(4,3,4,3);
  save.IsEnabled=File.Exists(SaveName);load.IsEnabled=File.Exists(path)&&child==null;
  if(n!=0)grid.Children.Add(save);else grid.Columns=1;
  grid.Children.Add(load);
  Row((n==0?T.Get("StoryAuto"):T.Format("StorySlot",n))+"   ·   "+(File.Exists(path)?File.GetLastWriteTime(path).ToString("dd.MM.yy  HH:mm:ss"):T.Get("StoryEmpty")),grid);
 }
 void StoryPage(){
  if(supported){
   Choice(T.Get("StoryContinues"),binds[10].ToString(),T.Get("StoryContinueOptions"),v=>binds[10]=int.Parse(v));
   Note(T.Get("StoryContinueHelp"));
  }else Note(T.Get("StoryUnsupported"));
  Note(T.Get(File.Exists(SaveName)?"StorySlotHelp":"StoryFirstSave"));
  for(int i=0;i<=5;i++)SlotRow(i);
  if(Directory.Exists(Store)){
   foreach(string path in Directory.GetFiles(Store,"before-*.dat").OrderByDescending(f=>f).Take(8)){
    long ticks;
    if(!long.TryParse(Path.GetFileNameWithoutExtension(path).Substring(7),out ticks)||ticks<0||ticks>DateTime.MaxValue.Ticks)continue;
    Row(T.Get("StoryHistory")+"   ·   "+new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yy  HH:mm:ss"),Btn(T.Get("StoryRestore"),()=>RestoreStory(path)));
   }
  }
 }
 DateTime lastStory;
 string lastStoryError;
 void AutoStory(){
  try{
   if(!File.Exists(SaveName))return;
   var stamp=File.GetLastWriteTimeUtc(SaveName);
   if(stamp==lastStory||(!childExited&&DateTime.UtcNow-stamp<TimeSpan.FromSeconds(1)))return;
   CopyStory(SaveName,Slot(0));lastStory=stamp;lastStoryError=null;Log("Story save archived");
  }catch(Exception ex){
   if(lastStoryError!=ex.Message)Log("Save unavailable: "+ex.Message);
   lastStoryError=ex.Message;
  }
 }
 bool childExited{get{return child==null||child.HasExited;}}
 void TestSlots(){
  if(File.Exists(SaveName)||Directory.Exists(Store))throw new Exception("Use a fresh test folder");
  var first=new byte[StoryLength];
  first[0]=first[StoryChecksum]=3;
  var second=(byte[])first.Clone();
  second[1]=255;
  if(ValidStory(second))throw new Exception("corrupt story checksum");
  second[StoryChecksum]=2;
  if(!ValidStory(first)||!ValidStory(second))throw new Exception("story checksum");
  WriteSave(SaveName,first);CopyStory(SaveName,Slot(1));WriteSave(SaveName,second);AutoStory();
  for(int n=2;n<=5;n++)CopyStory(SaveName,Slot(n));
  CopyStory(Slot(1),SaveName);
  for(int n=2;n<=5;n++)if(!ReadSave(Slot(n)).SequenceEqual(second))throw new Exception("independent slots");
  if(Directory.GetFiles(Store,"before-*.dat").Length!=2)throw new Exception("save history");
  if(!ReadSave(SaveName).SequenceEqual(first)||!ReadSave(Slot(0)).SequenceEqual(second))throw new Exception("slots");
 }
}

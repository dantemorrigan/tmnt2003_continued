using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

partial class Launcher {
 // Keep game assets shared on disk. All generated EXEs, saves and settings belong to the lab.
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool CreateHardLink(string link,string existing,IntPtr reserved);
 [DllImport("kernel32.dll",EntryPoint="ReadProcessMemory")]
 static extern bool ReadProgress(IntPtr process,IntPtr address,[Out]byte[] bytes,IntPtr size,out IntPtr read);
 const int FirstMapEntry=0x19a9c8,StartHearts=0x1df824,HealthTable=0x1df348;
 const string PracticeFile="TMNT-Continue.exe";
 byte[] originalBuild;
 string rootPath;
 static string L(string english,string russian){return T.Russian?russian:english;}
 static void Require(bool ok,string message){if(!ok)throw new InvalidDataException(message);}

 void PrepareLab(){
  rootPath=AppDomain.CurrentDomain.BaseDirectory;
  originalBuild=File.ReadAllBytes(Path.Combine(rootPath,"TMNT.exe"));
  Require(Hash(originalBuild)==GameHash,T.Get("StoryUnsupported"));
  string folder=Path.Combine(rootPath,"PracticeLab","Run");
  Directory.CreateDirectory(folder);
  foreach(string dir in new[]{Path.GetDirectoryName(folder),folder})
   Require((File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0,"Invalid lab folder.");
  Environment.CurrentDirectory=folder;
  foreach(string name in new[]{"TMNT.DAT","TMNT_V00.DAT","TMNT_V01.DAT","TMNT_V02.DAT","bgm.afs","se.afs","voice.afs"}){
   string source=Path.Combine(rootPath,name);
   if(!File.Exists(name)&&!CreateHardLink(Path.GetFullPath(name),source,IntPtr.Zero))
    throw new IOException(name+" / "+Marshal.GetLastWin32Error());
   Require(new FileInfo(name).Length==new FileInfo(source).Length,name);
  }
  foreach(string name in new[]{Settings.Dat,InputPath,Settings.Conf,"TMNTLanguage.ini"}){
   string source=Path.Combine(rootPath,name);
   if(!File.Exists(name)&&File.Exists(source))File.Copy(source,name);
  }
  InstallDefaults();T.Init(false);supported=true;
 }

 static byte[] PracticeBuild(byte[] original,int area,bool lastHeart,bool lowHealth,bool unlimited){
  Require(Hash(original)==GameHash&&area>=1&&area<=38,T.Get("StoryUnsupported"));
  byte[] data=unlimited?ExtendedStory(original):(byte[])original.Clone();
  // Only the first map entry changes. The game handles loading and all zone cleanup.
  Require(BitConverter.ToInt32(data,FirstMapEntry)==1&&BitConverter.ToInt32(data,StartHearts)==6,"Map format");
  data[FirstMapEntry]=(byte)area;
  if(lastHeart)data[StartHearts]=1;
  for(int turtle=1;turtle<=4;turtle++){
   int offset=HealthTable+16*turtle;
   Require(BitConverter.ToInt32(data,offset)==200,"HP format");
   if(lowHealth)data[offset]=1;
  }
  return data;
 }

 void StartPractice(){
  Require(child==null&&!Playing(),T.Get("UiExitGame"));
  var data=PracticeBuild(originalBuild,areaBox.SelectedIndex+1,last.IsChecked==true,fragile.IsChecked==true,infinite.IsChecked==true);
  if(File.Exists(PracticeFile)){
   Require(File.Exists("generated.sha256")&&File.ReadAllText("generated.sha256")==Hash(File.ReadAllBytes(PracticeFile)),
    L("Unknown lab EXE. Move it out of PracticeLab/Run first.","Неизвестная копия EXE. Перенесите её из PracticeLab/Run."));
  }
  string tmp=PracticeFile+"."+Guid.NewGuid()+".tmp";
  try{
   File.WriteAllBytes(tmp,data);
   if(File.Exists(PracticeFile))File.Replace(tmp,PracticeFile,null);
   else File.Move(tmp,PracticeFile);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
  File.WriteAllText("generated.sha256",Hash(data));
  s=new Settings();supported=true;ReadInput();
  if(s.game!=null){
   ApplyCoop(s);
   s.Write(792,1280);s.Write(796,720);
  }
  SetMode("border");
  s.values[X+"FPSLimit"]="60";s.values[G+"CaptureMouse"]="false";
  s.Commit(s.Config(),s.game);
  s=new Settings();AutoStory();
  Log("Practice area="+(areaBox.SelectedIndex+1)+" heart="+last.IsChecked+" fragile="+fragile.IsChecked+" infinite="+infinite.IsChecked);
  LaunchSession(PracticeFile);
  Report(L("Select Story and the first stage on the map.","Войдите в сюжет и выберите первый этап на карте."));
 }

 byte[] ReadBlock(int ptr){
  var data=new byte[0x10e8];IntPtr length;
  Require(ptr>=65536&&ReadProgress(child.Handle,new IntPtr(ptr),data,new IntPtr(data.Length),out length)&&length.ToInt32()==data.Length,
   L("Progress unavailable.","Прогресс недоступен."));
  return data;
 }
 void Snapshot(){
  Require(child!=null&&!child.HasExited&&supported&&GameWord(0x60eaec)!=0,L("Enter a fight first.","Сначала начните бой."));
  int root=GameWord(0x60a438),task=GameWord(0x60eae8);
  Require(root>=65536&&task>=65536&&GameWord(root+0x18)==0&&GameWord(task+0x40)==0x411c48,L("Wait for active combat.","Дождитесь активного боя."));
  int ptr=GameWord(0x60eae4);
  var data=ReadBlock(ptr);
  Require(ptr==GameWord(0x60eae4)&&data.Any(b=>b!=0)&&data.SequenceEqual(ReadBlock(ptr)),L("Progress changing. Try again.","Прогресс изменяется. Повторите позже."));
  // Native progression only. Do not copy runtime objects, options or machine data.
  var save=new byte[StoryLength];save[0]=3;data.CopyTo(save,8);
  save[StoryChecksum]=(byte)(save.Take(StoryChecksum).Sum(b=>(int)b)&255);
  Require(ValidStory(save),"Checksum");
  WriteSave(Slot(5),save);
  Report(L("Lab slot 5 saved. Exit the game to restore.","Прогресс в тестовом слоте 5. Для загрузки выйдите из игры."));
 }

 void VerifyLab(){
  for(int id=1;id<=38;id++){
   byte[] data=PracticeBuild(originalBuild,id,true,true,true);
   string area=Encoding.ASCII.GetString(data,0x1e0564+56*id,32).Split('\0')[0];
   Require(BitConverter.ToInt32(data,FirstMapEntry)==id&&area.Length>0&&BitConverter.ToInt32(data,StartHearts)==1,"Area "+id);
   for(int p=1;p<=4;p++)Require(BitConverter.ToInt32(data,HealthTable+16*p)==1,"HP");
   if(id==37||id==38)Console.WriteLine(id+" "+area);
  }
  Require(PracticeBuild(originalBuild,1,false,false,false).SequenceEqual(originalBuild),"Normal mode");
  Require(PracticeBuild(originalBuild,1,false,false,true).SequenceEqual(ExtendedStory(originalBuild)),"Continue mode");
  Require(AreaNames().Length==38,"Area list");
 }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyProduct("TMNT 2003 Continued")]

partial class Launcher {
 static readonly string BuildVersion=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
 const string DownloadUrl="https://github.com/dantemorrigan/tmnt2003_continued/releases/latest/download/TMNTLauncher.exe";

 static void DownloadLauncher(){
  Process.Start(new ProcessStartInfo(DownloadUrl){UseShellExecute=true});
 }

 // Write complete files before making them visible to the game.
 static void InstallFile(string path, Stream source, bool replace){
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var output=File.Open(tmp,FileMode.CreateNew,FileAccess.Write))source.CopyTo(output);
   if(replace)File.Replace(tmp,path,path+"."+DateTime.UtcNow.Ticks+".bak");
   else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }

 static void InstallDefaults(){
  foreach(string file in new[]{"D3D9.dll",Settings.Conf}){
   if(File.Exists(file))continue;
   using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
    InstallFile(file,data,false);
   Log("Installed "+file);
  }
 }

 static bool PrepareGame(){
  var self=Assembly.GetExecutingAssembly().Location;
  if(!File.Exists("TMNT.exe")){
   var dialog=new OpenFileDialog{
    Title=T.Get("UiBrowse"),
    Filter="Teenage Mutant Ninja Turtles (2003)|TMNT.exe",RestoreDirectory=true
   };
   if(dialog.ShowDialog()!=true)return false;
   if(!String.Equals(Path.GetFileName(dialog.FileName),"TMNT.exe",StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException(T.Get("UiSelectExe"));
   Environment.CurrentDirectory=Path.GetDirectoryName(dialog.FileName);
  }
  var files=new[]{"TMNT.DAT","TMNT_V00.DAT","TMNT_V01.DAT","TMNT_V02.DAT","bgm.afs","se.afs","voice.afs"};
  var missing=files.Where(path=>!File.Exists(path)||new FileInfo(path).Length==0).ToArray();
  if(missing.Length>0)throw new InvalidDataException(T.Format("UiMissing",string.Join(", ",missing)));
  bool copy=!String.Equals(self,Path.GetFullPath("TMNTLauncher.exe"),StringComparison.OrdinalIgnoreCase);
  if(!copy && File.Exists(Settings.Conf) && File.Exists("D3D9.dll"))return true;
  if(Playing())throw new IOException(T.Get("UiExitInstall"));
  bool replace=copy && File.Exists("TMNTLauncher.exe");
  string prompt=T.Get("UiPrompt")+Environment.CurrentDirectory+"?\n\n"+
   (replace?T.Get("UiPrevious"):"")+
   T.Get("UiDefaults");
  if(MessageBox.Show(prompt,"TMNT 2003 Continued",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return false;
  InstallDefaults();
  if(copy)using(var source=File.OpenRead(self))InstallFile("TMNTLauncher.exe",source,replace);
  return true;
 }
}

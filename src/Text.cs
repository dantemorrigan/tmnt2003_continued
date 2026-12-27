using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

static class T {
 const string LanguageFile="TMNTLanguage.ini";
 static readonly Dictionary<string,string[]> messages=new Dictionary<string,string[]>();
 public static bool Russian {get; private set;}

 static T(){
  Russian=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru";
  foreach(string table in new[]{"Interface.tsv","Gameplay.tsv"}){
   using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(table))){
    string line;
    while((line=reader.ReadLine())!=null){
     if(string.IsNullOrWhiteSpace(line))continue;
     var fields=line.Replace("\\n","\n").Split('\t');
     if(fields.Length!=3 || fields[1].Length==0 || fields[2].Length==0)throw new InvalidDataException(table+" / "+fields[0]);
     messages.Add(fields[0],fields);
    }
   }
  }
 }
 public static void Init(bool test){
  if(test){Russian=false;return;}
  if(!File.Exists(LanguageFile))return;
  var lang=File.ReadAllText(LanguageFile).Trim();
  if(lang=="en"||lang=="ru")Russian=lang=="ru";
 }
 public static void Switch(){
  File.WriteAllText(LanguageFile,Russian?"en":"ru");
  Russian=!Russian;
 }
 public static string Get(string id){return messages[id][Russian?2:1];}
 public static string Format(string id,params object[] values){return string.Format(Get(id),values);}
}

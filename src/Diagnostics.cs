using System;
using System.Diagnostics;
using System.Globalization;

partial class Launcher {
 readonly Stopwatch statsWatch=new Stopwatch();
 string previousStory;
 int previousState,previousTicks;
 long previousClock;

 void ResetStats(){
  previousStory=null;
  previousState=previousTicks=0;
  previousClock=0;
  statsWatch.Restart();
 }

 // Read the high half again in case the game clock crossed a 32-bit boundary.
 long GameCounter(int address){
  int high=GameWord(address+4);
  uint low=unchecked((uint)GameWord(address));
  if(high!=GameWord(address+4))return 0;
  return ((long)high<<32)|low;
 }

 string StoryStatus(int state){
  if(state<65536||GameWord(0x60eaec)==0)return null;
  int task=GameWord(0x60eae8);
  if(task<65536)return null;
  int phase=GameWord(task+0x40),flags=GameWord(state+0x14);
  string name;
  if((flags&0x40)!=0&&previousStory!=null)name="end";
  else if(phase==0x411936)name="continue";
  else if(phase==0x41181d)name="pause";
  else if(Battle(phase,flags))name="battle";
  else return null;
  string players=(GameWord(state+0x40)!=0?"1":"-")+(GameWord(state+0x84)!=0?"2":"-");
  string text=name+" phase="+phase.ToString("X")+" hearts="+GameWord(state+0x24)+" players="+players+" area="+GameWord(state+0x13c);
  if(name=="continue")text+=" countdown="+(10-GameWord(task+0x30));
  return text;
 }

 void SampleStats(){
  if(!supported||child==null)return;
  int state=GameWord(0x60a438);
  string story=StoryStatus(state);
  if(story!=previousStory){
   Log("Story "+(story??"inactive"));
   previousStory=story;
  }
  if(state!=previousState){
   previousState=state;
   previousClock=0;
  }
  double seconds=statsWatch.Elapsed.TotalSeconds;
  if(seconds<5)return;
  statsWatch.Restart();

  // The engine samples displayed frames and simulation speed separately every 12 steps.
  double fps=BitConverter.Int64BitsToDouble(GameCounter(0x69f510));
  double speed=BitConverter.Int64BitsToDouble(GameCounter(0x69f518));
  int ticks=GameWord(0x69f550);
  long clockTicks=state>=65536?GameCounter(state+0x198):0;
  long frequency=GameCounter(0x69f840);
  var culture=CultureInfo.InvariantCulture;
  string text=string.Format(culture,"Engine FPS={0:F1} speed={1:F1}% real={2:F2}s",fps,speed,seconds);
  if(previousTicks>0&&ticks>=previousTicks)
   text+=" steps/s="+((ticks-previousTicks)/seconds).ToString("F1",culture);
  if(previousClock>0&&clockTicks>=previousClock&&frequency>0)
   text+=" game="+((clockTicks-previousClock)/(double)frequency).ToString("F2",culture)+"s";
  if(story!=null)text+=" "+story;
  if(fps>0&&fps<1000&&speed>=0&&speed<2000)Log(text);
  previousClock=clockTicks;
  previousTicks=ticks;
 }
}

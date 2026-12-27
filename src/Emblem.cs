using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Emblem {
 static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
 static Brush B(string hex){return new SolidColorBrush(C(hex));}
 static Brush Grad(string a,string b){return new LinearGradientBrush(C(a),C(b),new Point(.3,0),new Point(.7,1));}
 static DrawingContext d;
 static void Shape(string path,Brush fill,double size=0,string line="07161A"){
  var pen=size==0?null:new Pen(B(line),size){LineJoin=PenLineJoin.Round};
  d.DrawGeometry(fill,pen,Geometry.Parse(path));
 }
 static byte[] Draw(int n){
  bool small=n<=24;
  var visual=new DrawingVisual();
  using(d=visual.RenderOpen()){
   d.PushTransform(new ScaleTransform(n/256.0,n/256.0));
   if(small)d.PushTransform(new MatrixTransform(1.13,0,0,1,-3,0));
   Brush ink=B("07161A");
   const string rim="M110 8 Q163 10 196 49 L211 109 205 170 Q181 221 111 245 Q43 222 17 171 L12 106 27 50 Q59 13 110 8Z";
   Shape(rim,Grad("CFFF76","388852"),11);
   Shape("M110 20 Q155 22 185 55 L199 108 193 166 Q173 207 111 231 Q53 210 29 166 L24 109 37 56 Q65 26 110 20Z",Grad("8FDA2A","176441"),small?8:6);
   if(!small){
    Shape("M37 81 L45 58 Q67 35 99 30 L70 50 61 76Z",B("CCF747"));
    Shape("M110 23 L110 42 M31 60 L68 78 M190 58 L153 77 M28 164 L60 151 M193 165 L163 151 M66 206 L79 181 M155 206 L143 181",null,6);
    Shape("M110 41 L156 68 169 143 144 187 110 201 76 186 53 145 66 69Z",Grad("BBF435","529F1C"),7);
    Shape("M59 147 L82 174 110 182 142 174 165 146 142 184 110 197 79 184Z",B("28732B"));
    Shape("M60 144 L84 160 132 164 83 166Z",B("E0FF74"));
    Shape("M110 201 L110 229",null,6);
    Shape("M77 67 L108 48 139 66 108 57Z",B("E2FF89"));
    Shape("M195 95 Q211 52 248 45 L234 66 247 70 Q218 89 206 111Z",Grad("FF5733","CD1230"),8);
    Shape("M204 102 Q245 104 249 149 L228 133 224 151 Q220 125 199 122Z",Grad("FF5733","AF0B2C"),8);
   }
   Shape("M17 81 Q101 61 201 78 L211 98 202 129 Q159 136 111 155 Q57 133 14 134 L7 102Z",Grad("FF4525","BD0926"),small?12:9);
   if(!small){
    Shape("M19 85 Q96 65 193 81 Q92 76 16 96Z",B("FF9262"));
    Shape("M15 112 L63 125 17 129Z M199 117 L153 134 197 126Z",B("850B23"));
   }
   Shape("M30 88 L107 111 96 133 Q52 139 30 88Z M191 86 L114 111 125 133 Q170 139 191 86Z",ink,small?6:3);
   Shape(small?"M31 87 L99 111 90 128 Q48 126 31 87Z M191 86 L122 111 131 128 Q174 126 191 86Z":"M43 99 L96 115 90 125 Q61 128 43 99Z M178 97 L125 115 131 125 Q161 128 178 97Z",Brushes.White);
   if(small)d.Pop();
   d.Pop();
  }
  var target=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);
  target.Render(visual);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(target));
  using(var ms=new MemoryStream()){png.Save(ms);return ms.ToArray();}
 }
 [STAThread] static void Main(){
  int[] sizes={16,20,24,32,40,48,64,96,128,256};
  var data=Array.ConvertAll(sizes,Draw);
  using(var file=new BinaryWriter(File.Create("Shell.ico"))){
   file.Write((ushort)0);file.Write((ushort)1);file.Write((ushort)sizes.Length);
   int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    file.Write((byte)sizes[i]);file.Write((byte)sizes[i]);file.Write((ushort)0);
    file.Write((ushort)1);file.Write((ushort)32);file.Write(data[i].Length);file.Write(offset);offset+=data[i].Length;
   }
   foreach(var bytes in data)file.Write(bytes);
  }
  File.WriteAllBytes("Shell.png",data[data.Length-1]);
 }
}

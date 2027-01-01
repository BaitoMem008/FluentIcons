using System;using System.IO;using System.Drawing;using System.Drawing.Imaging;using System.Drawing.Drawing2D;using System.Collections.Generic;
class Render{
 // Measure continuous fine borders and concentric contrast around the optical centre.
 static double Lum(Color c){return (.213*c.R+.715*c.G+.072*c.B)*c.A/255;}
 public static string Choose(Bitmap input){
 using(var b=Resize(input,64)){
 int area=0;double ring=0,peak=0,side=0;
 for(int y=0;y<64;y++)for(int x=0;x<64;x++)if(b.GetPixel(x,y).A>=128)area++;
 if(area<100)throw new Exception("Empty image");
 if(area<3195)return "free";
 for(int k=0;k<4;k++){
 int best=0;for(int j=1;j<=6;j++){
 int match=0;for(int t=7;t<57;t++){
 double a=Lum(b.GetPixel(k<2?t:k==2?j:63-j,k>=2?t:k==0?j:63-j));
 double d=Lum(b.GetPixel(k<2?t:k==2?j+1:62-j,k>=2?t:k==0?j+1:62-j));
 if(Math.Abs(a-d)>22)match++;}
 best=Math.Max(match,best);}
 side+=best;}
 double[] profile=new double[32];double variation=0;
 for(int r=0;r<32;r++){
 double sq=0;
 for(int i=0;i<90;i++){double a=i*Math.PI/45;
 double u=Lum(At(b,r*Math.Cos(a)/31.5,r*Math.Sin(a)/31.5));profile[r]+=u/90;sq+=u*u/90;}
 if(r>5)variation+=Math.Sqrt(Math.Max(0,sq-profile[r]*profile[r]))/26;
 if(r>=8){double diff=Math.Abs(profile[r]-profile[r-2]);ring+=diff/24;peak=Math.Max(peak,diff);}}
 if(side>=150)return "original";
 if(ring>=9 && peak>variation && peak>25)return "c";
 return "s";
 }}
 static Color Ink(Bitmap src){
 double r=0,g=0,b=0,total=0;
 using(var sample=Resize(src,32)){
 for(int y=0;y<32;y++)for(int x=0;x<32;x++){
 var c=sample.GetPixel(x,y);double w=c.A/255.0*(.15+c.GetSaturation());
 r+=c.R*w;g+=c.G*w;b+=c.B*w;total+=w;}}
 var color=Color.FromArgb((int)(r/total),(int)(g/total),(int)(b/total));
 return Blend(Color.FromArgb(49,49,54),color,.29);}
 static Bitmap Frame(Bitmap src,int n,string mode,Color ink){
 var result=new Bitmap(n,n);
 int size=(int)Math.Round(n*234.0/256);
 if(mode=="original"||mode=="free"){
 using(var g=Graphics.FromImage(result))using(var scaled=Resize(src,size))
 g.DrawImageUnscaled(scaled,(n-size)/2,(n-size)/2);
 return result;}
 double half=size*.5,rad=mode=="c"?half:size*.13,edge=Math.Max(1,size*.024);
 using(var sample=Resize(src,size)){
 for(int j=0;j<n;j++)for(int i=0;i<n;i++){
 double u=i+.5-n*.5,v=j+.5-n*.5;
 double x=Math.Abs(u)-half+rad,y=Math.Abs(v)-half+rad;
 double d=rad-Math.Sqrt(Math.Max(0,x)*Math.Max(0,x)+Math.Max(0,y)*Math.Max(0,y))-Math.Min(0,Math.Max(x,y));
 if(d<=-.5)continue;
 Color c=At(sample,u/half,v/half);
 var fill=Blend(ink,c,c.A/255.0);
 var rgb=Blend(ink,fill,Clamp(d-edge+.5)*(1-.13*Math.Exp(-Math.Max(0,d-edge))));
 result.SetPixel(i,j,Color.FromArgb((int)Math.Round(255*Clamp(d+.5)),rgb));}}
 return result;}
 public static byte[] Game(byte[] bytes,out string mode,out byte[] preview){
 using(var input=new MemoryStream(bytes))using(var src=new Bitmap(input)){
 mode=Choose(src);return ExportGame(src,mode,out preview);}}
 public static byte[] ExportGame(Bitmap src,string mode,out byte[] preview){{var ink=Ink(src);preview=null;
 using(var output=new MemoryStream())using(var w=new BinaryWriter(output)){
 int[] sizes={16,20,24,32,40,48,64,96,128,256};
 w.Write((short)0);w.Write((short)1);w.Write((short)10);int offset=166;
 var layers=new List<byte[]>();
 foreach(int n in sizes)using(var image=Frame(src,n,mode,ink))using(var m=new MemoryStream()){
 image.Save(m,ImageFormat.Png);var p=m.ToArray();if(n==256)preview=p;
 w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);w.Write(p.Length);w.Write(offset);
 offset+=p.Length;layers.Add(p);}
 foreach(var p in layers)w.Write(p);return output.ToArray();}}}
 const int N=320;
 static double Clamp(double a){return Math.Max(0,Math.Min(1,a));}
 static double Ramp(double v,double a,double b){double t=Clamp((v-a)/(b-a));return t*t*(3-2*t);}
 static double Norm(double x,double y,double p){return Math.Pow(Math.Pow(Math.Abs(x),p)+Math.Pow(Math.Abs(y),p),1/p);}
 static Color Blend(Color a, Color b,double t){t=Clamp(t);return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 static Color Tone(Color a,double k){return Blend(a,k<0?Color.Black:Color.White,Math.Abs(k));}
 static Color Sat(Color a,double s){double l=(a.R*.25+a.G*.65+a.B*.1);return Color.FromArgb((int)(Clamp((l+(a.R-l)*s)/255)*255),(int)(Clamp((l+(a.G-l)*s)/255)*255),(int)(Clamp((l+(a.B-l)*s)/255)*255));}
 static Bitmap Resize(Bitmap img,int n){var b=new Bitmap(n,n);using(var g=Graphics.FromImage(b))using(var ia=new ImageAttributes()){ia.SetWrapMode(WrapMode.TileFlipXY);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(img,new Rectangle(0,0,n,n),0,0,img.Width,img.Height,GraphicsUnit.Pixel,ia);}return b;}
 static Color At(Bitmap b,double x,double y){return b.GetPixel((int)Math.Round(Clamp(x*.5+.5)*(b.Width-1)),(int)Math.Round(Clamp(y*.5+.5)*(b.Height-1)));}
 static void Ico(Bitmap img,string dest){
 using(var file=new BinaryWriter(File.Create(dest))){
 int[] sizes={16,20,24,32,40,48,64,96,128,256};var list=new List<byte[]>();int offset=166;
 file.Write((short)0);file.Write((short)1);file.Write((short)10);
 foreach(int n in sizes)using(var image=Resize(img,n))using(var m=new MemoryStream()){
 image.Save(m,ImageFormat.Png);var bytes=m.ToArray();list.Add(bytes);
 file.Write((byte)n);file.Write((byte)n);file.Write((short)0);file.Write((short)1);file.Write((short)32);file.Write(bytes.Length);file.Write(offset);offset+=bytes.Length;}
 foreach(var data in list)file.Write(data);}}
 public static byte[] Effect(byte[] bytes,int v){
 using(var input=new MemoryStream(bytes))using(var orig=new Bitmap(input))using(var src=Resize(orig,N))using(var blur=Resize(src,6))using(var soft=Resize(blur,N)){
 double r=0,g=0,b=0,sum=0;int count=0;
 for(int j=0;j<N;j+=4)for(int i=0;i<N;i+=4){
 Color c=src.GetPixel(i,j);if(c.A<120)continue;count++;double w=.06+c.GetSaturation()*Math.Sin(Math.PI*c.GetBrightness());r+=c.R*w;g+=c.G*w;b+=c.B*w;sum+=w;}
 if(sum==0)throw new Exception("图标完全透明");Color key=Sat(Color.FromArgb((int)(r/sum),(int)(g/sum),(int)(b/sum)),1.7);
 if(key.GetSaturation()<.12)key=Blend(key,Color.SteelBlue,.58);
 bool free=count<.78*N*N/16;

 using(var img=new Bitmap(N,N)){
 bool floating=v==1&&free;
 bool glass=v==2;
 for(int j=0;j<N;j++)for(int i=0;i<N;i++){
 double x=(i+.5-N/2)/(N*.455),y=(j+.5-N/2)/(N*.455);
 double p=glass?4.15:v==1?10:5.8;
 double d=Norm(x,y,p),edge=1-d,alpha=Ramp(edge,-.004,.004);
 if(floating){Color u=At(src,x,y);if(Math.Abs(x)>1||Math.Abs(y)>1)continue;
 img.SetPixel(i,j,Color.FromArgb(u.A,Tone(Sat(u,1.10),-.055*x-.075*y+.055*Ramp(-x*.6-y,.25,.31))));continue;}
 double face=v==1?Norm((x+.028)/.968,(y+.055)/.941,p):d;
 if(alpha<=0)continue;
 Color ambient=At(soft,x,y);
 Color baseColor=Blend(key,ambient,ambient.A/390.0);
 double shade=.13-.15*y-.12*x;
 if(free)baseColor=Tone(key,key.GetBrightness()>.48?-.48+shade*.6:.28+shade);
 Color outc=Tone(baseColor,shade*.6);
 if(v==1&&face>1){outc=Tone(key,.05-.36*x+.18*Ramp(x+y,.98,1.02));}
 else{
 double shrink=free?(glass?.79:.855):(v==1?.955:glass?.948:.963);
 double diff=glass?.041*(1-Ramp(edge,0,.135)):0;
 double u=(x+(v==1?.028:0))*(1-diff)/shrink,t=(y+(v==1?.055:0))*(1-diff)/(shrink*(v==1?.98:1));
 Color fg=At(src,u,t);
 double content=fg.A/255.0;
 if(free)content*=1-Ramp(Math.Max(Math.Abs(u),Math.Abs(t)),.99,1);
 else content*=1-Ramp(Math.Max(Math.Abs(u),Math.Abs(t)),1,1.06);
 outc=Blend(outc,Sat(fg,v==1?1.13:1.04),content);
 if(v==1){
 outc=Tone(outc,-.055*y-.035*x+.08*Ramp(-.5*x-y,.32,.35));
 outc=Tone(outc,.13*Ramp(face,.965,1));}
 else{
 double depth=glass?.145:.068;
 double rim=1-Ramp(edge,0,depth);
 double dir=.5-.28*x-.33*y;
 double reflection=Ramp(-y-.19*x+.16*x*x, .27,.31);
 double highlight=Ramp(edge,.04,0)*(.20+.54*dir);
 if(glass){
 outc=Tone(outc,.075+reflection*.15-.045*y);
 outc=Blend(outc,Tone(baseColor,.55),.32*rim);
 outc=Tone(outc,-.31*Math.Exp(-Math.Pow((edge-.075)/.036,2)));
 outc=Tone(outc,.14*Ramp(y-.15*x,.53,.98));}
 else{
 outc=Tone(outc,.045*reflection-.028*y);
 outc=Blend(outc,Sat(key,1.35),.56*rim);}
 outc=Tone(outc,highlight+(glass?.24:.11)*rim*Math.Max(0,Math.Cos(5*x-3*y)));}}
 img.SetPixel(i,j,Color.FromArgb((int)(alpha*255),outc));}
  using(var large=Resize(img,256))using(var ms=new MemoryStream()){large.Save(ms,ImageFormat.Png);return ms.ToArray();}
 }}}}

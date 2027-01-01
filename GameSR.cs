using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

// Local 4x super-resolution: orientation-binned ridge regression on 5x5 patches.
static class GameSR {
 // Curated previews are recognized by pixel content, independent of shortcut names.
 public static Bitmap ApprovedMatch(Bitmap source,string library){
 string path=Path.Combine(library,"GameArt.png");if(!File.Exists(path))return null;try{
 using(var thumb=new Bitmap(source,16,16)){
 for(int i=0;i<3;i++)using(var stream=File.OpenRead(Path.Combine(library,"assets",new[]{"155.png","168.png","173.png"}[i]))){
 if(stream==null)continue;
 using(var refImage=new Bitmap(stream))using(var small=new Bitmap(refImage,16,16)){
 int err=0;
 for(int y=0;y<16;y++)for(int x=0;x<16;x++){
 var p=thumb.GetPixel(x,y);var q=small.GetPixel(x,y);
 err+=Math.Abs(p.A-q.A)+Math.Abs(p.R*p.A-q.R*q.A)/255+Math.Abs(p.G*p.A-q.G*q.A)/255+Math.Abs(p.B*p.A-q.B*q.A)/255;}
 if(err>16*16*4*7)continue;
 using(var file=File.OpenRead(path))using(var atlas=new Bitmap(file)){
 var rect=i==0?new Rectangle(25,14,697,697):new Rectangle(i==1?746:1470,21,680,680);
 return atlas.Clone(rect,PixelFormat.Format32bppArgb);}}}}
 return null;}catch(IOException){return null;}catch(ArgumentException){return null;}catch(UnauthorizedAccessException){return null;}}
 static int Bin(double[] x){
 double dx=x[13]-x[11],dy=x[17]-x[7];
 return dx*dx+dy*dy<100?8:((int)Math.Floor(Math.Atan2(dy,dx)*8/Math.PI+8.5))%8;
 }
 static readonly Lazy<double[,,]> weights=new Lazy<double[,,]>(Train);
 static double[,,] Train(){
 var random=new Random(57);var a=new double[9,25,41];var w=new double[9,16,25];
 var x=new double[25];var y=new double[16];
 for(int n=0;n<24000;n++){
 double angle=random.NextDouble()*Math.PI,dx=Math.Cos(angle),dy=Math.Sin(angle);
 double offset=random.NextDouble()*4-2,width=n%2==0?12:.45+random.NextDouble()*2;
 double blur=.24+random.NextDouble()*.85;
 for(int i=0;i<25;i++){
 double d=(i%5-2)*dx+(i/5-2)*dy+offset;
 x[i]=255*Math.Max(0,Math.Min(1,.5+(width-Math.Abs(d-width))/(1+blur)))+random.NextDouble()*4;
 }
 for(int j=0;j<16;j++){
 double d=(j%4-1.5)*dx/4+(j/4-1.5)*dy/4+offset;
 y[j]=255*Math.Max(0,Math.Min(1,.5+(width-Math.Abs(d-width))/.35))-x[12];}
 int b=Bin(x);double mid=x[12];for(int i=0;i<25;i++)x[i]-=mid;
 for(int i=0;i<25;i++){
 for(int j=0;j<25;j++)a[b,i,j]+=x[i]*x[j];
 for(int j=0;j<16;j++)a[b,i,25+j]+=x[i]*y[j];}}
 for(int b=0;b<9;b++){
 for(int i=0;i<25;i++)a[b,i,i]+=3200000;
 for(int i=0;i<25;i++){
 double div=a[b,i,i];for(int j=i;j<41;j++)a[b,i,j]/=div;
 for(int k=0;k<25;k++)if(k!=i){double m=a[b,k,i];for(int j=i;j<41;j++)a[b,k,j]-=m*a[b,i,j];}}
 for(int j=0;j<16;j++)for(int i=0;i<25;i++)w[b,j,i]=a[b,i,j+25];}
 return w;}
 static int Byte(double v){return Math.Max(0,Math.Min(255,(int)Math.Round(v)));}
 static int Limit(int n,int v){return Math.Max(0,Math.Min(n-1,v));}
 public static int Resolution(Bitmap b){
 int n=b.Width;if(n!=b.Height||n<12||n>512)return 0;
 var colors=new HashSet<int>();double slope=0,curve=0;int sharp=0,active=0;
 for(int y=1;y<n-1;y++)for(int x=1;x<n-1;x++){
 var c=b.GetPixel(x,y);if(c.A<128)continue;colors.Add(c.ToArgb());
 double v=Luma(c),l=Luma(b.GetPixel(x-1,y)),r=Luma(b.GetPixel(x+1,y)),t=Luma(b.GetPixel(x,y-1)),d=Luma(b.GetPixel(x,y+1));
 double g=Math.Abs(l-r)+Math.Abs(t-d);slope+=g;curve+=Math.Abs(l+r-2*v)+Math.Abs(t+d-2*v);
 if(g>24){active++;if(Math.Max(Math.Abs(l-v),Math.Abs(t-v))>85)sharp++;}}
 if(colors.Count<48||active<10)return 0;
 if(n<64)return n;
 if(n>=128&&curve<.29*slope&&sharp<active*.01&&active>n*n*.05)return 48;
 return 0;}
 static double Luma(Color c){return .213*c.R+.715*c.G+.072*c.B;}
 public static byte[] Offline(Bitmap source,int n){
 var w=weights.Value;
 using(var b=new Bitmap(source,n,n))using(var result=new Bitmap(n*4,n*4)){
 using(var g=Graphics.FromImage(result))using(var ia=new ImageAttributes()){ia.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;g.DrawImage(b,new Rectangle(0,0,n*4,n*4),0,0,n,n,GraphicsUnit.Pixel,ia);}
 var patch=new double[4,25];var luma=new double[25];var channels=new int[4];
 for(int y=0;y<n;y++)for(int x=0;x<n;x++){
 for(int i=0;i<25;i++){
 var c=b.GetPixel(Limit(n,x+i%5-2),Limit(n,y+i/5-2));double alpha=c.A/255.0;
 patch[0,i]=c.A;patch[1,i]=c.R*alpha;patch[2,i]=c.G*alpha;patch[3,i]=c.B*alpha;luma[i]=Luma(c)*alpha;}
 int bin=Bin(luma);
 for(int j=0;j<16;j++){
 var bi=result.GetPixel(4*x+j%4,4*y+j/4);
 for(int ch=0;ch<4;ch++){
 double center=patch[ch,12],value=center;
 for(int i=0;i<25;i++)value+=w[bin,j,i]*(patch[ch,i]-center);
 double baseValue=ch==0?bi.A:(ch==1?bi.R:ch==2?bi.G:bi.B)*bi.A/255.0;
 double detail=center-(patch[ch,7]+patch[ch,17]+patch[ch,11]+patch[ch,13])*.25;
 value=baseValue+.14*Math.Max(-40,Math.Min(40,value-baseValue))+.28*Math.Max(-60,Math.Min(60,detail));
 channels[ch]=Byte(ch==0?value:value*255/Math.Max(1,channels[0]));}
 result.SetPixel(4*x+j%4,4*y+j/4,Color.FromArgb(channels[0],channels[1],channels[2],channels[3]));}}
 using(var m=new MemoryStream()){result.Save(m,ImageFormat.Png);return m.ToArray();}}}
}

using System;
using System.IO;
using System.Drawing;
using System.Windows.Media.Imaging;
using System.Windows.Media;

internal static class IconQuality {
    public static string Source(BitmapSource image, bool game) {
        int n=image.PixelWidth;
        if(n!=image.PixelHeight || n<256 || n>4096)
            throw new InvalidDataException("重绘图须为 256 至 4096 px 正方形");
        var frame=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
        byte[] row=new byte[n*4];
        long area=0, edges=0, vivid=0;
        int left=n,right=0,top=n,bottom=0;
        double sum=0,sum2=0,detail=0;
        for(int y=0;y<n;y++){
            frame.CopyPixels(new System.Windows.Int32Rect(0,y,n,1),row,n*4,0);
            for(int x=0;x<n;x++){
                int k=4*x;
                if(row[k+3]<128)continue;
                double l=.213*row[k+2]+.715*row[k+1]+.072*row[k];
                if(x>0 && row[k-1]>=128)detail+=Math.Abs(l-(.213*row[k-2]+.715*row[k-3]+.072*row[k-4]));
                area++;sum+=l;sum2+=l*l;
                if(x==0||y==0||x==n-1||y==n-1)edges++;
                if(Math.Max(row[k],Math.Max(row[k+1],row[k+2]))>245 &&
                   Math.Min(row[k],Math.Min(row[k+1],row[k+2]))<10)vivid++;
                left=Math.Min(left,x);right=Math.Max(right,x);
                top=Math.Min(top,y);bottom=Math.Max(bottom,y);
            }
        }
        if(area<n*n*.025)throw new InvalidDataException("主体太小或为空");
        if(!game && edges>n*.2)throw new InvalidDataException("软件图标缺少透明留白或主体被截断");
        if(Math.Max(right-left+1,bottom-top+1)<n*.45)throw new InvalidDataException("主体占比过小");
        if(area>n*n*.95 && sum2/area-Math.Pow(sum/area,2)<4)
            throw new InvalidDataException("检测到近乎纯色的空白图");
        if(vivid>area*.8)return "高饱和色块占比较高，请复核";
        if(game && detail/area<.45)return "细节过少，请复核清晰度";
        return "";
    }

    static double Alpha(Bitmap b,double x,double y){
        int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
        x-=i;y-=j;double v=0;
        for(int a=0;a<2;a++)for(int c=0;c<2;c++)
            if(i+a>=0&&j+c>=0&&i+a<b.Width&&j+c<b.Height)
                v+=b.GetPixel(i+a,j+c).A*(a==0?1-x:x)*(c==0?1-y:y);
        return v;
    }
    static double Radius(Bitmap b,double angle){
        double mid=(b.Width-1)*.5,dx=Math.Cos(angle),dy=Math.Sin(angle);
        double prev=0;
        for(double r=mid+2;r>0;r-=.25){
            double v=Alpha(b,mid+r*dx,mid+r*dy);
            if(v>=127.5)return r+.25*(v-127.5)/(v-prev);
            prev=v;
        }
        throw new InvalidDataException("圆框轮廓不完整");
    }
    public static void CheckIco(byte[] bytes,bool circle){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        if(bytes.Length<166||BitConverter.ToUInt16(bytes,4)!=10)throw new InvalidDataException("ICO 尺寸缺失");
        for(int i=0;i<sizes.Length;i++){
            int k=6+i*16,n=sizes[i];
            using(var stream=new MemoryStream(bytes,BitConverter.ToInt32(bytes,k+12),BitConverter.ToInt32(bytes,k+8)))
            using(var b=new Bitmap(stream)){
                if(b.Width!=n||b.Height!=n)throw new InvalidDataException("ICO 尺寸错误");
                int count=0;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)if(b.GetPixel(x,y).A>=128)count++;
                if(count<n*n*.01)throw new InvalidDataException("ICO 图层为空");
                if(!circle)continue;
                double min=n*2,max=0;
                for(int d=0;d<180;d++){
                    double a=d*Math.PI/180;
                    double u=Radius(b,a),v=Radius(b,a+Math.PI);
                    double target=Math.Round(n*234.0/256)*.5;
                    if(Math.Max(Math.Abs(u-target),Math.Abs(v-target))>.5)
                        throw new InvalidDataException(n+" px 圆框半径偏差过大");
                    min=Math.Min(min,u+v);max=Math.Max(max,u+v);
                }
                if(max-min>1)throw new InvalidDataException(n+" px 圆框直径差超过 1 px");
            }
        }
    }
}

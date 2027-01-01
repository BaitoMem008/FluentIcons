using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
partial class Studio {
 static string CreativeBrief(string subject){return "为"+subject+"重新设计图标。先取意、取形、取色。理解主要用途，提炼最有辨识度的轮廓和一两个特征，把品牌色用在主体上。构思三种方向，只画最适合的一种：实物隐喻，用熟悉物件表达功能。品牌解构，让标志本身独立成形。创意融合，让品牌符号自然成为物件的一部分。优先选择缩小后好认、部件少、能与同类区分的方案。只输出一枚图标，不画方案对照或说明。采用 Windows 11 Fluent 风格，正视构图，轻盈、通透、哑光、克制。先让纯色剪影成立，再用两三块色面、折面或遮挡表现厚度。左上柔和漫射光，渐变平缓，交叠处只留窄而浅的带色接触阴影。保留品牌色的鲜明度。避免球面亮斑、亮边、厚倒角、拉丝纹和发黑的外阴影。正圆同心，结构完整。透明正方形 PNG，主体最长边约占 91%，不要通用底板和额外文字。32 px 仍能认出品牌，16 px 保留核心剪影。";}
 static string SavedArt(Item a){
 if(a.path==null)return null;
 string d=Path.Combine(data,"Redraw",Path.GetFileNameWithoutExtension(OverrideFile(a)));
 return Directory.Exists(d)?Directory.GetFiles(d,"*.ico").OrderByDescending(x=>x).FirstOrDefault():null;}
 static string Remember(Item a,string file){
 var d=Path.Combine(data,"Redraw",Path.GetFileNameWithoutExtension(OverrideFile(a)));Directory.CreateDirectory(d);
 var path=Path.Combine(d,DateTime.UtcNow.Ticks+".ico");File.Copy(file,path);return path;}

 public class Reply{public Picture[] data{get;set;}}
 public class Picture{public string b64_json{get;set;}}
 static BitmapSource ValidateArt(byte[] png){
 if(png.Length<32||BitConverter.ToUInt32(png,0)!=0x474e5089)throw new Exception("请使用 PNG 格式");
 for(int i=16;i<=20;i+=4){int n=System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(png,i));if(n<16||n>4096)throw new Exception("图像尺寸超出范围");}
 return Decode(png);}

 static void Redraw(Item a,Window owner,BitmapSource src,BitmapSource refArt){
 if(src==null)throw new Exception("无法读取应用原图");
 string name=a.name;
 var dlg=new Window{Title="Fluent Icons   /   AI 重绘",Width=846,Height=684,MinWidth=750,MinHeight=520,Background=Color("#F6F7F9"),FontFamily=win.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 if(win.IsVisible)dlg.Owner=owner;BindTheme(dlg);
 var root=new StackPanel{Margin=new Thickness(20)};dlg.Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 root.Children.Add(Label(name+"   /   AI 重绘",23));
 var hint=Label("左侧为原图，中间为图库候选，右侧为重绘预览。确认后才加入待应用。",13,"#536574");hint.Margin=new Thickness(0,4,0,12);root.Children.Add(hint);
 var gridAI=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};root.Children.Add(gridAI);
 var pics=new Image[6];var backgrounds=new Border[3];
 for(int i=0;i<3;i++){var box=new StackPanel();var cap=Label(new[]{"原始图标","图库重绘稿","AI 重绘"}[i],15);cap.TextAlignment=TextAlignment.Center;box.Children.Add(cap);
 for(int j=0;j<2;j++){int n=j==0?124:32;var img=new Image{Width=n,Height=n,Margin=new Thickness(3),Stretch=Stretch.Uniform,Source=i==0?src:i==1?refArt:null};RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);pics[i*2+j]=img;box.Children.Add(img);}
 backgrounds[i]=new Border{Child=box,Padding=new Thickness(6),Background=Color("card"),Margin=new Thickness(4),CornerRadius=new CornerRadius(10)};gridAI.Children.Add(backgrounds[i]);}
 var row=new WrapPanel{Margin=new Thickness(0,10,0,8)};root.Children.Add(row);
 var note=Label(api.Model,13);row.Children.Add(Btn("AI 接口",()=>{ApiSettings(dlg);note.Text=api.Model;}));row.Children.Add(note); var prompt=new TextBox{Text=a.game?"高清修复这张游戏图标。保持原画构图、人物表情、发型、颜色和字形，恢复流畅线条与清晰轮廓。保留原有透明区域。不要加边框、文字或水印。":CreativeBrief(name),TextWrapping=TextWrapping.Wrap,Height=74,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,8,0,6),Padding=new Thickness(6)};root.Children.Add(prompt);
 var options=new WrapPanel();root.Children.Add(options);
 var reference=Choice("同时提供图库稿作参考",false);reference.IsEnabled=refArt!=null;options.Children.Add(reference);
 bool light=false;options.Children.Add(Btn("切换预览底色",()=>{light=!light;foreach(var b in backgrounds){b.Background=light?Brushes.White:Brushes.Black;((TextBlock)((StackPanel)b.Child).Children[0]).Foreground=light?Brushes.Black:Brushes.White;}}));
 foreach(var input in new Control[]{prompt}){input.Background=Color("card");input.Foreground=Color("#202020");input.BorderBrush=Color("#536574");}var message=Label("",13,"#536574");message.TextWrapping=TextWrapping.Wrap;message.Margin=new Thickness(0,8,0,10);root.Children.Add(message);
 var actions=new WrapPanel();root.Children.Add(actions);
 string candidate=null;CancellationTokenSource running=null;
 var use=Btn("选用重绘稿",()=>{a.next=Remember(a,candidate);if(a.game)QueueGame(a,false);a.selected=true;a.reason="AI 重绘";dlg.Close();owner.Close();},true);
 var save=Btn("导出 ICO",()=>{var f=new Microsoft.Win32.SaveFileDialog{Filter="多尺寸 ICO|*.ico",FileName=name+"-Fluent.ico"};if(f.ShowDialog(dlg)==true)File.Copy(candidate,f.FileName,true);});
 save.IsEnabled=use.IsEnabled=false;
 Action<byte[]> show=bytes=>{var img=ValidateArt(bytes);string file;if(a.game){using(var m=new MemoryStream(PngData(src)))using(var original=new System.Drawing.Bitmap(m))using(var r=new MemoryStream(bytes))using(var edited=new System.Drawing.Bitmap(r)){byte[] preview;file=SaveGame(Render.ExportGame(edited,Render.Choose(original),out preview));}}else file=EncodeIcon(img);var big=Bitmap(file,256);if(big==null)throw new Exception("图标编码失败");candidate=file;pics[4].Source=big;pics[5].Source=Bitmap(file,32);save.IsEnabled=use.IsEnabled=true;message.Text="已生成 10 种尺寸   ·   16 至 256 px";};
 message.Text="等待生成或导入";
 var import=Btn("导入 PNG",()=>{var f=new Microsoft.Win32.OpenFileDialog{Filter="PNG|*.png"};if(f.ShowDialog(dlg)==true)show(File.ReadAllBytes(f.FileName));});
 var run=Btn("开始重绘",()=>{},true);actions.Children.Add(run);actions.Children.Add(import);actions.Children.Add(save);actions.Children.Add(use);
 run.Click+=async(o,e)=>{
 if(running!=null){running.Cancel();return;}
 var cfg=api;bool cloud=cfg.Kind!=0;
 if(cloud&&MessageBox.Show(dlg,"将提示词和"+(reference.IsChecked==true?"两张图":"原图")+"发给 "+cfg.BaseUrl()+" 生成一次，可能产生费用。继续？","云端重绘",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
 running=new CancellationTokenSource();run.Content="取消请求";import.IsEnabled=use.IsEnabled=save.IsEnabled=row.IsEnabled=prompt.IsEnabled=reference.IsEnabled=false;message.Text="正在重绘，请稍候…";
 try{
 bool extra=reference.IsChecked==true;var result=await SendEdit(cfg,prompt.Text+(extra?" 第一张为原图，第二张仅参考造型与光影。":""),PngData(src),extra?PngData(refArt):null,running.Token);
 if(dlg.IsVisible&&!running.IsCancellationRequested)show(result);}
 catch(Exception ex){message.Text=(ex is OperationCanceledException?"已取消或超时":ex.Message)+(candidate!=null?" · 仍显示上一稿":"");}
 finally{running.Dispose();running=null;run.Content="开始重绘";row.IsEnabled=prompt.IsEnabled=import.IsEnabled=true;reference.IsEnabled=refArt!=null;save.IsEnabled=use.IsEnabled=candidate!=null;}};
 dlg.Closed+=(o,e)=>{if(running!=null)running.Cancel();};
 dlg.ShowDialog();}
}




partial class Studio {
 public class GameResult { public byte[] Icon,Preview; public string Label,Mode; }
 static string GameOption(string key){return (Environment.GetEnvironmentVariable("FLUENT_GAME_"+key)??"").Trim();}
 static readonly System.Threading.SemaphoreSlim gameLock=new System.Threading.SemaphoreSlim(1);
 static bool SimilarGame(System.Drawing.Bitmap a,System.Drawing.Bitmap b,string mode){
 if(b.Width!=b.Height||b.Width<256||b.Width>4096)return false;
 using(var l=new System.Drawing.Bitmap(a,12,12))using(var r=new System.Drawing.Bitmap(b,12,12)){
 int diff=0,visible=0;
 for(int x=0;x<12;x++)for(int y=0;y<12;y++){
 var p=l.GetPixel(x,y);var q=r.GetPixel(x,y);if(q.A>128)visible++;
 diff+=Math.Abs(p.A-q.A)+Math.Abs(p.R*p.A-q.R*q.A)/255+Math.Abs(p.G*p.A-q.G*q.A)/255+Math.Abs(p.B*p.A-q.B*q.A)/255;}
 return visible>6&&diff<144*172&&(mode!="free"||visible<134);}}
 public static async Task<GameResult> RestoreGame(byte[] source,CancellationToken token){
 await gameLock.WaitAsync(token).ConfigureAwait(false);
 try{
 using(var stream=new MemoryStream(source))using(var b=new System.Drawing.Bitmap(stream)){
 var result=new GameResult();string mode=Render.Choose(b);result.Mode=mode;result.Label=GameLabel(mode);
 using(var art=GameSR.ApprovedMatch(b))if(art!=null){result.Icon=Render.ExportGame(art,"original",out result.Preview);result.Label+=" · AI 重绘（本地高清稿）";return result;}
 int n=GameSR.Resolution(b);byte[] restored=null;
 if(n>0){
 var cfg=api;string host=cfg.Url,model=cfg.Model;
 string failure="";
 if(cfg.Auto&&host!=""&&model!=""){
 try{
 string key;using(var sha=System.Security.Cryptography.SHA256.Create())key=BitConverter.ToString(sha.ComputeHash(source.Concat(System.Text.Encoding.UTF8.GetBytes("|sr1|"+host+"|"+model)).ToArray())).Replace("-","");
 var dir=Path.Combine(data,"GameSR");Directory.CreateDirectory(dir);var file=Path.Combine(dir,key+".png");
 bool cached=File.Exists(file);
 var candidate=cached?File.ReadAllBytes(file):await SendEdit(cfg,
 "Restore one low resolution game icon to a crisp high resolution square PNG. Preserve the exact composition, crop, lettering, expression, hairstyle, palette, art style and geometry. No additional text or ornament. "+(mode=="free"?"Preserve transparent silhouette.":mode=="original"?"Keep the existing frame.":"Fill the entire square edge to edge, no corners or added frame."),source,null,token).ConfigureAwait(false);
 try{
 ValidateArt(candidate);
 using(var m=new MemoryStream(candidate))using(var image=new System.Drawing.Bitmap(m))
 if(!SimilarGame(b,image,mode))throw new Exception("构图不符");
 }catch{if(cached)File.Delete(file);throw;}
 if(!cached)File.WriteAllBytes(file,candidate);
 restored=candidate;result.Label+=" · AI 重绘"+(cached?"（缓存）":"");
 }catch(Exception ex){token.ThrowIfCancellationRequested();failure=ex.Message.StartsWith("HTTP ")?ex.Message.Split(' ')[1]:"不可用或构图偏差";}}
 if(restored==null){result.Label+=" · 待重绘";
 try{restored=GameSR.Offline(b,n);result.Label+=" · 离线超分 4×";}catch{result.Label+=" · 原图回退";}
 if(failure!="")result.Label+="（重绘"+failure+"）";}}
 token.ThrowIfCancellationRequested();
 if(restored==null)result.Icon=Render.ExportGame(b,mode,out result.Preview);
 else using(var ms=new MemoryStream(restored))using(var img=new System.Drawing.Bitmap(ms))result.Icon=Render.ExportGame(img,mode,out result.Preview);
 return result;}
 }finally{gameLock.Release();}}
}

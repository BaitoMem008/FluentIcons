using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Imaging;
partial class Studio {
 static string OverrideFile(Item a){return Path.Combine(data,"Types",BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes(a.path)))+".txt");}
 static void SetGame(Item a,bool game){Directory.CreateDirectory(Path.Combine(data,"Types"));File.WriteAllText(OverrideFile(a),game?"game":"app");a.game=game;a.selected=false;a.manual=false;a.next=game?null:Artwork(a);}
 static bool Game(Item a){
 var file=OverrideFile(a);if(File.Exists(file))return File.ReadAllText(file)=="game";
 if(new[]{"GTA V","GTA IV","ELDEN RING","PUBG","MiSide","Forza Horizon 6","Final Fantasy XV","Red Dead Redemption 2","STEINS;GATE","Escape from Duckov","Higurashi Ch.1"}.Contains(a.name,StringComparer.OrdinalIgnoreCase))return true;
 dynamic link=shell.CreateShortcut(a.path);try{
 string path=link.TargetPath??"",args=link.Arguments??"";
 return path.ToLowerInvariant().Contains(@"\steamapps\common\")||path.ToLowerInvariant().Contains(@"\xboxgames\")||args.IndexOf("steam://rungameid/",StringComparison.OrdinalIgnoreCase)>=0||args.IndexOf("-applaunch ",StringComparison.OrdinalIgnoreCase)>=0;
 }finally{System.Runtime.InteropServices.Marshal.ReleaseComObject(link);}}
 static string Artwork(Item a){var saved=SavedArt(a);if(saved!=null)return saved;
 return Match(a);}
 static string GameLabel(string mode){return mode=="original"?"保留原框":mode=="free"?"保留异形":mode=="c"?"细边圆形":"细边方形";}
 static string SaveGame(byte[] ico){var dest=Path.Combine(data,Guid.NewGuid()+".ico");File.WriteAllBytes(dest,ico);return dest;}
 static void ExportArt(IEnumerable<Item> batch){
 using(var dialog=new System.Windows.Forms.FolderBrowserDialog{Description="选择重绘素材保存位置"}){
 if(dialog.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
 var dir=Path.Combine(dialog.SelectedPath,"Fluent-Redraw-"+Guid.NewGuid().ToString("N").Substring(0,6));Directory.CreateDirectory(dir);
 int count=0;var names=new List<string>();
 foreach(var a in batch){if(a.game)continue;var src=Bitmap(Original(a),256);if(src==null)continue;
 string id=(++count).ToString("D3");File.WriteAllBytes(Path.Combine(dir,id+".png"),PngData(src));names.Add(id+"  "+a.name);}
 File.WriteAllLines(Path.Combine(dir,"重绘要求.txt"),new[]{"按编号逐款处理，每款独立输出一个文件。",CreativeBrief("当前编号对应的软件"),""}.Concat(names));
 MessageBox.Show("已导出 "+count+" 份素材和重绘要求。完成后从应用卡片导入 PNG 或 ICO。\n"+dir);}}
 static System.Threading.CancellationTokenSource gameRun;
 static async void Suggest(){
 if(gameRun!=null){gameRun.Cancel();return;}
 var run=gameRun=new System.Threading.CancellationTokenSource();int n=0,sr=0,fail=0,pending=0;
 try{
 var items=Visible().Where(x=>x.game&&x.next==null&&!Custom(x)).ToList();
 foreach(var a in items){
 if(run.IsCancellationRequested)break;
 status.Text="游戏取景与超分 · "+a.name+"（再次点击游戏预览可停止）";
 try{
 var src=Bitmap(Original(a),256);if(src==null){fail++;continue;}var bytes=PngData(src);
 var g=await System.Threading.Tasks.Task.Run(()=>RestoreGame(bytes,run.Token));
 if(run.IsCancellationRequested||!a.game||a.next!=null||Custom(a))continue;
 QueueGame(a,g.Label.Contains("待重绘"));if(a.queued){pending++;a.reason=g.Label;continue;}a.next=SaveGame(g.Icon);a.reason="游戏 · "+g.Label;n++;if(g.Label.Contains("超分")||g.Label.Contains("AI 重绘"))sr++;
 }catch(OperationCanceledException){break;}catch{fail++;}}
 Draw();status.Text=(run.IsCancellationRequested?"已停止 · ":"")+"游戏建议 "+n+" · 超分或重绘 "+sr+" · 待重绘 "+pending+" · 跳过 "+fail;
 }finally{gameRun=null;run.Dispose();}}
 static void QueueGame(Item a,bool queued){a.queued=queued;string f=OverrideFile(a)+".pending";if(queued){Directory.CreateDirectory(Path.GetDirectoryName(f));File.WriteAllText(f,"pending");}else if(File.Exists(f))File.Delete(f);}
 static async System.Threading.Tasks.Task StudioPreview(Item a,Window picker){
 var src=Bitmap(Original(a),256)??Bitmap(a.icon,256);
 string mode=null;byte[] ico=null,preview=null;
 if(a.game&&src!=null){
 var bytes=PngData(src);var run=new System.Threading.CancellationTokenSource();
 EventHandler stop=(o,e)=>run.Cancel();picker.Closed+=stop;picker.IsEnabled=false;
 var titleBefore=picker.Title;picker.Title="正在检查清晰度并生成游戏预览…";
 try{var g=await System.Threading.Tasks.Task.Run(()=>RestoreGame(bytes,run.Token));if(run.IsCancellationRequested)return;ico=g.Icon;preview=g.Preview;mode=g.Label;QueueGame(a,mode.Contains("待重绘"));}
 catch(OperationCanceledException){return;}catch(Exception ex){status.Text=ex.Message;return;}
 finally{picker.Closed-=stop;picker.IsEnabled=true;picker.Title=titleBefore;run.Dispose();}}
 var after=a.game?(preview==null?null:Decode(preview)):Bitmap(a.next??Artwork(a),256);
 var dlg=new Window{Owner=picker,Title=a.name,Width=740,Height=460,FontFamily=win.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Color("#F6F7F9")};BindTheme(dlg);
 var root=new StackPanel{Margin=new Thickness(20)};dlg.Content=root;
 root.Children.Add(Label(a.name,22));root.Children.Add(Label(a.game?"游戏 · 自动取景，低清图标自动超分":"软件 · 优先使用重绘稿，可导入 PNG 或 ICO",14,"#536574"));
 var pair=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,18,0,14)};root.Children.Add(pair);
 for(int i=0;i<2;i++){var img=i==0?src:after;var stack=new StackPanel{Margin=new Thickness(10)};
 if(img!=null)stack.Children.Add(new Image{Source=img,Height=142,Width=142,Stretch=Stretch.Uniform});else stack.Children.Add(new Border{Height=142,Child=Label(i==0?"原图不可用":"尚无重绘稿",16)});
 var title=Label(i==0?"原图":a.game?mode==null?"无原图":mode:after==null?"待重绘":"重绘候选",14);title.TextAlignment=TextAlignment.Center;title.Margin=new Thickness(0,10,0,0);stack.Children.Add(title);
 pair.Children.Add(new Border{Background=Color("card"),CornerRadius=new CornerRadius(10),Margin=new Thickness(4),Child=stack});}
 var foot=new WrapPanel();root.Children.Add(foot);bool pick=false;if(a.game&&ico!=null&&!mode.Contains("待重绘"))foot.Children.Add(Btn("贡献图标",()=>Contribute(dlg,a.name,ico)));
 if(a.game&&mode!=null&&mode.Contains("待重绘"))foot.Children.Add(Btn("AI 重绘",()=>Redraw(a,dlg,src,after),true));if(after!=null)foot.Children.Add(Btn(a.game&&mode!=null&&mode.Contains("待重绘")?"仍选离线稿":"选择此款",()=>{a.next=a.game?SaveGame(ico):EncodeIcon(after);if(a.game)QueueGame(a,false);a.selected=true;a.manual=true;dlg.Close();},true));
 if(!a.game){foot.Children.Add(Btn("AI 重绘",()=>Redraw(a,dlg,src,after),true));foot.Children.Add(Btn("图库与导入",()=>{pick=true;dlg.Close();},after==null));foot.Children.Add(Btn("导出重绘素材",()=>ExportArt(new[]{a})));}
 foot.Children.Add(Btn(a.game?"改为软件":"改为游戏",()=>{SetGame(a,!a.game);dlg.Close();}));
 if(a.next!=null)foot.Children.Add(Btn("取消建议",()=>{a.selected=false;a.manual=false;a.next=null;dlg.Close();}));
 dlg.ShowDialog();if(pick)Pick(a);}
 static void Gallery(){
 var dlg=new Window{Owner=win.IsVisible?win:null,Title="Fluent Icons · 重绘图标库",Width=Math.Min(960,SystemParameters.WorkArea.Width),Height=Math.Min(740,SystemParameters.WorkArea.Height),FontFamily=win.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Color("#F6F7F9")};BindTheme(dlg);
 var root=new DockPanel{Margin=new Thickness(20)};dlg.Content=root;
 var top=new DockPanel{Margin=new Thickness(0,0,0,16)};DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
 var q=new TextBox{Width=235};var search=SearchBox(q,"搜索图标");DockPanel.SetDock(search,Dock.Right);top.Children.Add(search);
 var title=Label("",21);top.Children.Add(title);var panel=new WrapPanel();var scroll=Scroller(panel);root.Children.Add(scroll);
 Action draw=()=>{panel.Children.Clear();scroll.ScrollToTop();foreach(var f in files.OrderBy(p=>Path.GetFileName(p))){
 string name=Path.GetFileNameWithoutExtension(f);if(name.IndexOf(q.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
 var box=new StackPanel{VerticalAlignment=VerticalAlignment.Center};box.Children.Add(Pic(f,62));var text=Label(name,13);text.TextAlignment=TextAlignment.Center;text.Margin=new Thickness(5,10,5,0);box.Children.Add(text);
 panel.Children.Add(new Border{Width=138,Height=116,Background=Color("card"),CornerRadius=new CornerRadius(9),Margin=new Thickness(4),Child=box,ToolTip=name});}
 title.Text="重绘图标库  /  "+panel.Children.Count;};q.TextChanged+=(o,e)=>draw();draw();
 if(!win.IsVisible){Shot(dlg,"work/gallery.png");return;}dlg.ShowDialog();}
}

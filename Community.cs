using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Text.RegularExpressions;

partial class Studio {
    const string Upstream="ChristmasFox/FluentIcons";
    const string Repo="repos/"+Upstream+"/";
    static string OnlineDir {get{return Path.Combine(data,"Online");}}
    internal class GitInfo {
        public string sha,login,full_name,html_url,path,type,mode;
        public int size;
        public bool truncated;
        public GitInfo[] tree;
        public GitInfo parent,source;
        public override string ToString(){return Path.GetFileNameWithoutExtension(path);}
    }
    static HttpClient GitClient(string token){
        var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false});
        http.DefaultRequestHeaders.UserAgent.ParseAdd("FluentIcons/0.9.5");
        if(token!="")http.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        http.Timeout=TimeSpan.FromSeconds(40);
        http.MaxResponseContentBufferSize=8388608;
        return http;
    }
    static async Task<GitInfo> Git(HttpClient http,string route,string verb="GET",object body=null){
        var json=new JavaScriptSerializer{MaxJsonLength=8388608};
        using(var req=new HttpRequestMessage(new HttpMethod(verb),"https://api.github.com/"+route)){
            if(body!=null)req.Content=new StringContent(json.Serialize(body),Encoding.UTF8,"application/json");
            using(var res=await http.SendAsync(req)){
                if(!res.IsSuccessStatusCode){
                    int code=(int)res.StatusCode;
                    if(code==404&&verb=="GET")return null;
                    throw new Exception("GitHub HTTP "+code+" · "+(code==422?"检查是否已有相同图标或分支":code==403?"请检查授权范围或请求频率限制":"请检查连接和 GitHub 授权"));
                }
                return json.Deserialize<GitInfo>(await res.Content.ReadAsStringAsync());
            }
        }
    }
    internal static bool SafeIconName(string name){
        return !String.IsNullOrWhiteSpace(name)&&name.Length<=120&&name==name.Trim()
            &&name.IndexOfAny(Path.GetInvalidFileNameChars())<0&&!name.StartsWith(".")&&!name.EndsWith(".")
            &&!Regex.IsMatch(name,@"^(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³])(\.|$)",RegexOptions.IgnoreCase)
            &&!Regex.IsMatch(name,@"[\p{Cc}\p{Cf}]");
    }
    internal static async Task<GitInfo[]> Catalog(HttpClient http){
        var root=await Git(http,Repo+"git/trees/main?recursive=1");
        if(root==null||root.truncated||root.tree==null)throw new Exception("图库索引不完整");
        return root.tree.Where(e=>e.type=="blob"&&e.mode=="100644"&&e.path.StartsWith("Icons/",StringComparison.Ordinal)
            &&e.path.Length>10&&e.path.EndsWith(".ico",StringComparison.OrdinalIgnoreCase)&&e.size>166&&e.size<=1048576
            &&SafeIconName(e.path.Substring(6,e.path.Length-10))).ToArray();
    }
    internal static async Task<byte[]> FetchIcon(HttpClient http,GitInfo entry){
        if(!Regex.IsMatch(entry.sha,"^[a-f0-9]{40}$"))throw new InvalidDataException();
        using(var req=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/"+Repo+"git/blobs/"+entry.sha)){
            req.Headers.Accept.ParseAdd("application/vnd.github.raw+json");
            using(var res=await http.SendAsync(req)){
                res.EnsureSuccessStatusCode();
                var bytes=await res.Content.ReadAsByteArrayAsync();
                if(bytes.Length!=entry.size)throw new InvalidDataException("文件大小异常");
                IconQuality.CheckIco(bytes,false);
                return bytes;
            }
        }
    }
    static void OnlineGallery(){
        var dlg=new Window{Owner=win,Title="GitHub 在线图库",Width=590,Height=610,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=win.FontFamily,Background=Color("#F6F7F9")};
        BindTheme(dlg);
        var root=new DockPanel{Margin=new Thickness(20)};dlg.Content=root;
        var query=new TextBox{Padding=new Thickness(8),Margin=new Thickness(0,8,0,12),FontSize=15};
        var message=Label("正在读取 "+Upstream+" / main …",13);message.TextWrapping=TextWrapping.Wrap;
        var list=new ListBox{FontSize=15};var picture=new Image{Width=150,Height=150,Margin=new Thickness(8,32,8,20)};
        var side=new StackPanel{Width=196};side.Children.Add(picture);
        var download=Btn("下载到本机",()=>{},true);side.Children.Add(download);download.IsEnabled=false;
        var hint=Label("下载后加入本机匹配，已有本地图标优先。",13);hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(12);side.Children.Add(hint);
        DockPanel.SetDock(query,Dock.Top);root.Children.Add(query);DockPanel.SetDock(message,Dock.Bottom);root.Children.Add(message);
        DockPanel.SetDock(side,Dock.Right);root.Children.Add(side);root.Children.Add(list);
        GitInfo[] entries=new GitInfo[0];byte[] ready=null;bool changed=false;
        using(var http=GitClient("")){
            Action filterList=()=>{var matches=entries.Where(x=>x.ToString().IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                list.ItemsSource=matches;message.Text=matches.Length+" 个结果 · 选择图标查看预览";};
            query.TextChanged+=(o,e)=>filterList();
            var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
            list.SelectionChanged+=(o,e)=>{delay.Stop();ready=null;download.IsEnabled=false;picture.Source=null;if(list.SelectedItem!=null)delay.Start();};
            dlg.Closed+=(o,e)=>delay.Stop();
            delay.Tick+=async(o,e)=>{
                delay.Stop();var selected=list.SelectedItem as GitInfo;ready=null;download.IsEnabled=false;picture.Source=null;
                if(selected==null)return;
                try{
                    message.Text="读取 "+selected;
                    var bytes=await FetchIcon(http,selected);if(list.SelectedItem!=selected)return;
                    using(var ms=new MemoryStream(bytes))picture.Source=System.Windows.Media.Imaging.BitmapDecoder.Create(ms,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.Last();ready=bytes;download.IsEnabled=true;message.Text=selected+" · 已检查十档尺寸";
                }catch(Exception ex){if(list.SelectedItem==selected)message.Text=ex.Message;}
            };
            download.Click+=(o,e)=>{
                var entry=list.SelectedItem as GitInfo;if(ready==null||entry==null)return;
                try{
                    string dir=Path.Combine(OnlineDir,entry.sha);Directory.CreateDirectory(dir);
                    string path=Path.Combine(dir,entry+".ico");
                    if(!File.Exists(path)){string temp=path+"."+Guid.NewGuid()+".tmp";File.WriteAllBytes(temp,ready);File.Move(temp,path);}
                    Directory.SetLastWriteTimeUtc(dir,DateTime.UtcNow);
                    changed=true;message.Text="已下载 "+entry+"，关闭窗口后刷新匹配";download.IsEnabled=false;
                }catch(Exception ex){message.Text=ex.Message;}
            };
            dlg.Loaded+=async(o,e)=>{try{entries=await Catalog(http);filterList();query.Focus();}catch(Exception ex){message.Text=ex.Message;}};
            dlg.ShowDialog();
        }
        if(changed){Library();PrepareMatches();foreach(var item in items.Where(x=>!x.game&&!Custom(x)&&x.next==null))item.next=Artwork(item);Draw();}
    }

    internal static async Task<string> SubmitIcon(HttpClient http,string name,byte[] bytes){
        if(!SafeIconName(name)||name.Length>80||name.EndsWith(".ico",StringComparison.OrdinalIgnoreCase))throw new Exception("请填写合法应用名，不带扩展名");
        if(bytes.Length>1048576)throw new Exception("图标超过 1 MB");
        IconQuality.CheckIco(bytes,false);
        var me=await Git(http,"user");
        if(me==null||!Regex.IsMatch(me.login,"^[A-Za-z0-9-]+$"))throw new Exception("GitHub 登录失败");
        var head=await Git(http,Repo+"commits/main");
        var catalog=await Catalog(http);
        if(catalog.Any(x=>x.ToString().Equals(name,StringComparison.OrdinalIgnoreCase)))throw new Exception("正式图库已有同名图标。替换定稿需要单独提交。");
        string target="repos/"+me.login+"/FluentIcons";
        if(!me.login.Equals("ChristmasFox",StringComparison.OrdinalIgnoreCase)){
            var fork=await Git(http,target);
            if(fork==null){
                await Git(http,Repo+"forks","POST",new{default_branch_only=true});
                for(int i=0;i<10&&fork==null;i++){await Task.Delay(1500);fork=await Git(http,target);}
            }
            if(fork==null||fork.source==null||!Upstream.Equals(fork.source.full_name,StringComparison.OrdinalIgnoreCase))
                throw new Exception("请确认个人 Fork 已就绪且属于 "+Upstream);
        }
        string branch="icon/"+Guid.NewGuid().ToString("N");
        await Git(http,target+"/git/refs","POST",new{@ref="refs/heads/"+branch,sha=head.sha});
        string title="Add icon: "+name;
        await Git(http,target+"/contents/Icons/"+Uri.EscapeDataString(name)+".ico","PUT",new{message=title,branch=branch,content=Convert.ToBase64String(bytes)});
        var pr=await Git(http,Repo+"pulls","POST",new{title=title,head=me.login+":"+branch,@base="main",body="Fluent Icons 0.9.5 · 单枚图标贡献。请审核来源、品牌辨识度、圆度和深浅背景下的显示效果。"});
        return pr.html_url;
    }
    static void Contribute(Window owner,string initial,byte[] bytes){
        var dlg=new Window{Owner=owner,Title="贡献到 GitHub",Width=550,Height=535,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=owner.FontFamily,Background=Color("#F6F7F9")};BindTheme(dlg);
        var p=new StackPanel{Margin=new Thickness(22)};dlg.Content=p;
        var name=new TextBox{Text=initial,Padding=new Thickness(6)};
        var key=new PasswordBox{Padding=new Thickness(6)};
        var note=Label("公开提交至 "+Upstream+"。将创建个人 Fork、分支和 PR。仅提交下列名称和 ICO，不含路径或 AI 密钥。GitHub 令牌仅本次使用。",14);note.TextWrapping=TextWrapping.Wrap;p.Children.Add(note);
        using(var ms=new MemoryStream(bytes))p.Children.Add(new Image{Width=96,Height=96,Margin=new Thickness(8),Source=System.Windows.Media.Imaging.BitmapDecoder.Create(ms,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.Last()});
        p.Children.Add(Label("公开图标名称",13));p.Children.Add(name);p.Children.Add(Label("GitHub Token · 需有创建 Fork、分支及 PR 的权限",13));p.Children.Add(key);
        var consent=Choice("我确认有权公开分享该图标",false);consent.Margin=new Thickness(0,10,0,10);p.Children.Add(consent);
        var submit=Btn("公开提交 PR",()=>{},true);p.Children.Add(submit);
        var result=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,0)};p.Children.Add(result);
        bool working=false;dlg.Closing+=(o,e)=>{if(working)e.Cancel=true;};
        submit.Click+=async(o,e)=>{
            if(consent.IsChecked!=true||key.Password.Trim()==""){result.Text="请确认分享权限并填写 GitHub 令牌";return;}
            working=true;submit.IsEnabled=name.IsEnabled=key.IsEnabled=false;result.Text="正在提交，请勿重复操作…";
            try{using(var http=GitClient(key.Password.Trim())){key.Clear();result.Text=await SubmitIcon(http,name.Text.Trim(),bytes);}}
            catch(Exception ex){result.Text=ex is FormatException?"请检查 GitHub 令牌格式":ex.Message;submit.IsEnabled=true;}
            finally{working=false;name.IsEnabled=key.IsEnabled=true;key.Clear();}
        };
        dlg.ShowDialog();key.Clear();
    }
}

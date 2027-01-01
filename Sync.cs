using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
partial class Studio {
 class Location {
 public string path,area,target,args,old;
 public string Key {get{return target.ToUpperInvariant()+"\n"+args;}}
 public bool marked;
 public CheckBox check;
 }
 static Location Link(string path,string area){
 if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return null;
 if(SpecialLink(path))return ShellRead(path,area);
 dynamic l=shell.CreateShortcut(path);
 try{string t=l.TargetPath??"",args=l.Arguments??"";
 if(!t.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!Path.IsPathRooted(t)||t.StartsWith(@"\\")||(!File.Exists(t)&&!Same(t,@"C:\Program Files (x86)\Qingfeng\HeyboxApp\HeyboxApp.exe")))return null;
 string stem=Path.GetFileNameWithoutExtension(t).ToLowerInvariant();
 if(stem=="explorer"&&args.Length>0&&args.Trim('"').EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(args.Trim('"'))){t=args.Trim('"');args="";stem=Path.GetFileNameWithoutExtension(t).ToLowerInvariant();}
 if(new[]{"cmd","explorer","rundll32","powershell","pwsh","msiexec","wscript","cscript","uninstall","setup","uninst","javaw","python","pythonw","update"}.Contains(stem)||stem.StartsWith("unins"))return null;
 return new Location{path=path,area=area,target=t,args=args,old=(string)l.IconLocation??""};
 }finally{Marshal.ReleaseComObject(l);}}
 static string[] areas={"当前目录","桌面","开始菜单","任务栏","公共桌面","公共开始菜单"};
 static string[] Roots(){return new[]{folder,desk,Environment.GetFolderPath(Environment.SpecialFolder.Programs),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"),Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)};}
 static IEnumerable<string> Walk(string dir,bool nested){
 string[] files,subs;try{if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)yield break;files=Directory.GetFiles(dir,"*.lnk");subs=nested?Directory.GetDirectories(dir):new string[0];}catch{yield break;}
 foreach(string file in files)yield return file;
 foreach(string sub in subs)foreach(string file in Walk(sub,true))yield return file;}
 static List<Location> Locations(string[] roots){
 var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var list=new List<Location>();
 foreach(int i in new[]{1,2,3,4,5,0})foreach(var path in Walk(roots[i],i==2||i==5)){
 if(!seen.Add(path))continue;try{var l=Link(path,areas[i]);if(l!=null)list.Add(l);}catch{}}
 return list;}
 static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 static string Existing(Location l){
 int p=l.old.LastIndexOf(',');if(p<1||l.old.Substring(p+1).Trim()!="0")return null;
 var file=Environment.ExpandEnvironmentVariables(l.old.Substring(0,p).Trim('"'));
 return file.EndsWith(".ico",StringComparison.OrdinalIgnoreCase)&&File.Exists(file)?file:null;}
 static void SaveSync(XElement x,string path){
 string tmp=path+"."+Guid.NewGuid()+".tmp";x.Save(tmp);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
 static int SyncBatch(List<Tuple<Location,string>> todo,bool refresh,bool auto,List<string> errors){
 if(todo.Count==0)return 0;
 string dir=Path.Combine(data,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-sync");Directory.CreateDirectory(dir);
 var log=new XElement("sync");var xml=Rules();int n=0;
 if(!auto)n+=PublicSync(todo.Where(t=>PublicPath(t.Item1.path)).ToList(),dir,log,refresh,errors);foreach(var pair in todo.Where(t=>!PublicPath(t.Item1.path))){
 var a=pair.Item1;string icon=pair.Item2;string value=icon+",0";
 try{
 if(!File.Exists(icon)||Bitmap(icon,128)==null)throw new Exception("图标不可用");
 var current=Link(a.path,a.area);if(current==null||current.Key!=a.Key||current.old!=a.old)throw new Exception("快捷方式已变化，需重新扫描");
 if(Same(value,a.old))continue;
 string copy=log.Elements().Count().ToString("D4")+".lnk";File.Copy(a.path,Path.Combine(dir,copy));
 var oldRules=xml.Elements().Where(x=>Same((string)x.Attribute("path"),a.path)).ToArray();
 var e=new XElement("item",new XAttribute("path",a.path),new XAttribute("old",a.old),new XAttribute("new",value),new XAttribute("target",a.target),new XAttribute("args",a.args),new XAttribute("backup",copy),new XElement("previous",oldRules));
 log.Add(e);SaveSync(log,dir+"/log.xml");
 Write(a.path,a.old,value,null,refresh);
 e.SetAttributeValue("ok",1);n++;SaveSync(log,dir+"/log.xml");
 if(!auto){foreach(var r in oldRules)r.Remove();xml.Add(new XElement("rule",new XAttribute("sync",1),new XAttribute("name",Path.GetFileNameWithoutExtension(a.path)),new XAttribute("path",a.path),new XAttribute("target",a.target),new XAttribute("args",a.args),new XAttribute("file",icon)));SaveSync(xml,rules);}
 }catch(Exception ex){errors.Add(a.area+" · "+Path.GetFileName(a.path)+"  "+ex.Message);}}
 if(n==0&&File.Exists(dir+"/log.xml"))File.Move(dir+"/log.xml",dir+"/log.xml.failed");
 if(refresh&&n>0)NotifyIcons();return n;}
 static void UndoSync(string f,XElement log,XElement xml){
 int n=0;var errors=new List<string>();
 var active=log.Elements().Where(x=>x.Attribute("ok")!=null&&x.Attribute("restored")==null).ToList();
 var pub=active.Where(x=>x.Attribute("src")!=null).ToList();
 try{RequestPublic(pub,true,true);}catch(Exception ex){errors.Add(ex.Message);}
 foreach(var e in active){
 string path=(string)e.Attribute("path");
 try{var l=Link(path,"");if(e.Attribute("src")!=null){if(l==null||l.old!=(string)e.Attribute("old")||l.target!=(string)e.Attribute("target")||l.args!=(string)e.Attribute("args"))throw new Exception("未恢复，已跳过");e.SetAttributeValue("restored",1);SaveSync(log,f);n++;continue;}if(l==null||!Same(l.target,(string)e.Attribute("target"))||l.args!=(string)e.Attribute("args")||l.old!=(string)e.Attribute("new"))throw new Exception("已变化，跳过");
 Write(path,l.old,(string)e.Attribute("old"));
 xml.Elements().Where(x=>Same((string)x.Attribute("path"),path)).Remove();xml.Add(e.Element("previous").Elements());SaveSync(xml,rules);e.SetAttributeValue("restored",1);SaveSync(log,f);n++;
 }catch(Exception ex){errors.Add(Path.GetFileName(path)+" · "+ex.Message);}}
 if(errors.Count==0)File.Move(f,f+".done");else MessageBox.Show(string.Join("\n",errors));
 NotifyIcons();Scan();status.Text="全局同步已撤销 "+n+" 项"; }
 static void RepairSync(){
 var todo=new List<Tuple<Location,string>>();
 foreach(var x in Rules().Elements().Where(x=>x.Attribute("sync")!=null)){
 try{var l=Link((string)x.Attribute("path"),"自动修复");string file=(string)x.Attribute("file");
 if(l!=null&&Same(l.target,(string)x.Attribute("target"))&&l.args==(string)x.Attribute("args")&&File.Exists(file)&&(l.old==",0"||l.old==""||Same(l.old,l.target+",0")))todo.Add(Tuple.Create(l,file));}catch{}}
 var err=new List<string>();int n=SyncBatch(todo,true,true,err);if(n>0){Scan();status.Text="已修复 "+n+" 个位置";}if(err.Count>0){watch.IsChecked=false;status.Text=err[0];}}
 static CheckBox Choice(string text,bool value){return new CheckBox{Content=text,Foreground=Color("#202020"),IsChecked=value,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(4,6,12,6)};}
 static void GlobalSync(){
 var locations=Locations(Roots());
 var dlg=new Window{Title="Fluent Icons · 全局同步",Width=Math.Min(1020,SystemParameters.WorkArea.Width),Height=Math.Min(740,SystemParameters.WorkArea.Height),MinWidth=690,MinHeight=480,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=win.FontFamily,FontSize=14,Background=Color("#F6F7F9")};
 if(win.IsVisible)dlg.Owner=win;BindTheme(dlg);var root=new DockPanel{Margin=new Thickness(22)};dlg.Content=root;
 var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
 var title=Label("全局图标同步",25);title.FontWeight=FontWeights.SemiBold;var line=new DockPanel();var query=new TextBox{Width=212,FontSize=14};var searchUI=SearchBox(query,"搜索应用");DockPanel.SetDock(searchUI,Dock.Right);line.Children.Add(searchUI);line.Children.Add(title);header.Children.Add(line);
 header.Children.Add(Label("按启动目标和参数分组。勾选要改的位置，悬停可查看路径。公共位置会请求管理员授权，影响所有账户。",13,"#536574"));
 var tools=new WrapPanel{Margin=new Thickness(0,10,0,0)};header.Children.Add(tools);
 tools.Children.Add(Btn("商店应用",()=>StoreDialog(dlg)));
 tools.Children.Add(Btn("刷新系统图标",()=>{foreach(var l in locations)SHChangeNotify(8192,5,l.path,IntPtr.Zero);NotifyIcons();MessageBox.Show(dlg,"已通知 Windows 刷新。请关闭后重新打开开始菜单。","刷新系统图标");}));
 tools.Children.Add(Btn("撤销上一批",()=>{dlg.Close();Undo();}));
 var scopes=new WrapPanel{Margin=new Thickness(0,10,0,6)};header.Children.Add(scopes);
 var foot=new StackPanel();DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);
 var actions=new WrapPanel{Margin=new Thickness(0,10,0,8)};foot.Children.Add(actions);
 var refresh=Choice("通知系统刷新",true);var repair=Choice("运行中自动修复",watch.IsChecked==true);
 var summary=Label("",14);var selected=new Dictionary<string,string>();var panel=new StackPanel();root.Children.Add(Scroller(panel));
 Func<List<Tuple<Location,string>>> pending=()=>locations.Where(x=>x.marked&&selected.ContainsKey(x.Key)&&!Synced(x,selected[x.Key])).Select(x=>Tuple.Create(x,selected[x.Key])).ToList();
 var commit=Btn("同步所选",()=>{var todo=pending();if(todo.Count==0)return;
 if(MessageBox.Show(dlg,"将备份并修改 "+todo.Count+" 个快捷方式的图标。公共位置 "+todo.Count(t=>PublicPath(t.Item1.path))+" 项，影响所有账户。是否继续？","全局同步",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
 var errors=new List<string>();int n=SyncBatch(todo,refresh.IsChecked==true,false,errors);
 if(n>0)watch.IsChecked=repair.IsChecked==true;dlg.Close();var keep=items.Where(i=>i.selected&&!todo.Any(t=>Same(t.Item1.path,i.path))).ToList();Scan();foreach(var i in keep){var found=items.FirstOrDefault(x=>Same(x.path,i.path));if(found!=null){found.next=i.next;found.selected=true;}}Draw();status.Text="已同步 "+n+" 项，失败 "+errors.Count+" 项";
 if(errors.Count>0)MessageBox.Show(string.Join("\n",errors));},true);
 Action count=()=>{int n=pending().Count;summary.Text="  将修改 "+n+" 项   ·   自动备份，可撤销";commit.IsEnabled=n>0;};
 actions.Children.Add(commit);actions.Children.Add(refresh);actions.Children.Add(repair);actions.Children.Add(summary);
 foot.Children.Add(Label("已匹配表示快捷方式引用一致。系统显示可能延迟。自动修复仅处理个人位置。",12,"#536574"));
 var filters=new Dictionary<string,CheckBox>();
 foreach(var area in areas){var cb=Choice(area+" "+locations.Count(l=>l.area==area),false);scopes.Children.Add(cb);filters[area]=cb;
 cb.Click+=(o,e)=>{foreach(var l in locations.Where(x=>x.area==area&&x.check!=null&&x.check.IsEnabled)){l.marked=cb.IsChecked==true;l.check.IsChecked=l.marked;}count();};}
 foreach(var group in locations.GroupBy(l=>l.Key).OrderByDescending(g=>g.Count()).ThenBy(g=>Path.GetFileName(g.First().path))){
 var entries=group.OrderBy(x=>Array.IndexOf(areas,x.area)).ToList();var first=entries[0];var key=group.Key;
 var current=items.FirstOrDefault(i=>i.selected&&i.next!=null&&entries.Any(x=>Same(x.path,i.path)));
 string src=current!=null?current.next:entries.Where(x=>x.area=="当前目录"||x.area=="桌面").Select(Existing).FirstOrDefault(x=>x!=null)??entries.Select(x=>Lookup(Path.GetFileNameWithoutExtension(x.path))).FirstOrDefault(x=>x!=null)??Lookup(Path.GetFileNameWithoutExtension(first.target))??entries.Where(x=>x.old.IndexOf("FluentIcons",StringComparison.OrdinalIgnoreCase)>=0).Select(Existing).FirstOrDefault(x=>x!=null);
 if(src!=null)selected[key]=src;
 var row=new DockPanel{Margin=new Thickness(12,9,8,9)};panel.Children.Add(new Border{Tag=string.Join(" ",entries.Select(x=>Path.GetFileNameWithoutExtension(x.path))),Background=Color("card"),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,6,7),Child=row});
 var image=Pic(src??first.old,44);image.Margin=new Thickness(0,0,14,0);row.Children.Add(image);
 var stack=new StackPanel();var titleRow=Label(Path.GetFileNameWithoutExtension(first.path),15);titleRow.ToolTip=first.target;stack.Children.Add(titleRow);
 var checks=new WrapPanel();stack.Children.Add(checks);
 Action repaint=()=>{image.Source=Bitmap(src??first.target,64);image.ToolTip=src??"请选择 ICO 或 PNG";
 foreach(var l in entries){l.check.IsEnabled=src!=null&&!Synced(l,src);l.marked=l.check.IsEnabled&&filters[l.area].IsChecked==true;l.check.IsChecked=l.marked;l.check.Content=l.area+(entries.Count(x=>x.area==l.area)>1?" · "+Path.GetFileNameWithoutExtension(l.path):"")+(src==null?" · 未指定":Synced(l,src)?" · 已匹配":" · 待同步");}count();};
 foreach(var l in entries){var cb=Choice(l.area,false);l.check=cb;cb.ToolTip=l.path+"\n"+l.old;checks.Children.Add(cb);cb.Click+=(o,e)=>{l.marked=cb.IsChecked==true;count();};}
 var choose=Btn("选择图标",()=>{var of=new Microsoft.Win32.OpenFileDialog{Filter="图标|*.ico;*.png"};if(of.ShowDialog(dlg)!=true)return;src=Normalize(of.FileName);selected[key]=src;repaint();});
 DockPanel.SetDock(choose,Dock.Right);row.Children.Add(choose);row.Children.Add(stack);repaint();}
 query.TextChanged+=(o,e)=>{foreach(Border b in panel.Children)b.Visibility=((string)b.Tag).IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;foreach(var c in filters.Values)c.IsEnabled=query.Text.Trim()=="";};count();if(!win.IsVisible){Shot(dlg,"work/sync.png");return;}dlg.ShowDialog();}
}

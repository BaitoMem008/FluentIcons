using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
partial class Studio {
 static string StoreFolder(){return Path.Combine(Roots()[2],"Fluent Icons");}
 static string StorePath(string name){return Path.Combine(StoreFolder(),string.Concat(name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'－':c))+" (Fluent).lnk");}
 static void MakeStore(string path,string id,string icon){
 if(File.Exists(path))throw new Exception("入口已存在");
 Directory.CreateDirectory(Path.GetDirectoryName(path));
 if(!PlainPath(Path.GetDirectoryName(path)))throw new Exception("目录为链接，已跳过");
 dynamic l=shell.CreateShortcut(path);
 try{l.TargetPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");l.Arguments=@"shell:AppsFolder\"+id;l.IconLocation=icon+",0";l.Save();}finally{Marshal.ReleaseComObject(l);}
 dynamic c=shell.CreateShortcut(path);
 try{if(c.Arguments!=@"shell:AppsFolder\"+id||c.IconLocation!=icon+",0")throw new Exception("入口校验失败");}finally{Marshal.ReleaseComObject(c);}
 SHChangeNotify(2,5,path,IntPtr.Zero);}
 static SortedDictionary<string,string> InstalledStoreApps(){var apps=new SortedDictionary<string,string>(); dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
 try{foreach(dynamic app in sh.NameSpace("shell:AppsFolder").Items())try{
 string id=app.Path,name=app.Name;if(!string.IsNullOrWhiteSpace(name)&&id!=null&&System.Text.RegularExpressions.Regex.IsMatch(id,@"^[\w.-]+_[\w]+![\w.-]+$"))apps[name]=id;
 }catch{}finally{Marshal.ReleaseComObject(app);}}finally{Marshal.ReleaseComObject(sh);}
return apps;}
 static void StoreDialog(Window parent){
 var dlg=new Window{Title="商店应用 · 独立入口",Owner=parent,Width=570,Height=520,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Color("#F6F7F9"),FontFamily=win.FontFamily};BindTheme(dlg);
 var root=new DockPanel{Margin=new Thickness(20)};dlg.Content=root;
 var note=Label("另建「应用名 (Fluent)」，保留原生入口。可用主窗口的撤销恢复。",13);DockPanel.SetDock(note,Dock.Top);root.Children.Add(note);
 var stack=new StackPanel();root.Children.Add(Scroller(stack));
 var apps=InstalledStoreApps();
 foreach(var pair in apps){
 string id=pair.Value,name=pair.Key,path=StorePath(name),icon=Lookup(name);
 var row=new DockPanel{Margin=new Thickness(0,7,0,7)};stack.Children.Add(row);
 var add=Btn(File.Exists(path)?"已有入口":icon!=null?"用库中图标创建":"选择图标创建",()=>{
 string src=icon;if(src==null){var of=new Microsoft.Win32.OpenFileDialog{Filter="图标|*.ico;*.png"};if(of.ShowDialog(dlg)!=true)return;src=Normalize(of.FileName);}
 if(MessageBox.Show(dlg,"为 "+name+" 在开始菜单另建独立入口？原入口仍保留。","商店应用",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
 string dir=Path.Combine(data,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-store");
 Directory.CreateDirectory(dir);string copy=Path.Combine(dir,"store.ico");File.Copy(src,copy);
 MakeStore(path,id,copy);
 SaveSync(new XElement("store",new XAttribute("path",path),new XAttribute("hash",HashIcon(File.ReadAllBytes(path)))),dir+"/log.xml");
 NotifyIcons();status.Text="已创建 "+name+" (Fluent)";dlg.Close();});
 add.IsEnabled=!File.Exists(path);DockPanel.SetDock(add,Dock.Right);row.Children.Add(add);row.Children.Add(Label(name,14));}
 if(apps.Count==0)stack.Children.Add(Label("未找到可用的商店应用",14));dlg.ShowDialog();}
 static void UndoStore(string f,XElement log){
 string path=(string)log.Attribute("path");
 if(!Same(Path.GetDirectoryName(path),StoreFolder())||!path.EndsWith(" (Fluent).lnk")||!PlainPath(Path.GetDirectoryName(path)))throw new Exception("入口路径异常");
 if(File.Exists(path)){
 if(!PlainPath(path)||HashIcon(File.ReadAllBytes(path))!=(string)log.Attribute("hash"))throw new Exception("入口已变化，未删除");
 File.Delete(path);SHChangeNotify(4,5,path,IntPtr.Zero);}
 File.Move(f,f+".done");NotifyIcons();status.Text="已撤销商店应用独立入口";}
}

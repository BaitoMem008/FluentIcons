using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Diagnostics;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
partial class Studio {
 static string Vault {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"FluentIcons Shared");}}
 static string HashIcon(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");}
 static string SharedFile(string file){return Path.Combine(Vault,HashIcon(File.ReadAllBytes(file))+".ico");}
 static bool PublicPath(string p){
 if(!Path.IsPathRooted(p)||!Same(Path.GetExtension(p),".lnk")||!Same(Path.GetFullPath(p),p)||p.Substring(2).Contains(":"))return false;
 return Roots().Skip(4).Any(r=>r.Length>0&&p.StartsWith(r+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase));}
 static bool Synced(Location l,string icon){
 if(icon==null)return false;
 if(Same(l.old,icon+",0"))return true;
 try{return PublicPath(l.path)&&Existing(l)!=null&&Same(l.old,SharedFile(icon)+",0");}catch{return false;}}
 static void NotifyIcons(){SHChangeNotify(0x08000000,0, null,IntPtr.Zero);}
 static bool PlainPath(string p){
 for(;!string.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
 if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
 return true;}
 static int AdminWrite(string manifest,string hash){
 if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))return 5;
 if(!Path.IsPathRooted(manifest)||manifest.StartsWith(@"\\")||!PlainPath(manifest)||new FileInfo(manifest).Length>4000000)return 2;
 var bytes=File.ReadAllBytes(manifest);if(HashIcon(bytes)!=hash)return 3;
 var plan=XElement.Load(new MemoryStream(bytes));int bad=0;
 Directory.CreateDirectory(Vault);if(!PlainPath(Vault))return 4;
 foreach(var x in plan.Elements("change"))try{
 string path=(string)x.Attribute("path"),old=(string)x.Attribute("old"),value=(string)x.Attribute("value"),src=(string)x.Attribute("src");
 if(!PublicPath(path)||!PlainPath(path))throw new Exception();
 var l=Link(path,"");if(l==null||l.old!=old||l.target!=(string)x.Attribute("target")||l.args!=(string)x.Attribute("args"))throw new Exception();
 string receipt=Path.Combine(Vault,HashIcon(System.Text.Encoding.UTF8.GetBytes(path+"\n"+old+"\n"+value))+".xml");
 if(src.Length>0){
 if(!Path.IsPathRooted(src)||src.StartsWith(@"\\")||!Same(Path.GetExtension(src),".ico")||!PlainPath(src)||new FileInfo(src).Length>8388608)throw new Exception();
 var b=File.ReadAllBytes(src);string file=Path.Combine(Vault,HashIcon(b)+".ico");
 if(value!=file+",0"||b.Length<22||BitConverter.ToUInt32(b,0)!=65536)throw new Exception();
 if(!File.Exists(file))using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write))stream.Write(b,0,b.Length);
 if(!PlainPath(file)||SharedFile(file)!=file)throw new Exception();
 if(!File.Exists(receipt))using(var stream=new FileStream(receipt,FileMode.CreateNew,FileAccess.Write))x.Save(stream);
 }else{
 string proof=Path.Combine(Vault,HashIcon(System.Text.Encoding.UTF8.GetBytes(path+"\n"+value+"\n"+old))+".xml");
 if(!File.Exists(proof)||!PlainPath(proof))throw new Exception();
 var prev=XElement.Load(proof);if((string)prev.Attribute("old")!=value||(string)prev.Attribute("target")!=l.target||(string)prev.Attribute("args")!=l.args)throw new Exception();
 }
 Write(path,old,value,null,(bool)plan.Attribute("refresh"));
 }catch{bad++;}
 return bad==0?0:6;}
 static void RequestPublic(IEnumerable<XElement> items,bool undo,bool refresh){
 var plan=new XElement("plan",new XAttribute("refresh",refresh));
 foreach(var e in items)plan.Add(new XElement("change",new XAttribute("src",undo?"":(string)e.Attribute("src")),new XAttribute("path",(string)e.Attribute("path")),new XAttribute("target",(string)e.Attribute("target")),new XAttribute("args",(string)e.Attribute("args")),new XAttribute("old",(string)e.Attribute(undo?"new":"old")),new XAttribute("value",(string)e.Attribute(undo?"old":"new"))));
 if(!plan.HasElements)return;
 string f=Path.Combine(data,Guid.NewGuid()+".xml");
 try{plan.Save(f);var psi=new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--public-icons \""+f+"\" "+HashIcon(File.ReadAllBytes(f))){UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory};
 using(var p=Process.Start(psi)){p.WaitForExit();if(p.ExitCode!=0)throw new Exception("公共位置未全部写入，已逐项核对结果。");}}
 finally{if(File.Exists(f))File.Delete(f);}}
 static int PublicSync(List<Tuple<Location,string>> todo,string dir,XElement log,bool refresh,List<string> errors){
 var rows=new List<XElement>();int n=0;
 foreach(var t in todo){var a=t.Item1;try{
 if(Synced(a,t.Item2))continue;
 string value=SharedFile(t.Item2)+",0",copy="public-"+rows.Count+".lnk";
 var cur=Link(a.path,a.area);if(cur==null||cur.Key!=a.Key||cur.old!=a.old||Bitmap(t.Item2,64)==null)throw new Exception("请重新扫描");
 File.Copy(a.path,Path.Combine(dir,copy));
 var e=new XElement("item",new XAttribute("path",a.path),new XAttribute("src",t.Item2),new XAttribute("old",a.old),new XAttribute("new",value),new XAttribute("target",a.target),new XAttribute("args",a.args),new XAttribute("backup",copy));
 log.Add(e);rows.Add(e);
 }catch(Exception ex){errors.Add(a.path+" · "+ex.Message);}}
 if(rows.Count==0)return 0;SaveSync(log,dir+"/log.xml");
 try{RequestPublic(rows,false,refresh);}catch(Exception ex){errors.Add(ex.Message);}
 foreach(var e in rows){string p=(string)e.Attribute("path");try{
 var a=Link(p,"");if(a==null||!Same(a.old,(string)e.Attribute("new"))||a.target!=(string)e.Attribute("target")||a.args!=(string)e.Attribute("args"))throw new Exception("未通过写入验证");
 e.SetAttributeValue("ok",1);n++;
 }catch(Exception ex){errors.Add(p+" · "+ex.Message);}}
 SaveSync(log,dir+"/log.xml");return n;}
}

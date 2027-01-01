using System;
using System.IO;
using System.Runtime.InteropServices;
partial class Studio {
 static bool SpecialLink(string path){return path.Contains("꞉")||Same(Path.GetFileName(path),"Skydive.lnk");}
 static dynamic ShellItem(string path){
 dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
 try{return sh.NameSpace(Path.GetDirectoryName(path)).ParseName(Path.GetFileName(path));}finally{Marshal.ReleaseComObject(sh);}
 }
 static Location ShellRead(string path,string area){
 try{return NativeRead(path,area);}catch(UnauthorizedAccessException){
 string p=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".lnk");File.Copy(path,p);
 try{var l=NativeRead(p,area);if(l!=null)l.path=path;return l;}finally{File.Delete(p);}
 }}
 static Location NativeRead(string path,string area){
 dynamic it=ShellItem(path);dynamic sl=it.GetLink;
 try{
 string file="";int idx=sl.GetIconLocation(ref file);
 string t=it.ExtendedProperty("System.Link.TargetParsingPath") as string;
 if(String.IsNullOrEmpty(t)||!(t=="OpenAI.Codex_2p2nqsd0c76g0!Skydive"||Same(t,@"C:\Program Files\AMD\CNext\CNext\RadeonSoftware.exe")))return null;
 return new Location{path=path,area=area,target=t,args=sl.Arguments??"",old=file+","+idx};
 }finally{Marshal.ReleaseComObject(sl);Marshal.ReleaseComObject(it);}
 }
 static void ShellWrite(string path,string expected,string value,bool refresh){
 var before=ShellRead(path,"");if(before==null||before.old!=expected)throw new Exception("入口已变化");
 dynamic it=ShellItem(path);dynamic sl=it.GetLink;
 try{
 string id=it.ExtendedProperty("System.AppUserModel.ID") as string;
 int p=value.LastIndexOf(',');sl.SetIconLocation(value.Substring(0,p),int.Parse(value.Substring(p+1)));sl.Save();
 var after=ShellRead(path,"");if(after==null||after.target!=before.target||after.args!=before.args||after.old!=value||(string)ShellItem(path).ExtendedProperty("System.AppUserModel.ID")!=id)throw new Exception("入口校验失败");
 if(refresh)SHChangeNotify(8192,5,path,IntPtr.Zero);
 }finally{Marshal.ReleaseComObject(sl);Marshal.ReleaseComObject(it);}
 }
}

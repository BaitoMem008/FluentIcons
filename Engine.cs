using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Runtime.InteropServices;
partial class Studio {
 static string Original(Item a){
 dynamic s=shell.CreateShortcut(a.path);try{
 string exe=s.TargetPath??"";if(!string.IsNullOrWhiteSpace(a.icon)&&a.icon.IndexOf(".ico",StringComparison.OrdinalIgnoreCase)>=0&&!a.icon.StartsWith(data,StringComparison.OrdinalIgnoreCase)&&!a.icon.StartsWith(lib,StringComparison.OrdinalIgnoreCase)&&Bitmap(a.icon,256)!=null)return a.icon;if(Path.GetFileName(exe).Equals("explorer.exe",StringComparison.OrdinalIgnoreCase))exe=((string)s.Arguments).Trim('"');
 if(exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(exe)&&Bitmap(exe,256)!=null)return exe;
 return a.icon;}finally{Marshal.ReleaseComObject(s);}}
 static byte[] PngData(BitmapSource src){
 var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(src));
 using(var ms=new MemoryStream()){enc.Save(ms);return ms.ToArray();}}
 static BitmapSource Decode(byte[] dataBytes){
 using(var stream=new MemoryStream(dataBytes)){
 var frame=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);frame.Freeze();return frame;}}
}

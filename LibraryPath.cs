using System;
using System.IO;
using System.Text;

partial class Studio {
    static string LibrarySetting {get{return Path.Combine(data,"library.txt");}}
    static void LoadLibraryPath(){
        var external=Path.Combine(data,"Icons");
        if(Directory.Exists(external))lib=external;
        try {
            if(File.Exists(LibrarySetting)){
                string saved=File.ReadAllText(LibrarySetting).Trim();
                if(Path.IsPathRooted(saved)&&Directory.Exists(saved))lib=saved;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static void ChooseLibrary(string folderPath){
        if(!Directory.Exists(folderPath))throw new DirectoryNotFoundException(folderPath);
        Directory.CreateDirectory(data);
        File.WriteAllText(LibrarySetting,folderPath,Encoding.UTF8);
        lib=folderPath;
        cache.Clear();
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using Microsoft.Win32;
[assembly:AssemblyTitle("Kaze Setup")]
class Setup {
    static Version version=Assembly.GetExecutingAssembly().GetName().Version;
    static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Kaze");
    static string exe=Path.Combine(root,"Kaze.exe");
    static Version Detect(string path){
        if(!File.Exists(path))return null;
        var info=FileVersionInfo.GetVersionInfo(path);
        if(info.ProductName!="Kaze IDE")throw new Exception("Another program occupies "+path+". Setup will leave it untouched.");
        return AssemblyName.GetAssemblyName(path).Version;
    }
    static string Registered(){
        var command=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Classes\Kaze.Source\shell\open\command","","") as string;
        if(String.IsNullOrEmpty(command)||!command.StartsWith("\""))return null;
        string path=command.Split('"')[1];
        return Path.IsPathRooted(path)&&File.Exists(path)&&FileVersionInfo.GetVersionInfo(path).ProductName=="Kaze IDE"?path:null;
    }
    static string ActionFor(Version old){
        return old==null?"Install":old>version?"Newer":old==version?"Repair":"Update";
    }
    static void CopyFiles(){
        Directory.CreateDirectory(root);
        foreach(var name in new[]{"README.md","README.ro.md","ThirdParty.txt","Kaze.exe"}){
            string dest=Path.Combine(root,name),tmp=Path.Combine(root,Guid.NewGuid().ToString("N")+".tmp");
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var f=File.Open(tmp,FileMode.CreateNew,FileAccess.Write))src.CopyTo(f);
            try {
                if(File.Exists(dest))File.Replace(tmp,dest,null);
                else File.Move(tmp,dest);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
    static void Shortcut(string folder){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(Path.Combine(folder,"Kaze IDE.lnk"));
        link.TargetPath=exe;link.WorkingDirectory=root;link.IconLocation=exe+",0";link.Save();
    }
    static readonly string dataFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Kaze");
    static readonly string location=Path.Combine(dataFolder,"InstallPath.txt");
    static void SetRoot(string folder){
        root=Path.GetFullPath(folder);
        exe=Path.Combine(root,"Kaze.exe");
    }
    static void RemoveFiles(){
        var installed=Detect(exe);
        if(installed==null||installed>version)throw new Exception("Check the installed version and folder before removing Kaze.");
        foreach(string name in new[]{"README.md","README.ro.md","ThirdParty.txt"}){
            string path=Path.Combine(root,name);
            if(!File.Exists(path))continue;
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var reader=new StreamReader(src)){
                if(new FileInfo(path).Length==src.Length && File.ReadAllText(path)==reader.ReadToEnd())File.Delete(path);
            }
        }
        File.Delete(exe);
    }
    static void CheckClosed(){
        foreach(var p in Process.GetProcessesByName("Kaze")){
            using(p)if(!p.HasExited && String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))
                throw new Exception("Save your work and close Kaze before trying again.");
        }
    }
    static void Remove(bool settings){
        CheckClosed();
        bool associated=String.Equals(Registered(),exe,StringComparison.OrdinalIgnoreCase);
        RemoveFiles();
        if(associated){
            using(var classes=Registry.CurrentUser.OpenSubKey(@"Software\Classes",true)){
                foreach(var extension in new[]{".kz",".kaze"}){
                    using(var ext=classes.OpenSubKey(extension,true)){
                        if(ext==null)continue;
                        if((string)ext.GetValue("")=="Kaze.Source")ext.DeleteValue("",false);
                        using(var choices=ext.OpenSubKey("OpenWithProgids",true))if(choices!=null)choices.DeleteValue("Kaze.Source",false);
                    }
                }
                classes.DeleteSubKeyTree("Kaze.Source",false);
            }
            File.Delete(Path.Combine(dataFolder,"KazeFile.ico"));
        }
        string linkPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Kaze IDE.lnk");
        if(File.Exists(linkPath)){
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            if(String.Equals((string)shell.CreateShortcut(linkPath).TargetPath,exe,StringComparison.OrdinalIgnoreCase))File.Delete(linkPath);
        }
        if(File.Exists(location)&&File.ReadAllText(location)==root)File.Delete(location);
        if(settings){
            File.Delete(Path.Combine(dataFolder,"editor.txt"));
            File.Delete(Path.Combine(dataFolder,"tabs.txt"));
            File.Delete(Path.Combine(dataFolder,"updates.txt"));
            string cache=Path.Combine(dataFolder,"Builds");
            if(Directory.Exists(cache) && (File.GetAttributes(cache)&FileAttributes.ReparsePoint)==0)
                foreach(var f in Directory.GetFiles(cache,"*.bin"))
                    if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f),@"^[A-F0-9]{64}\.bin$")&&File.Exists(f+".hash")){
                        File.Delete(f);File.Delete(f+".hash");
                    }
        }
    }
#if TEST
    static void Main(){
        root=Path.Combine(Path.GetTempPath(),"Kaze-test-"+Guid.NewGuid());exe=Path.Combine(root,"Kaze.exe");
        try{
            if(ActionFor(Detect(exe))!="Install")throw new Exception();
            if(ActionFor(new Version(0,12,0,0))!="Update")throw new Exception("Previous release must upgrade.");
            CopyFiles();
            if(Detect(exe)!=version)throw new Exception("Setup and payload versions differ.");
            if(ActionFor(Detect(exe))!="Repair")throw new Exception();

            File.WriteAllText(Path.Combine(root,"mine.kz"),"ok");
            CopyFiles();Shortcut(root);
            if(Detect(exe)!=version||File.ReadAllText(Path.Combine(root,"mine.kz"))!="ok"||ActionFor(new Version(9,0))!="Newer")throw new Exception();
            RemoveFiles();if(File.Exists(exe)||!File.Exists(Path.Combine(root,"mine.kz")))throw new Exception("Uninstall failed");
            Console.WriteLine("Passed uninstall, install, repair, update, shortcut, preservation and downgrade guard.");
        }finally{Directory.Delete(root,true);}
    }
#else
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static void Apply(Action<int,string> report){
        if(Detect(exe)>version)throw new Exception("A newer Kaze release is installed. Close Setup.");
        foreach(var p in Process.GetProcessesByName("Kaze")){
            using(p)if(!p.HasExited && String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))
                throw new Exception("Kaze is still running. Save your work and close the editor before trying again.");
        }
        report(20,"Copying the editor and guides…");
        CopyFiles();
        Directory.CreateDirectory(dataFolder);File.WriteAllText(location,root);
        report(65,"Registering .kz and .kaze files…");
        using(var p=Process.Start(new ProcessStartInfo(exe,"--register"){UseShellExecute=false})){
            p.WaitForExit();if(p.ExitCode!=0)throw new Exception("Kaze was copied, but Windows could not register its file types.");
        }
        report(90,"Creating the Start menu shortcut…");
        Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.Programs));
        report(100,"Done");
    }
    [STAThread] static int Main(){
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        using(var window=new SetupWindow()){
            try{
                if(File.Exists(location)){string remembered=File.ReadAllText(location);if(Path.IsPathRooted(remembered)&&File.Exists(Path.Combine(remembered,"Kaze.exe")))SetRoot(remembered);}
                string registered=Registered();
                Version old=Detect(exe),other=registered==null?null:Detect(registered);
                if(old>version || other>version)window.Blocked(old>version?old:other);
                else{
                    window.Install=Apply;
                    if(old!=null)window.Uninstall=Remove;
                    else window.Choose=parent=>{
                        string candidate=Path.Combine(parent,"Kaze");
                        if(Directory.Exists(candidate) && Directory.GetFileSystemEntries(candidate).Length!=0)
                            throw new Exception("Choose a parent where the Kaze subfolder is empty.");
                        SetRoot(candidate);return root;
                    };
                    window.Launch=()=>Process.Start(exe);
                    window.Prompt(ActionFor(old),old,root,registered!=null&&!String.Equals(registered,exe,StringComparison.OrdinalIgnoreCase)?registered:null);
                }
            }catch(Exception e){window.Error(e.Message,null);}
            Application.Run(window);return window.Result;
        }
    }
#endif
}
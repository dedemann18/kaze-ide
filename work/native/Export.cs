using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.CSharp;

static class Export {
    public static void Validate(Runtime rt,string source) {
        new Compiler(rt,source).Compile();
        if(!rt.Imports.Contains("windows")) throw new Exception("Desktop apps need + windows and a window. Try the Counter example.");
    }
    // Compile the runtime and a fixed launcher. User code is a data resource,
    // never interpolated into C# or the host compiler's command line.
    public static void Build(string source,string path) { Package(source,path,false); }
    public static void Package(string source,string path,bool console,string icon=null) {
        if(!String.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase))
            throw new Exception("Save your Windows app with the .exe extension.");
        if(String.Equals(Path.GetFullPath(path),Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))
            throw new Exception("Use a different name from the Kaze editor.");
        string folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Kaze-"+Guid.NewGuid().ToString("N"))).FullName;
        try {
            string script=Path.Combine(folder,"app.kaze"),libs=Path.Combine(folder,"libraries.txt");
            File.WriteAllText(script,source);
            File.WriteAllText(libs,Resources.Read("libraries.txt"));
            string binary=Path.Combine(folder,"App.exe");
            var options=new CompilerParameters(new[]{"System.dll","System.Web.Extensions.dll","System.IO.Compression.dll","System.IO.Compression.FileSystem.dll","System.Core.dll","System.Drawing.dll","System.Windows.Forms.dll"},binary);
            options.GenerateExecutable=true;
            options.CompilerOptions=(console?"/target:exe /define:CONSOLE_APP":"/target:winexe")+" /optimize+ /platform:anycpu";
            if(icon!=null){string ico=Path.Combine(folder,"app.ico");File.Copy(icon,ico);options.Win32Resource=null;options.CompilerOptions+=" /win32icon:\""+ico+"\"";}
            options.EmbeddedResources.Add(script);
            options.EmbeddedResources.Add(libs);
            string notice=Path.Combine(folder,"ThirdParty.txt");
            File.WriteAllText(notice,Resources.Read("ThirdParty.txt"));
            options.EmbeddedResources.Add(notice);
            string vectors=Path.Combine(folder,"System.Numerics.Vectors.dll");
            using(var data=Resources.Open("System.Numerics.Vectors.dll"))
            using(var output=File.Create(vectors)) data.CopyTo(output);
            options.ReferencedAssemblies.Add(vectors);
            options.EmbeddedResources.Add(vectors);
            using(var provider=new CSharpCodeProvider()) {
                var files=new[]{"Requests.cs","Tools.cs","Canvas.cs","Sql.cs","Language.cs","Values.cs","Runtime.cs","Compiler.cs","Libraries.cs","Windows.cs","AppMain.cs"};
                var result=provider.CompileAssemblyFromSource(options,files.Select(Resources.Read).ToArray());
                if(result.Errors.HasErrors) throw new Exception(result.Errors.Cast<CompilerError>().First(e=>!e.IsWarning).ErrorText);
            }
            string temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),Guid.NewGuid().ToString("N")+".tmp");
            File.Copy(binary,temp);
            try {
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            } finally { if(File.Exists(temp)) File.Delete(temp); }
        } finally { Directory.Delete(folder,true); }
    }
}

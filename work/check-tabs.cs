using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

class CheckTabs {
    static Type window;
    static string folder;
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(object obj,string field){
        return obj.GetType().GetField(field,flags|BindingFlags.Public).GetValue(obj);
    }
    static Form Open(params string[] args){
        var f=(Form)Activator.CreateInstance(window,flags,null,new object[]{args,folder},null);
        var handle=f.Handle;
        return f;
    }
    static void Check(Form f,string selected,params string[] paths){
        var files=(IList)Field(f,"files");
        if(files.Count!=paths.Length || (string)Field(Field(f,"active"),"Path")!=selected)
            throw new Exception("Wrong selection or count");
        for(int i=0;i<paths.Length;i++)
            if((string)Field(files[i],"Path")!=paths[i])throw new Exception("Wrong tab order");
    }
    [STAThread] static void Main(string[] args){
        window=Assembly.LoadFrom(args[0]).GetType("KazeWindow",true);
        folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Kaze-tabs-"+Guid.NewGuid())).FullName;
        string a=Path.Combine(folder,"one file.kz"),b=Path.Combine(folder,"doi.kaze"),c=Path.Combine(folder,"three.KZ");
        foreach(string path in new[]{a,b,c})File.WriteAllText(path,"print 42");
        using(var f=Open(a,b,a)){Check(f,a,a,b);f.Close();}
        File.WriteAllText(a,"print 99");
        using(var f=Open()){
            Check(f,a,a,b);
            if((string)Field(Field(f,"active"),"Saved")!="print 99")throw new Exception("Stale text");
            typeof(Form).GetMethod("OnShown",flags).Invoke(f,new object[]{EventArgs.Empty});
            Application.DoEvents();
            if(((RichTextBox)Field(f,"output")).TextLength!=0||Field(f,"stop")!=null)
                throw new Exception("Restored script ran");
            f.Close();
        }
        using(var f=Open(b)){Check(f,b,a,b);f.Close();}
        using(var f=Open(c)){
            Check(f,c,a,b,c);
            window.GetMethod("CloseDoc",flags).Invoke(f,new[]{((IList)Field(f,"files"))[1]});
            f.Close();
        }
        File.Delete(c);
        using(var f=Open()){Check(f,a,a);f.Close();}
        File.Delete(a);
        using(var f=Open()){Check(f,null,new string[]{null});f.Close();}
        using(var f=Open()){
            for(int i=0;i<2;i++)window.GetMethod("NewFile",flags).Invoke(f,null);
            f.Close();
        }
        using(var f=Open()){
            Check(f,null,null,null,null);
            var docs=(IList)Field(f,"files");
            for(int i=0;i<3;i++)
                if((string)Field(docs[i],"Name")!="untitled"+(i+1)+".kaze")throw new Exception("Wrong blank name");
            if(Field(f,"active")!=docs[2])throw new Exception("Wrong blank selected");
            window.GetMethod("CloseDoc",flags).Invoke(f,new[]{docs[1]});
            f.Close();
        }
        using(var f=Open(b)){Check(f,b,null,null,b);f.Close();}
        using(var f=Open()){
            Check(f,b,null,null,b);
            var docs=(IList)Field(f,"files");
            if((string)Field(docs[1],"Name")!="untitled3.kaze")throw new Exception("Renumbered blanks");
            window.GetMethod("Example",flags).Invoke(f,new object[]{"primes.kaze"});
            f.Close();
        }
        using(var f=Open()){
            Check(f,null,null,null,b,null);
            if((string)Field(Field(f,"active"),"Name")!="primes.kaze")throw new Exception("Lost example");
            f.Close();
        }
        File.Delete(b);
        File.Delete(Path.Combine(folder,"tabs.txt"));
        Console.WriteLine("Passed tab order, selection, disk refresh, no autorun, direct open, closed and missing files.");
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Text;
class ShutdownTest {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool ShutdownBlockReasonQuery(IntPtr h,StringBuilder b,ref uint n);
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Field(object obj,string name){return obj.GetType().GetField(name,flags).GetValue(obj);}
    static void Check(Form f,bool dirty){
        var text=new StringBuilder(512);uint n=512;
        bool reason=ShutdownBlockReasonQuery(f.Handle,text,ref n)&&text.ToString().Contains("unsaved");
        if(reason!=dirty)throw new Exception("Wrong Windows reason: "+text);
        foreach(int flag in new[]{0,int.MinValue,1}){
            var answer=SendMessage(f.Handle,0x11,IntPtr.Zero,new IntPtr(flag));
            if((answer==IntPtr.Zero)!=dirty)throw new Exception("Wrong response");
            SendMessage(f.Handle,0x16,IntPtr.Zero,new IntPtr(flag));
        }
    }
    [STAThread] static void Main(string[] args){
        var type=Assembly.LoadFrom(args.Length>0?args[0]:"outputs/Kaze.exe").GetType("KazeWindow");
        var path=Path.GetFullPath("work/test-"+Guid.NewGuid()+".kz");
        File.WriteAllText(path,"print 1");
        using(var f=(Form)Activator.CreateInstance(type,new object[]{new[]{path}})){
            f.Show();Application.DoEvents();Check(f,false);
            var first=Field(f,"active");
            var editor=(RichTextBox)Field(first,"Editor");
            editor.Text="print 2";Check(f,true);
            type.GetMethod("NewFile",flags).Invoke(f,null);Check(f,true);
            var second=(RichTextBox)Field(Field(f,"active"),"Editor");
            second.Text="print 3";
            type.GetMethod("Save",flags).Invoke(f,new object[]{first,false});Check(f,true);
            second.Text="";Check(f,false);
            editor.Text="print 4";Check(f,true);
            editor.Text="print 2";Check(f,false);
            f.Close();
        }
        File.Delete(path);
        Console.WriteLine("Passed Windows reason, clean, dirty, background, save, revert and cancelled session checks.");
    }
}

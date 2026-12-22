using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Linq;
class GustTest {
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Field(object obj,string name){return obj.GetType().GetField(name,flags).GetValue(obj);}
    static object Call(object obj,string name,params object[] args){return obj.GetType().GetMethod(name,flags).Invoke(obj,args);}
    static RichTextBox Editor(Form f){return (RichTextBox)Field(Field(f,"active"),"Editor");}
    [STAThread] static int Main(){
        Application.EnableVisualStyles();
        var exe=Assembly.LoadFrom("outputs/Kaze.exe");
        var type=exe.GetType("KazeWindow");
        string dir=Directory.CreateDirectory(Path.Combine("work","gust-test-"+Guid.NewGuid())).FullName;
        Environment.SetEnvironmentVariable("KAZE_HOME",dir);
        string file=Path.Combine(dir,"test.kz");
        File.WriteAllText(file,"print 1");
        Func<Form> create=()=>(Form)Activator.CreateInstance(type,new object[]{new[]{file}});
        using(var f=create()){
            f.Show();Application.DoEvents();
            Editor(f).Text="print 2";
            if(!(bool)Call(f,"Save",Field(f,"active"),false))throw new Exception("Save failed");
            f.Close();
        }
        using(var f=create()){
            f.Show();Application.DoEvents();
            Call(Editor(f),"History",true);
            if(Editor(f).Text!="print 1")throw new Exception("Saved undo failed");
            Call(Editor(f),"History",false);
            if(Editor(f).Text!="print 2")throw new Exception("Saved redo failed");
            var timer=new Timer{Interval=150};
            timer.Tick+=delegate{
                timer.Stop();
                var dialog=Application.OpenForms.Cast<Form>().First(x=>x.Text=="Kaze Designer");
                foreach(var button in dialog.Controls.OfType<Button>().Where(b=>b.Text!="Create code").ToArray())button.PerformClick();
                dialog.Controls.OfType<Button>().First(b=>b.Text=="Create code").PerformClick();
            };
            timer.Start();Call(f,"Design");timer.Dispose();
            string src=Editor(f).Text;
            if(!new[]{"label(","button(","checkBox(","textBox("}.All(x=>src.Contains(x)))throw new Exception("Missing controls");
            var rt=Activator.CreateInstance(exe.GetType("Runtime"),new object[]{null,null});
            exe.GetType("Export").GetMethod("Validate").Invoke(null,new object[]{rt,src});
            Console.WriteLine("Passed saved undo/redo, four designer controls and generated program validation.");
        }
        return 0;
    }
}

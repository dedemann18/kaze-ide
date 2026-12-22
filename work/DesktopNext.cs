using System;
using System.IO;
using System.Threading;
using System.Reflection;
using System.Windows.Forms;
using System.Linq;

class DesktopTest {
    [STAThread] static int Main(string[] args) {
        string example=args[0];
        string dir=Directory.CreateDirectory(Path.Combine("work","gui-"+Guid.NewGuid().ToString("N"))).FullName;
        string path=Path.Combine(dir,example+".exe");
        var ide=Assembly.LoadFrom(args.Length>1?args[1]:"outputs/Kaze.exe");
        var rt=Activator.CreateInstance(ide.GetType("Runtime"),new object[]{null,null});
        string source=File.ReadAllText("work/native/"+example+".kaze");
        ide.GetType("Export").GetMethod("Validate").Invoke(null,new object[]{rt,source});
        ide.GetType("Export").GetMethod("Build").Invoke(null,new object[]{source,path});
        var app=Assembly.LoadFile(path);
        Environment.ExitCode=1;
        var worker=new Thread(delegate() {
            try {
                for(int i=0;i<200;i++) {
                    var form=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Visible);
                    if(form==null) {Thread.Sleep(20);continue;}
                    Action<Action> ui=act=>form.Invoke(act);
                    if(example=="flashcards"){
                        foreach(var expected in new[]{"7","42","Bucharest","7"}){
                            ui(()=>((Button)form.Controls["flip"]).PerformClick());
                            Thread.Sleep(150);
                            ui(()=>{
                                if(form.Controls["answer"].Text!=expected)throw new Exception("Expected answer "+expected);
                                ((Button)form.Controls["next"]).PerformClick();
                            });
                            Thread.Sleep(150);
                            ui(()=>{if(form.Controls["answer"].Text!="")throw new Exception("Answer still visible");});
                        }
                    } else if(example=="counter") {
                        ui(()=>((Button)form.Controls["add"]).PerformClick());
                        Thread.Sleep(150);
                        ui(()=>{
                            if(form.Controls["total"].Text!="Count: 1") throw new Exception("add failed");
                            ((Button)form.Controls["reset"]).PerformClick();
                        });
                        Thread.Sleep(150);
                        ui(()=>{if(form.Controls["total"].Text!="Count: 0")throw new Exception("reset failed");});
                    } else {
                        ui(()=>{
                            form.Controls["note"].Text="Hello world!";
                            ((Button)form.Controls["save"]).PerformClick();
                        });
                        Thread.Sleep(250);
                        // Test launches via reflection, so relative files go beside the harness.
                        if(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath),"Kaze-notes.txt"))!="Hello world!")
                            throw new Exception("save failed");
                    }
                    ui(()=>form.Close());
                    return;
                }
                throw new Exception("Window missing");
            } catch(Exception e) {Console.WriteLine(e);Environment.Exit(1);}
        });
        worker.Start();
        int result=(int)app.EntryPoint.Invoke(null,null);
        worker.Join();
        Console.WriteLine(example+" result "+result);
        return result;
    }
}



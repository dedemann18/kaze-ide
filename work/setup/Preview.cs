using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
class Preview {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,int flags);
    static void Grab(Form f,string name){
        f.Refresh();Application.DoEvents();
        using(var b=new Bitmap(f.Width,f.Height)){
            using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();PrintWindow(f.Handle,dc,2);g.ReleaseHdc(dc);}
            b.Save("work/setup-"+name+".png");
        }
    }
    [STAThread] static int Main(){
        SetProcessDPIAware();Application.EnableVisualStyles();
        int result=1;
        using(var w=new SetupWindow()){
            w.Shown+=async delegate{
                try{
                    await Task.Delay(130);
                    string path=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Kaze");
                    w.Choose=p=>p;
                    w.Prompt("Install",null,path,null);Grab(w,"install");
                    w.Blocked(new Version(1,1,0));Grab(w,"blocked");
                    w.Choose=null;bool removed=false;
                    w.Uninstall=clear=>{if(clear)throw new Exception("Unexpected data removal");removed=true;};
                    w.Prompt("Repair",new Version(0,12,0),path,null);
                    foreach(Control control in w.Controls)if(control.Text=="Uninstall Kaze")((Button)control).PerformClick();
                    Grab(w,"uninstall");w.AcceptButton.PerformClick();
                    if(!removed)throw new Exception("Uninstall not confirmed");
                    w.Prompt("Repair",new Version(0,11,0),path,null);Grab(w,"repair");
                    w.Prompt("Update",new Version(0,9,4),path,null);Grab(w,"update");
                    int calls=0;
                    w.Install=report=>{
                        if(++calls==1)throw new Exception("Kaze is still running. Save your work and close the editor before trying again.");
                        report(65,"Registering .kz and .kaze files…");System.Threading.Thread.Sleep(450);
                    };
                    w.Launch=()=>result=0;
                    w.AcceptButton.PerformClick();await Task.Delay(250);
                    if(w.Result!=1)throw new Exception("Expected error");
                    Grab(w,"retry");w.AcceptButton.PerformClick();await Task.Delay(120);
                    Grab(w,"progress");await Task.Delay(600);
                    if(w.Result!=0 || calls!=2)throw new Exception("Expected completion");
                    Grab(w,"complete");w.AcceptButton.PerformClick();
                }catch(Exception e){Console.WriteLine(e);w.Close();}
            };
            Application.Run(w);
        }
        Console.WriteLine("Preview result "+result);return result;
    }
}

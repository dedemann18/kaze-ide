using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class AppMain {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static int Main() {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#if CONSOLE_APP
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        var rt=new Runtime(Console.Write,Console.ReadLine);
#else
        var rt=new Runtime(s=>{},()=>{throw new Exception("Use a textBox for input in a desktop app.");});
#endif
        rt.SetSource(Application.ExecutablePath);
        try {
            new Compiler(rt,Resources.Read("app.kaze")).Compile()(rt);
            return 0;
        } catch(Exception e) {
#if CONSOLE_APP
            Console.Error.WriteLine("Line "+rt.Line+" - "+e.Message);
#else
            MessageBox.Show("Line "+rt.Line+"\n"+e.Message,Application.ProductName,MessageBoxButtons.OK,MessageBoxIcon.Error);
#endif
            return 1;
        }
    }
}

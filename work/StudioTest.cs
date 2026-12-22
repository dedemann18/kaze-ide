using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Drawing;
using System.Linq;
class InterfaceTest {
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window,int msg,IntPtr wp,IntPtr lp);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static string variant;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr handle,IntPtr hdc,int flags);
    static object Field(object obj,string name) { return obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(obj); }
    static void Call(object obj,string name,params object[] args) {
        obj.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(obj,args);
    }
    static void Wait(Func<bool> done) {
        var clock=Stopwatch.StartNew();
        do {
            Application.DoEvents();
            Thread.Sleep(10);
            if (clock.ElapsedMilliseconds>4500) throw new Exception("UI timeout");
        } while(!done());
    }
    [STAThread] static int Main(string[] args) {
        variant=args.Length>0 ? args[0] : "Kaze";
        if(variant=="Kaze") SetProcessDPIAware();
        var exe=Assembly.LoadFrom(args.Length>1 ? args[1] : variant=="Kaze" ? "outputs/Kaze.exe" : "work/"+variant+".exe");
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var window=(Form)Activator.CreateInstance(exe.GetType("KazeWindow"),new object[]{new string[0]});
        int rc=99;
        window.Shown+=delegate {
            window.BeginInvoke(new Action(delegate {
                try { rc=Checks(window); }
                catch (Exception e) { Console.WriteLine(e); }
                finally { Application.ExitThread(); }
            }));
        };
        Application.Run(window);
        return rc;
    }
    static void Grab(Form window,string kind) {
        window.Refresh();
        Application.DoEvents();
        using (var bmp=new Bitmap(window.Width,window.Height)) {
            using (var graphics=Graphics.FromImage(bmp)) {
                var dc=graphics.GetHdc(); PrintWindow(window.Handle,dc,2); graphics.ReleaseHdc(dc);
            }
            bmp.Save("work/"+variant+"-"+kind+".png");
        }
    }
    static int Checks(Form window) {
        var output=(RichTextBox)Field(window,"output");
        var code=(RichTextBox)Field(Field(window,"active"),"Editor");
        Wait(()=>output.Text.Contains("Finished") || output.Text.Contains("Line "));
        Console.WriteLine(variant+" font "+window.Font.Height+" px, size "+window.Size);
        Grab(window,"main");
        if (variant=="Kaze" || variant=="Scale100") {
            Call(window,"Browse",3);
            Wait(()=>window.OwnedForms.Length==1);
            var popup=window.OwnedForms[0];
            Grab(popup,"palette");
            ((TextBox)Field(popup,"query")).Text="toggle con";
            if(((ListBox)Field(popup,"results")).Items.Count!=1) throw new Exception("Search failed");
            Call(popup,"Accept");
            var split=(SplitContainer)Field(window,"workspace");
            if(!split.Panel2Collapsed) throw new Exception("Console toggle did not work");
            Call(window,"ToggleConsole");
            foreach(int mode in new[]{0,1,2}) {
                Call(window,"Browse",mode);
                Wait(()=>window.OwnedForms.Length==1);
                popup=window.OwnedForms[0];
                if(mode==0){
                    var search=(TextBox)Field(popup,"query");
                    var results=(ListBox)Field(popup,"results");
                    if(results.Items.Count!=48)throw new Exception("Example count");
                    Grab(popup,"examples");
                    foreach(var topic in new[]{"Start here","Play","Logic","Data","Math","Projects"}){
                        search.Text=topic;
                        if(results.Items.Count!=6)throw new Exception("Example group "+topic);
                    }
                    search.Text="flashcards.kaze";
                    if(results.Items.Count!=1 || !((RichTextBox)Field(popup,"preview")).Text.Contains("Show answer"))throw new Exception("Example preview");
                    Call(popup,"Accept");
                    var example=Field(window,"active");
                    if(!((RichTextBox)Field(example,"Editor")).Text.StartsWith("+ windows"))throw new Exception("Wrong example opened");
                    Call(window,"CloseDoc",example);
                    Call(window,"Browse",0);
                    Wait(()=>window.OwnedForms.Length==1);
                    popup=window.OwnedForms[0];
                    Console.WriteLine("Example picker passed");
                }
                ((TextBox)Field(popup,"query")).Text=new[]{"functions.kaze","median","pointer"}[mode];
                Application.DoEvents();
                if(((ListBox)Field(popup,"results")).Items.Count<1) throw new Exception("Content search failed");
                Grab(popup,"page"+mode);
                if(mode==1) {
                    string previous=code.Text;
                    Call(popup,"Accept");
                    if(!code.Text.Contains("+ math stats")) throw new Exception("Library insert failed");
                    code.Text=previous;
                } else popup.Close();
            }
            var gutter=(Control)Field(window,"gutter");
            Call(gutter,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,8,7,0));
            if(!code.SelectedText.StartsWith(">> Print the first")) throw new Exception("Gutter selection failed");
            code.Select(0,0);
            int before=split.SplitterDistance;
            var divider=split.SplitterRectangle;
            Call(split,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,divider.Left+1,divider.Top+10,0));
            split.GetType().GetField("origin",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(split,Cursor.Position.X-32);
            Call(split,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,divider.Left+33,divider.Top+10,0));
            if(split.SplitterDistance!=before+32) throw new Exception("Live resize failed");
            Call(split,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,divider.Left+33,divider.Top+10,0));
            split.SplitterDistance=before;
            Call(window,"Zoom",1f);
            if(!((Button)Field(window,"zoomLabel")).Text.StartsWith("13")) throw new Exception("Zoom failed");
            Call(window,"Zoom",-1f);
        }
        string prior=code.Text;
        code.Focus();
        Action<string,string> check=(source,expected)=>{
            code.Text=source; code.Select(source.Length,0);
            Call(code,"Offer",false);
            var menu9=(Form)Field(code,"suggestions");
            if(!menu9.Visible)throw new Exception("No menu: "+source);
            Grab(menu9,"suggest");
            Call(menu9,"HandleKey",Keys.Tab);
            if(!code.Text.EndsWith(expected))throw new Exception(code.Text+" expected "+expected);
        };
        check("+ math lis","+ math lists");check("set score 4\nprint sco","score");
        check("+ math\nprint sq","sqrt()");
        check("fn twice(n) { return n*2 }\nprint twi","twice()");
        check("print score endl\nprint sc","print score endl");
        code.Text=prior;code.Select(0,0);
        Console.WriteLine("Suggestion tests passed");
        code.Text="set score 7\nscore += 2\nprint score endl";
        code.Select(code.Text.IndexOf("score +"),0);
        Call(window,"ToggleBreak");
        Call(window,"Debug",false);
        Wait(()=>(bool)Field(window,"paused"));
        if(!output.Text.Contains("score = 7"))throw new Exception("variable watch "+output.Text);
        Call(window,"Debug",true);
        Wait(()=>output.Text.Contains("score = 9"));
        Call(window,"Debug",false);
        Wait(()=>Field(window,"stop")==null);
        Call(window,"ToggleBreak");
        window.GetType().GetField("profileNext",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(window,true);Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        if(!output.Text.Contains("Allocated B"))throw new Exception("profile "+output.Text);
        code.Text="print missingVariable";
        Wait(()=>(int)Field(code,"ProblemLine")==1);
        code.Text="if true {\nprint 1\nprint 2\n}\nprint 3";
        Call(code,"FormatSource");
        if(!code.Text.Contains("    print 1"))throw new Exception("format");
        code.Select(0,0); var full=code.Text;
        Call(code,"Fold");Call(code,"Fold");
        if(code.Text!=full)throw new Exception("fold lost text");
        Console.WriteLine("Studio checks passed.");
        code.Text=prior;code.Select(0,0);Call(window,"Run");Wait(()=>Field(window,"stop")==null);
        var tabs=(FlowLayoutPanel)Field(window,"tabs");
        foreach (var name in new[]{"tools","consoleBar","tabs"}) {
            var bar=(Panel)Field(window,name);
            foreach(Control item in bar.Controls) {
                if (!item.Visible) continue;
                if (!bar.ClientRectangle.Contains(item.Bounds)) throw new Exception(item.Text+" outside "+name);
                if (TextRenderer.MeasureText(item.Text,item.Font).Width>item.Width) throw new Exception(item.Text+" too narrow");
                foreach(Control other in bar.Controls) if(other.Visible && other!=item && item.Bounds.IntersectsWith(other.Bounds)) throw new Exception("Overlap in "+name);
            }
        }
        var tools=(Panel)Field(window,"tools");
        var options=tools.Controls.OfType<Button>().Single(b=>b.AccessibleName=="Save options");
        options.PerformClick();
        Application.DoEvents();
        var menu=(ContextMenuStrip)Field(window,"saveMenu");
        if (!menu.Visible || !menu.Items[0].Text.StartsWith("Save As")) throw new Exception("Missing Save As");
        menu.Close();
        var initial=window.Size;
        var fileName="My long project name with primes and loops.kaze";
        Call(window,"Add",fileName,"print 42",null);
        var longDoc=Field(window,"active");
        window.Width=window.MinimumSize.Width;
        Application.DoEvents();
        Grab(window,"compact");
        var label=tabs.Controls.OfType<Button>().First(btn=>btn.Tag==longDoc);
        if(label.Text.Replace("\n","")!=fileName || label.Width>tabs.Width || label.Height<TextRenderer.MeasureText(label.Text,label.Font).Height) throw new Exception("Full name did not fit");
        ((Button)Field(window,"moreFiles")).PerformClick();
        Application.DoEvents();
        var fileMenu=(ContextMenuStrip)Field(window,"fileMenu");
        if (!fileMenu.Visible || fileMenu.Items.Count!=2) throw new Exception("No file overflow menu.");
        fileMenu.Items[0].PerformClick();
        Application.DoEvents();
        if (Field(window,"active")==longDoc) throw new Exception("Tab switch failed.");
        Call(window,"CloseDoc",longDoc);
        window.Size=initial;
        if(variant!="Kaze") { window.Close(); return 0; }
        if (!output.Text.Contains("29")) return 1;
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        Console.WriteLine("Repeated run: "+output.Text);
        if (!output.Text.Contains("29")) return 6;
        string original=code.Text;
        Action<char> type=ch=>SendMessage(code.Handle,0x102,new IntPtr((int)ch),new IntPtr(1));
        foreach (var pair in new[]{"()","[]","{}","\"\""}) {
            code.Text="";
            type(pair[0]);
            if(code.Text!=pair || code.SelectionStart!=1) throw new Exception("Pair failed "+code.Text);
            type(pair[1]);
            if(code.Text!=pair || code.SelectionStart!=2) throw new Exception("Skip failed "+code.Text);
            code.Select(1,0); type('\b');
            if(code.Text!="") throw new Exception("Backspace failed "+code.Text);
            code.Text="sample"; code.SelectAll(); type(pair[0]);
            if(code.Text!=pair[0]+"sample"+pair[1]) throw new Exception("Wrap failed");
        }
        code.Text=">> "; code.Select(3,0); type('(');
        if(code.Text!=">> (") throw new Exception("Comment failed");
        window.BeginInvoke(new Action(delegate {
            var prompt=Form.ActiveForm;
            if(prompt==null || prompt==window) prompt=Application.OpenForms.Cast<Form>().Last();
            Grab(prompt,"close");
            prompt.Controls.OfType<Button>().Single(b=>b.Text=="Cancel").PerformClick();
        }));
        window.Close();
        if(window.IsDisposed || code.Text!=">> (") throw new Exception("Cancel failed");
        Console.WriteLine("All pair and close checks passed");
        code.Text="set ct x 5\nset x 0";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        Console.WriteLine(output.Text);
        if (!output.Text.Contains("Line 2")) return 2;
        code.Text="function doubleScore(score) {\n    return score * 2\n}\n\nset points 21\nprint doubleScore(point) endl";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        Console.WriteLine(output.Text);
        if(!output.Text.Contains("Did you mean 'points'?") || !output.Text.Contains("Line 6")) return 7;
        Call(code,"Highlight");
        Grab(window,"error");
        int where=output.Text.IndexOf("Unknown variable");
        var spot=output.GetPositionFromCharIndex(where);
        typeof(Control).GetMethod("OnMouseClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(output,new object[]{new MouseEventArgs(MouseButtons.Left,1,spot.X+1,spot.Y+2,0)});
        if(code.SelectedText!="point") throw new Exception("Jump failed: "+code.SelectedText);
        code.Text="function divide(x) {\n    return 12 / x\n}\nprint divide(0)";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        Console.WriteLine(output.Text);
        if(!output.Text.Contains("Line 2") || !output.Text.Contains("called on line 4")) return 8;
        code.Text="set nums [1,2,3]\nprint nums[3]";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        if(!output.Text.Contains("0 to 2")) return 9;
        code.Text="function answer() { print 5 endl }\nprint answer()*2";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        if(!output.Text.Contains("return 5")) return 10;
        code.Text="input name \"Name? \"\nprint name endl";
        Call(window,"Run");
        var input=(TextBox)Field(window,"input");
        Wait(()=>input.Visible);
        input.Text="Tester";
        typeof(Control).GetMethod("OnKeyDown",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(input,new object[]{new KeyEventArgs(Keys.Enter)});
        Wait(()=>Field(window,"stop")==null);
        Console.WriteLine(output.Text);
        if (!output.Text.Contains("Tester\nTester")) return 3;
        code.Text="while true {\n}\n";
        Call(window,"Run");
        Thread.Sleep(120);
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        if (!output.Text.Contains("Stopped")) return 4;
        code.Text="+ time\nprint \"started\" endl\nwait(60000)";
        Call(window,"Run");
        Wait(()=>output.Text.Contains("started"));
        var elapsed=Stopwatch.StartNew();
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        Console.WriteLine("Wait stopped within "+elapsed.ElapsedMilliseconds+" ms");
        code.Text="i from 1 80000 {\n print \"abcdefghi\" endl\n}\nprint \"END\" endl";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        var stream=Field(window,"history") as FileStream;
        if(stream==null || stream.Length<800000 || !output.Text.Contains("END")) throw new Exception("Long console failed: "+output.Text.Substring(0,100));
        Console.WriteLine("Saved "+stream.Length+" bytes");
        code.Text="";
        for(int i=0;i<20;i++) type('\b');
        if(code.Text!="") throw new Exception("Backspace failed");
        code.Text=original;
        string file=Path.GetFullPath("work/test file.kaze");
        File.WriteAllText(file,"print 7 endl");
        Call(window,"OpenFiles",(object)new[]{file});
        var doc=Field(window,"active");
        var editor=(RichTextBox)Field(doc,"Editor");
        editor.Text="print 8 endl";
        Call(window,"Save",doc,false);
        if(File.ReadAllText(file)!="print 8 endl") return 5;
        editor.Text="+ files\nprint filesFolder() endl";
        Call(window,"Run");
        Wait(()=>Field(window,"stop")==null);
        if (!output.Text.Contains(Path.GetDirectoryName(file))) return 11;
        editor.Text="print 8 endl";
        Call(window,"Save",doc,false);
        editor.Text=File.ReadAllText("work/native/counter.kaze");
        for(int pass=0;pass<2;pass++) {
            Call(window,"Run");
            Wait(()=>Application.OpenForms.Cast<Form>().Any(f=>f.Text=="Counter"));
            Call(window,"Run");
            Wait(()=>Field(window,"stop")==null);
            if(!output.Text.Contains("Stopped") || Application.OpenForms.Cast<Form>().Any(f=>f.Text=="Counter")) return 12;
        }
        Console.WriteLine("Desktop Stop and cached rerun passed.");
        editor.Text="print 8 endl";
        Call(window,"Save",doc,false);
        window.Close();
        Console.WriteLine("All UI checks passed.");
        return 0;
    }
}








using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

[assembly: AssemblyTitle("Kaze")]
[assembly: AssemblyProduct("Kaze IDE")]

static class Program {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int id,uint flags,IntPtr a,IntPtr b);
    static void Register() {
        string exe=Application.ExecutablePath;
        var folder=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Kaze"));
        string fileIcon=Path.Combine(folder.FullName,"KazeFile.ico");
        using (var data=Resources.Open("KazeFile.ico"))
        using (var target=File.Create(fileIcon)) data.CopyTo(target);
        using (var classes=Registry.CurrentUser.CreateSubKey(@"Software\Classes")) {
            using (var prog=classes.CreateSubKey("Kaze.Source")) {
                prog.SetValue("","Kaze source file");
                using (var icon=prog.CreateSubKey("DefaultIcon")) icon.SetValue("","\""+fileIcon+"\",0");
                using (var command=prog.CreateSubKey(@"shell\open\command")) command.SetValue("","\""+exe+"\" \"%1\"");
            }
            foreach (string extension in new[]{".kaze",".kz"})
            using (var ext=classes.CreateSubKey(extension)) {
                ext.SetValue("","Kaze.Source");
                using (var choices=ext.CreateSubKey("OpenWithProgids")) choices.SetValue("Kaze.Source","");
            }
        }
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
    }
    [STAThread]
    static int Main(string[] args) {
        try {
            if(args.Length==1 && args[0]=="packages"){Console.WriteLine(String.Join("\n",Project.Installed()));return 0;}
            if(args.Length==2 && args[0]=="update"){try{Project.Update(args[1]);Console.WriteLine("Package updated");return 0;}catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}}
            if(args.Length==2 && args[0]=="publish"){try{Project.Publish(args[1]);Console.WriteLine("Published "+args[1]);return 0;}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
            if(args.Length>0 && args[0]=="--build"){
                try {
                    if(args.Length!=3)throw new Exception("Use Kaze --build program.kz output.exe");
                    if(File.Exists(args[2]))throw new Exception("Choose a new file name.");
                    var code=Project.Expand(File.ReadAllText(args[1]),args[1]);
                    new Compiler(new Runtime(s=>{},()=>""),code).Validate();
                    Export.Package(code,args[2],true);
                    Console.WriteLine("Built "+Path.GetFullPath(args[2]));return 0;
                }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
            }
            if(args.Length==2 && args[0]=="install"){try{Project.Install(args[1]);Console.WriteLine("Installed in "+Project.Packages);return 0;}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
            if (args.Length==1 && args[0]=="--register") { Register(); return 0; }
            if(args.Length>0 && args[0]=="--native") {
                var rt=new Runtime(Console.Write,Console.ReadLine);
                try {
                    if(args.Length!=3) throw new Exception("Use Kaze --native program.kz output.exe");
                    var cpp=Native.Generate(rt,Project.Expand(File.ReadAllText(args[1]).Replace("\r\n","\n"),args[1]));
                    Native.Build(cpp,args[2],Native.FindCompiler(),false);
                    Console.WriteLine("Built "+Path.GetFullPath(args[2])); return 0;
                } catch(Exception e) { Console.Error.WriteLine("Line "+rt.Line+" - "+e.Message); return 1; }
            }
            if(args.Length==1 && args[0]=="--version"){Console.WriteLine(Release.Title);return 0;}
            if(args.Length==1 && args[0]=="--info") {
                Console.WriteLine(Release.Title+" | SIMD double lanes "+Runtime.SimdWidth()+" | Native compiler "+(Native.FindCompiler()??"not configured")); return 0;
            }
            if (args.Length==2 && args[0]=="--run") {
                Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
                var rt=new Runtime(Console.Write,Console.ReadLine);
                rt.SetSource(args[1]);
                string code="";
                try { code=File.ReadAllText(args[1]).Replace("\r\n","\n"); code=Project.Expand(code,args[1]); new Compiler(rt,code).Compile()(rt); return 0; }
                catch (Exception e) {
                    var d=new Diagnostic(e,rt.Line,args[1],code);
                    Console.Error.WriteLine(d.Location+"\n"+d.Message+"\n"+d.Code);
                    if(d.Marker!=null)Console.Error.WriteLine(d.Marker);
                    if(d.Hint!=null)Console.Error.WriteLine("Try this\n"+d.Hint);
                    return 1;
                }
            }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new KazeWindow(args));
            return 0;
        } catch (Exception ex) {
            if (args.Contains("--register")) { Console.Error.WriteLine(ex.Message); return 1; }
            MessageBox.Show(ex.Message,"Kaze");
            return 1;
        }
    }
}

sealed partial class KazeWindow : Form {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern bool ShutdownBlockReasonCreate(IntPtr window,string reason);
    [DllImport("user32.dll")] static extern bool ShutdownBlockReasonDestroy(IntPtr window);
    bool reasonRegistered,endingSession;
    void RefreshShutdownReason(){
        if(!IsHandleCreated || IsDisposed || Disposing)return;
        bool dirty=files.Any(d=>d.Dirty);
        if(dirty==reasonRegistered)return;
        if(dirty)reasonRegistered=ShutdownBlockReasonCreate(Handle,"Kaze has unsaved changes. Cancel and save your files first.");
        else if(ShutdownBlockReasonDestroy(Handle))reasonRegistered=false;
    }
    protected override void OnHandleDestroyed(EventArgs e){
        if(reasonRegistered && IsHandleCreated)ShutdownBlockReasonDestroy(Handle);
        reasonRegistered=false;
        base.OnHandleDestroyed(e);
    }
    protected override void WndProc(ref Message m){
        const int WM_QUERYENDSESSION=0x11,WM_ENDSESSION=0x16;
        if(m.Msg==WM_QUERYENDSESSION){
            // Respond immediately. A modal save dialog here can hang behind Windows.
            m.Result=files.Any(d=>d.Dirty)?IntPtr.Zero:new IntPtr(1);
            return;
        }
        if(m.Msg==WM_ENDSESSION){
            endingSession=m.WParam!=IntPtr.Zero;
            if(!endingSession){m.Result=IntPtr.Zero;return;}
            if(stop!=null)stop.Cancel();
            SaveDrafts(false);
            SaveTabs();
        }
        base.WndProc(ref m);
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    readonly List<Document> files=new List<Document>();
    Document active;
    readonly CommandBar tools,consoleBar;
    readonly ContextMenuStrip saveMenu=new ContextMenuStrip(),fileMenu=new ContextMenuStrip();
    Button moreFiles;
    readonly Panel editor=new Panel(),terminal=new Panel(),statusBar=new Panel();
    readonly int buttonHeight,tabHeight;
    int Px(int units) { return (int)Math.Round(units*Font.Height/16.0); }
    readonly FlowLayoutPanel tabs=new FlowLayoutPanel();
    readonly Gutter gutter=new Gutter();
    readonly LiveSplit workspace=new LiveSplit();
    // Keep the display quiet even when RichEdit recreates its window.
    // The rolling window and on-disk history below manage the output size.
    sealed class OutputBox : RichTextBox {
        const int EM_SETEDITSTYLE=0x400+204, SES_ALLOWBEEPS=0x100;
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
        public OutputBox() { MaxLength=int.MaxValue; }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            SendMessage(Handle,EM_SETEDITSTYLE,IntPtr.Zero,(IntPtr)SES_ALLOWBEEPS);
        }
    }
    readonly RichTextBox output=new OutputBox();
    readonly TextBox input=new TextBox();
    readonly Label state=new Label(),place=new Label();
    readonly ActionButton run,copy,dock,zoomLabel;
    readonly System.Windows.Forms.Timer copyTimer=new System.Windows.Forms.Timer { Interval=1100 };
    float size=12;
    CancellationTokenSource stop;
    TaskCompletionSource<string> reply;
    Diagnostic diagnostic;
    int errorStart;
    Document errorDoc;
    string errorSource;

    readonly ToolTip tips=new ToolTip();
    public KazeWindow(string[] args) : this(args,null) {}
    internal KazeWindow(string[] args,string sessionFolder) {
        if(sessionFolder!=null)storage=sessionFolder;
        SuspendLayout();
        Font=Look.Mono(10);
        BackColor=Look.Edge; ForeColor=Look.Light;
        StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;
        var screen=Screen.PrimaryScreen.WorkingArea;
        Size=new Size(Math.Min(screen.Width,Px(1220)),Math.Min(screen.Height,Px(800)));
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        KeyPreview=true;
        AllowDrop=true;
        DragEnter+=(s,e)=>{ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
        DragDrop+=(s,e)=>OpenFiles((string[])e.Data.GetData(DataFormats.FileDrop));

        buttonHeight=Math.Max(Px(34),Font.Height+10);
        tabHeight=buttonHeight+Px(7);
        tools=new CommandBar(Px(16),buttonHeight+Px(22),buttonHeight);
        tools.SuspendLayout();
        var logo=new PictureBox { Image=KazeMark.Render(Px(27)),SizeMode=PictureBoxSizeMode.CenterImage,Width=Px(31) };
        tools.Add(logo);
        var brand=Caption("KAZE",16,Look.Light);
        brand.Font=Look.Mono(16,true);
        brand.Width=Look.TextWidth("KAZE",brand.Font)+Px(16);
        tools.Add(brand);
        var divider=new Panel {Width=Px(22),BackColor=Look.Panel};
        divider.Paint+=(s,e)=>{ using(var pen=new Pen(Look.Edge))
            e.Graphics.DrawLine(pen,divider.Width/2,Px(6),divider.Width/2,divider.Height-Px(6)); };
        tools.Add(divider);
        Tool(tools,Glyph.New,"",NewFile,"New file  ·  Ctrl+N");
        Tool(tools,Glyph.Open,"",OpenDialog,"Open file  ·  Ctrl+O");
        var save=Tool(tools,Glyph.Save,"",()=>Save(active,false),"Save  ·  Ctrl+S");
        foreach (var menu in new[]{saveMenu,fileMenu}) {
            menu.ShowImageMargin=false;
            menu.Font=Look.UI(10);
            menu.BackColor=Look.Panel;
            menu.ForeColor=Look.Light;
            menu.Renderer=new MenuColors();
        }
        tips.InitialDelay=340;
        Disposed+=delegate { saveMenu.Dispose(); fileMenu.Dispose(); tips.Dispose(); copyTimer.Dispose(); };
        saveMenu.Items.Add("Save As…    Ctrl+Shift+S",null,(s,e)=>Save(active,true));
        saveMenu.Items.Add("Export console app…",null,(s,e)=>PackageApp(true));
        saveMenu.Items.Add("Export Windows app…",null,(s,e)=>ExportApp());
        saveMenu.Items.Add("Build native console app…",null,(s,e)=>BuildNative());
        var options=Tool(tools,Glyph.Down,"",null,"Save As or export a Windows app");
        options.Click+=(s,e)=>saveMenu.Show(save,new Point(0,save.Height));
        options.AccessibleName="Save options";
        options.Width=Px(19); options.GlyphSize=Px(14);
        var search=Look.Button("",buttonHeight,()=>Browse(3));
        search.Symbol=Glyph.Search; search.GlyphSize=Px(16); search.ForeColor=Look.Muted;
        search.Font=Look.UI(9.5f); search.AccessibleName="Search commands";
        tips.SetToolTip(search,"Search commands and open files  ·  Ctrl+K");
        tools.Search=search;
        tools.Controls.Add(search);
        Tool(tools,Glyph.Examples,"Examples",()=>Browse(0),"Open an example",true);
        Tool(tools,Glyph.Library,"Libraries",()=>Browse(1),"Insert a library",true);
        Tool(tools,Glyph.Guide,"Guide",()=>Browse(2),"Language guide  ·  F1",true);
        tools.Add(new Panel {Width=Px(9)},true);
        run=Tool(tools,Glyph.Play,"Run",Run,"Run or stop  ·  Ctrl+Enter or F5",true);
        run.Width=Px(108);
        run.Shortcut="F5"; run.GlyphSize=Px(15);
        run.BackColor=Look.Coral; run.Primary=true;
        tools.ResumeLayout(true);

        workspace.Dock=DockStyle.Fill; workspace.BackColor=Look.Edge;
        workspace.Size=ClientSize; workspace.SplitterWidth=Px(6);
        workspace.SplitterDistance=(int)(ClientSize.Width*0.63);
        var left=workspace.Panel1; var right=workspace.Panel2;
        left.BackColor=right.BackColor=Look.Canvas;
        tabs.Height=tabHeight; tabs.Dock=DockStyle.Top; tabs.BackColor=Look.Panel; tabs.WrapContents=false;
        tabs.Paint+=(s,e)=>{ using(var pen=new Pen(Look.Edge)) e.Graphics.DrawLine(pen,0,tabs.Height-1,tabs.Width,tabs.Height-1); };
        tabs.ClientSizeChanged+=delegate { SizeTabs(); };
        editor.Dock=DockStyle.Fill; editor.Padding=new Padding(0,Px(14),0,0);
        gutter.Width=Px(64);
        editor.Controls.Add(gutter);
        left.Controls.Add(editor); left.Controls.Add(tabs);
        consoleBar=new CommandBar(Px(12),tabHeight,buttonHeight);
        consoleBar.SuspendLayout();
        var terminalIcon=new Panel {Width=Px(28),BackColor=Look.Panel};
        terminalIcon.Paint+=(s,e)=>Ink.Icon(e.Graphics,Glyph.Console,Look.Cyan,Px(4),(terminalIcon.Height-Px(18))/2,Px(18));
        consoleBar.Add(terminalIcon);
        consoleBar.Add(Caption("Console",10,Look.Light));
        copy=Tool(consoleBar,Glyph.Copy,"",CopyOutput,"Copy console output",true);
        copyTimer.Tick+=delegate { copyTimer.Stop(); copy.Symbol=Glyph.Copy; copy.IconColor=Color.Empty; copy.Invalidate(); };
        Tool(consoleBar,Glyph.Save,"",ExportOutput,"Save full console output",true);
        Tool(consoleBar,Glyph.Trash,"",Clear,"Clear console",true);
        dock=Tool(consoleBar,Glyph.Bottom,"",ToggleDock,"Move console to bottom or side",true);
        Tool(consoleBar,Glyph.Hide,"",ToggleConsole,"Hide console  ·  Ctrl+`",true);
        consoleBar.ResumeLayout(true);
        MinimumSize=new Size(Math.Max(Px(600),tools.MinimumRowWidth+Px(25)),Math.Min(screen.Height,Px(440)));
        workspace.Panel1MinSize=Px(210); workspace.Panel2MinSize=consoleBar.MinimumRowWidth;
        terminal.Dock=DockStyle.Fill; terminal.Padding=new Padding(Px(19),Px(14),Px(8),Px(12));
        Look.DarkScroll(output);
        output.Dock=DockStyle.Fill; output.Font=Look.Mono(size); output.BorderStyle=BorderStyle.None;
        output.ReadOnly=true; output.BackColor=Look.Canvas; output.ForeColor=Look.Light; output.DetectUrls=false;
        output.MouseClick+=(sender,e)=>{
            if (diagnostic==null || output.GetCharIndexFromPosition(e.Location)<errorStart) return;
            if(diagnostic.Origin!=null && !diagnostic.Origin.Root){
                OpenFiles(new[]{diagnostic.Origin.File});
                errorDoc=files.FirstOrDefault(d=>String.Equals(d.Path,diagnostic.Origin.File,StringComparison.OrdinalIgnoreCase));
            }
            if (!files.Contains(errorDoc) || errorDoc.Editor.Content!=errorSource) {
                state.Text="The code changed. Run again to update the error.";
                return;
            }
            SelectDoc(errorDoc);
            active.Editor.Select(diagnostic.Start,diagnostic.Length);
            active.Editor.ScrollToCaret();
        };
        input.Dock=DockStyle.Bottom; input.Font=Look.Mono(size);
        input.BackColor=Look.Panel; input.ForeColor=Look.Coral; input.Visible=false;
        input.KeyDown+=(s,e)=>{ if(e.KeyCode==Keys.Enter && reply!=null) {
            e.SuppressKeyPress=true;
            var text=input.Text;
            input.Visible=false; Append(text+"\n",Look.Coral);
            state.Text="Running"; reply.TrySetResult(text);
        }};
        terminal.Controls.Add(output); terminal.Controls.Add(input);
        right.Controls.Add(terminal); right.Controls.Add(consoleBar);
        statusBar.Dock=DockStyle.Bottom; statusBar.Height=Px(29); statusBar.BackColor=Look.Panel;
        statusBar.Font=Look.UI(9);
        state.Dock=DockStyle.Fill; state.Padding=new Padding(Px(30),0,0,0); state.TextAlign=ContentAlignment.MiddleLeft;
        state.Text="Ready"; state.ForeColor=Look.Light; state.AutoEllipsis=true;
        state.Paint+=(s,e)=>{
            using(var b=new SolidBrush(stop==null ? Look.Cyan : Look.Coral))
                e.Graphics.FillEllipse(b,Px(15),(state.Height-Px(6))/2,Px(6),Px(6));
        };
        place.Dock=DockStyle.Right; place.Width=Look.TextWidth("Ln 9999, Col 9999       UTF-8   ",statusBar.Font);
        place.TextAlign=ContentAlignment.MiddleRight;
        place.ForeColor=Look.Muted;
        statusBar.Controls.Add(state); statusBar.Controls.Add(place);
        FooterButton(Glyph.None,Release.Title,()=>Browse(2),"Open the guide",Look.TextWidth(Release.Title,statusBar.Font)+Px(26),DockStyle.Right);
        FooterButton(Glyph.Minus,"",()=>Zoom(-1),"Decrease text size  ·  Ctrl+-",Px(30),DockStyle.Right);
        zoomLabel=FooterButton(Glyph.None,"",()=>Zoom(12-size),"Reset text size",Px(52),DockStyle.Right);
        FooterButton(Glyph.Plus,"",()=>Zoom(1),"Increase text size  ·  Ctrl++",Px(30),DockStyle.Right);
        FooterButton(Glyph.Console,"Console",ToggleConsole,"Toggle console  ·  Ctrl+`",Px(100),DockStyle.Left);
        statusBar.Paint+=(s,e)=>{ using(var pen=new Pen(Look.Edge)) e.Graphics.DrawLine(pen,0,0,statusBar.Width,0); };
        Controls.Add(workspace); Controls.Add(statusBar); Controls.Add(tools);
        bool hadSession=RestoreTabs();
        if (args.Length>0) OpenFiles(args);
        bool firstLaunch=!hadSession && args.Length==0;
        if (active==null) {
            if(firstLaunch) Example("primes.kaze");
            else NewFile();
        }
        FormClosed+=delegate { if(!endingSession)SaveTabs(); CloseHistory(); };
        FormClosing+=(s,e)=> {
            if(endingSession)return;
            foreach (var f in files) if (!CanClose(f)) { e.Cancel=true; return; }
            if (stop!=null) stop.Cancel();
        };
        bool fadeIn=SystemInformation.IsMenuAnimationEnabled && !SystemInformation.HighContrast;
        if(fadeIn)Opacity=0.15;
        Shown+=delegate {
            if(fadeIn){
                var clock=Stopwatch.StartNew();
                var reveal=new System.Windows.Forms.Timer {Interval=15};
                reveal.Tick+=delegate {
                    double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/175);
                    Opacity=1-0.85*Math.Pow(1-t,3);
                    if(t>=1)reveal.Stop();
                };
                Disposed+=delegate{reveal.Dispose();};
                reveal.Start();
            }
            SetupStudio();active.Editor.Focus(); active.Editor.Highlight();
            if(firstLaunch) {
                var demo=active;
                BeginInvoke(new Action(()=>{if(active==demo && !demo.Dirty && demo.Path==null)Run();}));
            }
        };
        ResumeLayout(true);
    }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        RefreshShutdownReason();
        int dark=1,sharp=1,black=ColorTranslator.ToWin32(Look.Panel);
        try { DwmSetWindowAttribute(Handle,20,ref dark,4); DwmSetWindowAttribute(Handle,33,ref sharp,4); DwmSetWindowAttribute(Handle,35,ref black,4); }
        catch (DllNotFoundException) {}
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        switch (key) {
            case Keys.F12:Definition();return true;
            case Keys.F2:Rename();return true;
            case Keys.F6: Debug(false);return true;
            case Keys.F10: Debug(true);return true;
            case Keys.F9: ToggleBreak();return true;
            case Keys.F7: if(stop==null){profileNext=true;Run();}return true;
            case Keys.Control|Keys.Shift|Keys.O:OpenFolder();return true;
            case Keys.Control|Keys.B:if(explorer==null)OpenFolder();else explorer.Visible=!explorer.Visible;return true;
            case Keys.Control|Keys.H:case Keys.Control|Keys.F: FindPanel();return true;
            case Keys.Control|Keys.Shift|Keys.F:active.Editor.FormatSource();return true;
            case Keys.Control|Keys.M:active.Editor.Fold();return true;
            case Keys.Control|Keys.Oemcomma:Settings();return true;
            case Keys.Escape: if(stop!=null) { stop.Cancel(); return true; } break;
            case Keys.Control|Keys.K: Browse(3); return true;
            case Keys.Control|Keys.Oemtilde: ToggleConsole(); return true;
            case Keys.F1: Browse(2); return true;
            case Keys.Control|Keys.S: Save(active,false); return true;
            case Keys.Control|Keys.Shift|Keys.S: Save(active,true); return true;
            case Keys.Control|Keys.N: NewFile(); return true;
            case Keys.Control|Keys.O: OpenDialog(); return true;
            case Keys.Control|Keys.W: CloseDoc(active); return true;
            case Keys.Control|Keys.Tab: SelectDoc(files[(files.IndexOf(active)+1)%files.Count]); return true;
            case Keys.Control|Keys.Enter: case Keys.F5: Run(); return true;
            case Keys.Control|Keys.Oemplus: case Keys.Control|Keys.Add: Zoom(1); return true;
            case Keys.Control|Keys.OemMinus: case Keys.Control|Keys.Subtract: Zoom(-1); return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
    void Zoom(float delta) {
        size=Math.Max(8,Math.Min(26,size+delta));
        foreach (var f in files) f.Editor.Font=Look.Mono(size);
        output.Font=Look.Mono(size); input.Font=output.Font; active.Editor.Highlight(); Position();
    }
    void ToggleDock() {
        workspace.Panel2Collapsed=false;
        workspace.Panel1MinSize=100; workspace.Panel2MinSize=100;
        bool side=workspace.Orientation==Orientation.Vertical;
        dock.Symbol=side ? Glyph.Side : Glyph.Bottom; dock.Invalidate();
        workspace.Orientation=side ? Orientation.Horizontal : Orientation.Vertical;
        workspace.Panel1MinSize=side ? 100 : Px(210);
        workspace.Panel2MinSize=side ? 100 : consoleBar.MinimumRowWidth;
        int space=side ? workspace.Height : workspace.Width;
        workspace.SplitterDistance=Math.Min((int)(space*0.63),space-workspace.Panel2MinSize-workspace.SplitterWidth);
        active.Editor.Highlight();
    }
    Label Caption(string text,int points,Color color) {
        var label=new Label { Text=text, ForeColor=color, Font=Look.UI(points,true),
            TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false };
        label.Width=Look.Fit(label,text,Px(6));
        return label;
    }
    ActionButton FooterButton(Glyph glyph,string name,Action action,string hint,int width,DockStyle side) {
        var b=Look.Button(name,width,action);
        b.Dock=side; b.ForeColor=Look.Muted; b.Symbol=glyph; b.GlyphSize=Px(14);
        b.Font=statusBar.Font;
        b.AccessibleName=hint;
        tips.SetToolTip(b,hint);
        statusBar.Controls.Add(b);
        return b;
    }
    ActionButton Tool(CommandBar bar,Glyph icon,string name,Action click,string hint,bool right=false) {
        var b=Look.Button(name,1,click);
        b.Symbol=icon;
        b.GlyphSize=Px(bar==consoleBar ? 16 : 18);
        b.Width=name.Length>0 ? Look.TextWidth(name,b.Font)+Px(42) : Px(bar==consoleBar ? 31 : 37);
        b.AccessibleName=name=="" ? hint : name;
        b.ForeColor=bar==consoleBar ? Look.Muted : Color.FromArgb(202,199,215);
        if (name!="" && icon!=Glyph.Play) b.IconColor=Look.Muted;
        bar.Add(b,right);
        tips.SetToolTip(b,hint);
        return b;
    }
    void ToggleConsole() {
        workspace.Panel2Collapsed=!workspace.Panel2Collapsed;
        if(!workspace.Panel2Collapsed && input.Visible) input.Focus();
        else active.Editor.Focus();
    }
    void CopyOutput() {
        if(output.TextLength==0) { state.Text="Console is empty"; return; }
        try {
            Clipboard.SetText(output.Text);
            copy.Symbol=Glyph.Check; copy.IconColor=Look.Cyan;
            copy.Invalidate(); copyTimer.Stop(); copyTimer.Start();
        } catch(ExternalException) { state.Text="Clipboard busy. Try again."; }
    }
    void NewFile() {
        int n=1;
        while (files.Any(f=>f.Name=="untitled"+n+".kaze")) n++;
        Add("untitled"+n+".kaze","",null);
    }
    void Add(string name,string code,string path,bool select=true) {
        var doc=new Document(name,code,path,size);
        files.Add(doc);LoadHistory(doc);
        doc.Editor.MouseClick+=(o,e)=>{if(e.Button==MouseButtons.Left && ModifierKeys==Keys.Control){doc.Editor.Select(doc.Editor.GetCharIndexFromPosition(e.Location),0);Definition();}};
        doc.Editor.Changed=()=>{ if (doc==active) { UpdateTitle(); Position();lint.Stop();lint.Start(); } else RefreshShutdownReason(); };
        doc.Editor.Moved=()=>{ if(doc==active) Position(); };
        if(select)SelectDoc(doc);
    }
    void Example(string name) {
        var item=files.FirstOrDefault(f=>f.Name==name && f.Path==null && !f.Dirty);
        if (item!=null) SelectDoc(item);
        else Add(name,Resources.Read(name),null);
    }
    void UpdateTitle() {
        RefreshShutdownReason();
        Text=(active.Dirty ? "* " : "")+(active.Path ?? active.Name)+"  —  Kaze";
        foreach (Control c in tabs.Controls) if (c.Tag==active) {
            string label=(active.Dirty ? "• " : "")+active.Name;
            if (c.Text.Replace("\n","")!=label) SizeTabs();
        }
    }
    static string TabName(Document file) {
        return (file.Dirty ? "• " : "")+file.Name;
    }
    void ShowFiles() {
        while (fileMenu.Items.Count>0) fileMenu.Items[0].Dispose();
        foreach (var file in files) {
            var doc=file;
            var item=fileMenu.Items.Add(TabName(doc).Replace("&","&&"),null,(s,e)=>SelectDoc(doc));
            item.ToolTipText=doc.Path ?? doc.Name;
            if (doc==active) item.ForeColor=Look.Cyan;
        }
        fileMenu.Show(moreFiles,new Point(0,moreFiles.Height));
    }
    static string WrapName(string name,Font font,int available) {
        var lines=new List<string>();
        int width=Look.TextWidth(name,font);
        while (width>available && name.Length>1) {
            int count=Math.Max(1,(int)((long)name.Length*available/width));
            while (count>1 && Look.TextWidth(name.Substring(0,count),font)>available) count--;
            int space=name.LastIndexOf(' ',count-1);
            if (space>=count/2) count=space+1;
            if (name.Length-count<6 && name.Length>6) count=name.Length-6;
            if (char.IsHighSurrogate(name[count-1]) && count>1) count--;
            lines.Add(name.Substring(0,count));
            name=name.Substring(count);
            width=Look.TextWidth(name,font);
        }
        lines.Add(name);
        return String.Join("\n",lines);
    }
    void SizeTabs() {
        if (tabs.Width<100 || moreFiles==null || moreFiles.Parent!=tabs) return;
        tabs.SuspendLayout();
        var titles=tabs.Controls.Cast<Control>().Where(c=>c.Tag is Document).ToList();
        var widths=titles.Select(c=>Look.TextWidth(TabName((Document)c.Tag),c.Font)+Px(44)).ToArray();
        int remaining=tabs.Width-Px(36);
        bool overflow=titles.Count>1 && widths.Sum()+Px(30)*titles.Count>remaining;
        moreFiles.Visible=overflow;
        if (overflow) remaining-=moreFiles.Width;
        int height=tabHeight;
        for (int i=0;i<titles.Count;i++) {
            var title=titles[i];
            var doc=(Document)title.Tag;
            var close=tabs.Controls[2*i+1];
            title.Visible=close.Visible=(!overflow || doc==active);
            title.Width=Math.Min(widths[i],Math.Max(Px(60),remaining-close.Width));
            title.Text=WrapName(TabName(doc),title.Font,title.Width-Px(44));
            if (doc==active) height+=title.Text.Count(ch=>ch=='\n')*(title.Font.Height+2);
        }
        foreach (Control item in tabs.Controls) item.Height=height;
        tabs.Height=height;
        tabs.ResumeLayout(true);
    }
    void Position() {
        var box=active.Editor;
        int line=box.GetLineFromCharIndex(box.SelectionStart);
        place.Text=String.Format("Ln {0}, Col {1}       UTF-8   ",line+1,box.SelectionStart-box.GetFirstCharIndexFromLine(line)+1);
        zoomLabel.Text=size+" pt";
        gutter.Invalidate();
    }
    void SelectDoc(Document doc) {
        editor.SuspendLayout();
        if (active!=null && active!=doc) editor.Controls.Remove(active.Editor);
        active=doc;
        if (doc.Editor.Parent!=editor) editor.Controls.Add(doc.Editor);
        doc.Editor.BringToFront(); gutter.Editor=doc.Editor;
        editor.ResumeLayout(true);
        tabs.SuspendLayout();
        while (tabs.Controls.Count>0) tabs.Controls[0].Dispose();
        moreFiles=Look.Button("",Px(36),ShowFiles);
        ((ActionButton)moreFiles).Symbol=Glyph.Down; ((ActionButton)moreFiles).GlyphSize=Px(15);
        moreFiles.ForeColor=Look.Cyan;
        tips.SetToolTip(moreFiles,"All open files");
        foreach (var file in files) {
            var f=file;
            var title=Look.Button(f.Name,1,()=>{ if (active==f) f.Editor.Focus(); else SelectDoc(f); });
            title.Tag=f;
            title.Font=Look.Mono(10,true);
            title.Symbol=Glyph.File; title.GlyphSize=Px(15); title.IconColor=Look.Cyan;
            tips.SetToolTip(title,f.Path ?? f.Name);
            var close=Look.Button("",Px(30),()=>CloseDoc(f));
            close.Symbol=Glyph.Close; close.GlyphSize=Px(14);
            close.AccessibleName="Close "+f.Name;
            if (f==doc) {
                title.AccessibleName=f.Name;
                title.ActiveTab=close.ActiveTab=true;
                title.BackColor=close.BackColor=Color.FromArgb(41,49,62);
                title.ForeColor=close.ForeColor=Look.Cyan;
            } else title.ForeColor=close.ForeColor=Look.Muted;
            tabs.Controls.Add(title); tabs.Controls.Add(close);
        }
        tabs.Controls.Add(moreFiles);
        var plus=Look.Button("",Px(36),NewFile);
        plus.Symbol=Glyph.Plus; plus.GlyphSize=Px(17); plus.ForeColor=Look.Muted;
        plus.AccessibleName="New file"; tips.SetToolTip(plus,"New file  ·  Ctrl+N");
        tabs.Controls.Add(plus);
        SizeTabs();
        tabs.ResumeLayout(true);
        fileMenu.Close();
        UpdateTitle(); Position(); doc.Editor.Focus();
        if (Visible) doc.Editor.Highlight();
    }
    DialogResult ConfirmClose(Document doc) {
        using (var dialog=new Form { Text="Kaze",FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,
            StartPosition=FormStartPosition.CenterParent,BackColor=Look.Canvas,ForeColor=Look.Light,
            AutoScaleMode=AutoScaleMode.None,KeyPreview=true }) {
            int w=Px(450),pad=Px(24);
            var logo=new PictureBox { Image=KazeMark.Render(Px(25)),Bounds=new Rectangle(pad,pad,Px(26),Px(26)) };
            var title=Caption("Save changes?",14,Look.Light);
            title.Location=new Point(pad+Px(36),pad);
            title.Height=Px(27);
            var name=new Label { Font=Look.Mono(11,true),ForeColor=Look.Cyan,UseMnemonic=false,
                AutoSize=true,MaximumSize=new Size(w-2*pad,0),Text=doc.Path ?? doc.Name,Location=new Point(pad,Px(71)) };
            int y=name.Top+name.PreferredHeight+Px(28);
            dialog.ClientSize=new Size(w,y+Px(60));
            var save=Look.Button("Save",Px(98),()=>dialog.DialogResult=DialogResult.Yes);
            save.BackColor=Look.Coral; save.Primary=true;
            var cancel=Look.Button("Cancel",Px(90),()=>dialog.DialogResult=DialogResult.Cancel);
            var discard=Look.Button("Discard",Px(98),()=>dialog.DialogResult=DialogResult.No);
            cancel.Location=new Point(pad,y);
            save.Location=new Point(w-pad-save.Width,y);
            discard.Location=new Point(save.Left-Px(10)-discard.Width,y);
            foreach (var b in new[]{save,discard,cancel}) {
                b.TabStop=true; b.Height=Px(36);
                if (b!=save) b.BackColor=Color.FromArgb(50,56,68);
            }
            var close=Look.Button("",Px(30),()=>dialog.DialogResult=DialogResult.Cancel);
            close.Symbol=Glyph.Close; close.GlyphSize=Px(17); close.AccessibleName="Cancel";
            close.Location=new Point(w-Px(44),Px(15)); close.Height=Px(30);
            dialog.Controls.AddRange(new Control[]{logo,title,name,save,cancel,discard,close});
            dialog.Paint+=(s,e)=>{ using(var edge=new Pen(Look.Cyan)) e.Graphics.DrawRectangle(edge,0,0,w-1,dialog.ClientSize.Height-1); };
            dialog.AcceptButton=save; dialog.CancelButton=cancel;
            return dialog.ShowDialog(this);
        }
    }
    bool CanClose(Document doc) {
        if (!doc.Dirty) return true;
        var choice=ConfirmClose(doc);
        return choice==DialogResult.No || (choice==DialogResult.Yes && Save(doc,false));
    }
    void CloseDoc(Document doc) {
        if (!CanClose(doc)) return;
        int i=files.IndexOf(doc);
        Forget(doc);files.Remove(doc);
        if (doc==active) { editor.Controls.Remove(doc.Editor); active=null; }
        doc.Editor.Dispose();
        if (files.Count==0) NewFile(); else SelectDoc(active ?? files[Math.Min(i,files.Count-1)]);
    }
    void OpenDialog() {
        using (var dlg=new OpenFileDialog { Filter="Kaze files|*.kaze;*.kz|All files|*.*",Multiselect=true }) {
            if (dlg.ShowDialog(this)==DialogResult.OK) OpenFiles(dlg.FileNames);
        }
    }
    static bool IsProgram(string path) {
        return path!=null && (path.EndsWith(".kaze",StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".kz",StringComparison.OrdinalIgnoreCase));
    }
    // Keep saved paths compatible with earlier sessions. Never store discarded edits.
    static string TabKey(Document doc) {
        if(doc==null)return "";
        if(doc.Path!=null)return IsProgram(doc.Path)?doc.Path:"";
        return doc.Name=="recovered.kz" ? "" : "tab:"+doc.Name;
    }
    void SaveTabs() {
        string temp=null;
        try {
            Directory.CreateDirectory(storage);
            string path=Path.Combine(storage,"tabs.txt");
            temp=Path.Combine(storage,Path.GetRandomFileName());
            var tabs=files.Select(TabKey).Where(key=>key.Length!=0);
            File.WriteAllLines(temp,new[]{TabKey(active)}.Concat(tabs));
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        } catch(IOException){} catch(UnauthorizedAccessException){}
        finally {
            if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    bool RestoreTabs() {
        string path=Path.Combine(storage,"tabs.txt");
        if(!File.Exists(path))return false;
        string[] lines;
        try { lines=File.ReadAllLines(path); }
        catch(IOException){return true;}catch(UnauthorizedAccessException){return true;}
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string file in lines.Skip(1)){
            if(!seen.Add(file))continue;
            if(file.StartsWith("tab:",StringComparison.Ordinal)){
                string name=file.Substring(4);
                if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^untitled[1-9][0-9]*\.kaze$"))
                    Add(name,"",null,false);
                else if(name.Length>5 && Resources.Read("examples.txt").Split('\n').Any(row=>row.Split('|')[0]+".kaze"==name))
                    Add(name,Resources.Read(name),null,false);
                continue;
            }
            if(!IsProgram(file)||!File.Exists(file))continue;
            string source;
            try { source=File.ReadAllText(file,new UTF8Encoding(false,true)); }
            catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
            catch(ArgumentException){continue;}
            Add(Path.GetFileName(file),source,file,false);
        }
        if(files.Count>0)SelectDoc(files.FirstOrDefault(d=>
            String.Equals(TabKey(d),lines[0],StringComparison.OrdinalIgnoreCase))??files[0]);
        return true;
    }
    void OpenFiles(string[] paths) {
        foreach (string arg in paths) try {
            string path=Path.GetFullPath(arg);
            var doc=files.FirstOrDefault(f=>String.Equals(f.Path,path,StringComparison.OrdinalIgnoreCase));
            if (doc!=null) SelectDoc(doc);
            else Add(Path.GetFileName(path),File.ReadAllText(path,new UTF8Encoding(false,true)),path);
        } catch (Exception e) { MessageBox.Show("Could not open "+arg+"\n"+e.Message,"Kaze"); }
    }
    bool Save(Document doc,bool asNew) {
        string path=doc.Path;
        if (path==null || asNew) using (var dlg=new SaveFileDialog { DefaultExt="kaze",FileName=doc.Name,Filter="Kaze files|*.kaze;*.kz|All files|*.*" }) {
            if (dlg.ShowDialog(this)!=DialogResult.OK) return false;
            path=dlg.FileName;
        }
        if(files.Any(f=>f!=doc && String.Equals(f.Path,path,StringComparison.OrdinalIgnoreCase))) {
            MessageBox.Show("This file is open in another tab.","Kaze"); return false;
        }
        string temp=Path.Combine(Path.GetDirectoryName(path),Path.GetRandomFileName());
        try {
            if (path==doc.Path && File.Exists(path) && File.ReadAllText(path).Replace("\r\n","\n").Replace('\r','\n')!=doc.Saved &&
                MessageBox.Show("The file changed on disk. Overwrite it?","Kaze",MessageBoxButtons.YesNo)!=DialogResult.Yes) return false;
            using (var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))
            using (var writer=new StreamWriter(stream,new UTF8Encoding(false))) writer.Write(doc.Editor.Content);
            if (File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
            if(doc.Path==path)Remember(path,doc.Saved,doc.Editor.Content);
            doc.Saved=doc.Editor.Content; doc.Path=path; doc.Name=Path.GetFileName(path);
            SelectDoc(doc); state.Text="Saved "+doc.Name;
            return true;
        } catch(Exception e) { MessageBox.Show("Could not save file.\n"+e.Message,"Kaze"); return false; }
        finally { try { if (File.Exists(temp)) File.Delete(temp); } catch (IOException) {} }
    }

    FileStream history;
    bool historyFailed;
    const int WindowChars=120000;
    void CloseHistory() {
        if (history!=null) history.Dispose();
        history=null;
        historyFailed=false;
    }
    void SaveHistory(string text) {
        if(historyFailed || (history==null && output.TextLength+text.Length<=WindowChars)) return;
        try {
            if(history==null) {
                history=new FileStream(Path.GetTempFileName(),FileMode.Open,FileAccess.ReadWrite,FileShare.Read,
                    65536,FileOptions.DeleteOnClose);
                var previous=Encoding.UTF8.GetBytes(output.Text);
                history.Write(previous,0,previous.Length);
            }
            var bytes=Encoding.UTF8.GetBytes(text);
            history.Write(bytes,0,bytes.Length);
        } catch(IOException) {
            historyFailed=true;
            state.Text="Disk full or unavailable. Output stopped.";
            if(stop!=null) stop.Cancel();
        }
    }
    void ExportOutput() {
        using(var dialog=new SaveFileDialog { Filter="Text file|*.txt",FileName="kaze-output.txt" }) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            try {
                using(var destination=new FileStream(dialog.FileName,FileMode.Create,FileAccess.Write)) {
                    if(history==null) {
                        var bytes=Encoding.UTF8.GetBytes(output.Text);
                        destination.Write(bytes,0,bytes.Length);
                    } else {
                        history.Flush();
                        history.Position=0;
                        try { history.CopyTo(destination); }
                        finally { history.Seek(0,SeekOrigin.End); }
                    }
                }
                state.Text="Console output saved";
            } catch(Exception error) { state.Text=error.Message; }
        }
    }

    int writeAt=-1,programStart;
    void Clear() { writeAt=-1; CloseHistory(); output.Clear(); CodeBox.SetSpacing(output); diagnostic=null; errorDoc=null; errorSource=null; output.Cursor=Cursors.IBeam; }
    void Append(string text,Color color) {
        if (text.Length==0) return;
        if(writeAt>=0 && history==null && output.TextLength+text.Length<=WindowChars){
            var parts=text.Replace("\r\n","\n").Split('\n');
            for(int i=0;i<parts.Length;i++){
                string current=output.Text;
                int end=current.IndexOf('\n',writeAt);if(end<0)end=current.Length;
                output.Select(writeAt,Math.Min(end-writeAt,parts[i].Length));
                output.SelectionColor=color;output.SelectedText=parts[i];writeAt+=parts[i].Length;
                if(i+1<parts.Length){
                    int next=output.Text.IndexOf('\n',writeAt);
                    if(next<0){output.AppendText("\n");writeAt=output.TextLength;}
                    else writeAt=next+1;
                }
            }
            output.ScrollToCaret();return;
        }
        writeAt=-1;
        SaveHistory(text);
        if (history!=null && output.TextLength+text.Length>WindowChars) {
            int keep=Math.Max(0,WindowChars/2-text.Length);
            int remove=Math.Max(0,output.TextLength-keep);
            // RichEdit rejects clearing a selection while read-only. This
            // happens synchronously on the UI thread, between input events.
            if(remove==output.TextLength)output.Clear();
            else if(remove>0) {
                output.ReadOnly=false;
                try {
                    output.Select(0,remove);
                    output.SelectedText="";
                } finally { output.ReadOnly=true; }
            }
            errorStart=Math.Max(0,errorStart-remove);
            if(text.Length>WindowChars) text=text.Substring(text.Length-WindowChars);
        }
        int start=output.TextLength;
        output.AppendText(text);
        output.Select(start,output.TextLength-start);
        output.SelectionColor=color;
        output.Select(output.TextLength,0);
        output.ScrollToCaret();
    }
    void ShowError(Document doc,string source,int line,Exception error) {
        diagnostic=new Diagnostic(error,line,doc.Name,source);
        errorDoc=doc;
        errorSource=diagnostic.Origin==null?source:diagnostic.Origin.Text;
        if(!output.Text.EndsWith("\n\n")) Append("\n",Look.Light);
        errorStart=output.TextLength;
        Append("ERROR   ",Look.Coral);
        Append("Line "+diagnostic.Line+"\n",Look.Light);
        Append((diagnostic.Origin!=null&&!diagnostic.Origin.Root?Path.GetFileName(diagnostic.Origin.File):doc.Name)+"   ·   Click to open this line\n",Look.Muted);
        if(diagnostic.Caller!=null) Append(diagnostic.Caller+"\n",Look.Muted);
        Append("\n"+diagnostic.Message+"\n",Look.Light);
        if(diagnostic.Code.Length>0) {
            string code=diagnostic.Code;
            Append("\n",Look.Light);
            if(diagnostic.Marker!=null) {
                int start=diagnostic.Marker.IndexOf('^');
                int count=Math.Min(code.Length-start,diagnostic.Length);
                Append(code.Substring(0,start),Look.Cyan);
                Append(code.Substring(start,count),Look.Coral);
                Append(code.Substring(start+count)+"\n",Look.Cyan);
                if(Look.TextWidth(code,output.Font)<output.ClientSize.Width-10)
                    Append(diagnostic.Marker+"\n",Look.Coral);
            } else Append(code+"\n",Look.Cyan);
        }
        if(!String.IsNullOrEmpty(diagnostic.Hint)) {
            Append("\nTry this\n",Look.Cyan);
            Append(diagnostic.Hint+"\n",Look.Light);
        }
        output.Select(errorStart,0);
        output.ScrollToCaret();
        state.Text="Click the error to go to line "+diagnostic.Line;
        output.Cursor=Cursors.Hand;
    }
    async void BuildNative() {
        var doc=active;
        string source=doc.Editor.Content,cpp;
        var check=new Runtime(s=>{},()=>"");
        try { source=Project.Expand(source,doc.Path);cpp=Native.Generate(check,source); }
        catch(Exception ex) {
            if(stop!=null) { MessageBox.Show(this,ex.Message,"Native build"); return; }
            workspace.Panel2Collapsed=false; Clear(); ShowError(doc,source,check.Line,ex); return;
        }
        string compiler=Native.FindCompiler();
        if(compiler==null) using(var choose=new OpenFileDialog { Title="Select the Clang C++ compiler (MinGW x64)", Filter="Clang C++|clang++.exe" }) {
            if(choose.ShowDialog(this)!=DialogResult.OK) return;
            compiler=choose.FileName;
        }
        using(var dialog=new SaveFileDialog {Filter="Native console app|*.exe",DefaultExt="exe",FileName=Path.GetFileNameWithoutExtension(doc.Name)+".exe"}) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            string path=dialog.FileName;
            state.Text="Compiling "+Path.GetFileName(path);
            try {
                await Task.Run(()=>Native.Build(cpp,path,compiler,true));
                if(!IsDisposed && stop==null) state.Text="Built "+path;
            } catch(Exception e) {
                if(!IsDisposed) {state.Text="Build failed";MessageBox.Show(this,e.Message,"Native build");}
            }
        }
    }
    void ExportApp() { PackageApp(false); }
    async void PackageApp(bool console) {
        var doc=active;
        string source=doc.Editor.Content;
        var check=new Runtime(s=>{},()=>"");
        try { source=Project.Expand(source,doc.Path);if(console)new Compiler(check,source).Validate();else Export.Validate(check,source); }
        catch(Exception ex) {
            if(stop!=null) { MessageBox.Show(this,ex.Message,"Export"); return; }
            workspace.Panel2Collapsed=false; Clear(); ShowError(doc,source,check.Line,ex); return;
        }
        using(var dialog=new SaveFileDialog { Filter="Windows app|*.exe",DefaultExt="exe",FileName=Path.GetFileNameWithoutExtension(doc.Name)+".exe" }) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            string path=dialog.FileName;
            state.Text="Building "+Path.GetFileName(path);
            try {
                await Task.Run(()=>Export.Package(source,path,console,customIcon));
                if(!IsDisposed && stop==null) state.Text="Exported "+path;
            } catch(Exception e) {
                if(!IsDisposed) { state.Text="Export failed"; MessageBox.Show(this,e.Message,"Export"); }
            }
        }
    }
    async void Run() {
        if (stop!=null) { stop.Cancel(); state.Text="Stopping"; return; }
        var doc=active;
        string source=doc.Editor.Content;
        bool inspect=debugNext;var meter=profileNext?new Meter():null;debugNext=profileNext=false;
        var points=doc.Editor.Breaks.ToArray();
        Color ink=Look.Light;
        workspace.Panel2Collapsed=false;
        Clear(); Append("$ kaze "+doc.Name+"\n\n",Look.Cyan);
        programStart=output.TextLength;
        stop=new CancellationTokenSource();
        var token=stop.Token;
        run.Symbol=Glyph.Stop; run.Text="Stop"; state.Text="Running";
        var buffer=new StringBuilder();
        var sinceFlush=Stopwatch.StartNew();
        Action flush=()=>{
            if(buffer.Length==0) return;
            string portion=buffer.ToString();
            buffer.Clear();
            token.ThrowIfCancellationRequested();
            Invoke(new Action(()=>{ if(!token.IsCancellationRequested) Append(portion,ink); }));
            sinceFlush.Restart();
        };
        var rt=new Runtime(s=>{
            token.ThrowIfCancellationRequested();
            buffer.Append(s);
            if(buffer.Length>=65536 || sinceFlush.ElapsedMilliseconds>=60) flush();
        },()=>{
            flush();
            var waiting=new TaskCompletionSource<string>();
            BeginInvoke(new Action(()=>{
                reply=waiting; input.Text=""; input.Visible=true; input.Focus();
                state.Text="Waiting for input";
            }));
            using (token.Register(()=>waiting.TrySetCanceled())) return waiting.Task.GetAwaiter().GetResult();
        });
        rt.Cancel=token;
        rt.SetSource(doc.Path);
        rt.Flush=flush;
        rt.ColorOutput=name=>{Color c=Color.FromName(name);if(name!=""&&!c.IsKnownColor)throw new Exception("Use a color name like Cyan.");ink=name==""?Look.Light:c;};
        rt.MoveCursor=(column,row)=>{Invoke(new Action(()=>{if(history!=null||column<0||row<0)return;
            int index=output.GetFirstCharIndexFromLine(output.GetLineFromCharIndex(programStart)+row);
            if(index>=programStart){int end=output.Text.IndexOf('\n',index);if(end<0)end=output.TextLength;writeAt=index+Math.Min(column,end-index);}}));};
        if(inspect)rt.Watch=(ln,names,vals)=>{
            var origin=Project.Locate(source,ln);
            if(origin!=null)ln=origin.Line(ln);
            if(stepping||(origin==null||origin.Root)&&points.Contains(ln)){
                flush();Inspect(doc,ln,names,vals,token,origin);
            }
        };
        if(meter!=null)rt.Profile=meter.Hit;
        var elapsed=Stopwatch.StartNew();
        try {
            await Task.Run(()=>{
                // Reuse the instructions while giving every run fresh variables and I/O.
                source=Project.Expand(source,doc.Path);
                if(inspect || meter!=null){
                    new Compiler(rt,source).Compile()(rt);
                    if(meter!=null)buffer.Append(meter.Report());
                    return;
                }
                if (doc.CompiledSource!=source) {
                    doc.Compiled=new Compiler(rt,source).Compile();
                    doc.CompiledSource=source;
                }
                token.ThrowIfCancellationRequested();
                doc.Compiled(rt);
                token.ThrowIfCancellationRequested();
            },token);
            if (IsDisposed) return;
            Append(buffer.ToString(),ink);
            writeAt=-1;
            string duration=elapsed.Elapsed.TotalMilliseconds.ToString("0.#");
            Append("\n✓ ",Look.Coral);
            Append("Finished in "+duration+" ms\n",Look.Muted);
            state.Text=history==null ? "Ready" : "Showing recent output · Save for full log";
        } catch(OperationCanceledException) { if (!IsDisposed) { writeAt=-1; Append("\nStopped\n",Look.Coral); state.Text="Stopped"; } }
        catch(Exception ex) {
            if (IsDisposed) return;
            if (historyFailed) { state.Text="Output storage error"; return; }
            Append(buffer.ToString(),ink);
            writeAt=-1;
            if (rt.FailedFunction!=null) {
                ex.Data["function"]=rt.FailedFunction;
                ex.Data["caller"]=rt.Caller;
            }
            ShowError(doc,source,rt.Line,ex);
        } finally {
            paused=false;stop.Dispose(); stop=null;
            if(!IsDisposed) { run.Symbol=Glyph.Play; run.Text="Run"; reply=null; input.Visible=false; active.Editor.Focus(); }
        }
    }

    void Browse(int page) {
        var entries=new List<Choice>();
        if (page==0) {
            foreach(string row in Resources.Read("examples.txt").Trim().Split('\n')){
                var fields=row.Split('|');
                string file=fields[0]+".kaze";
                string details=">> "+file+"\n>> Try this: "+fields[3]+"\n\n"+Resources.Read(file);
                entries.Add(new Choice(fields[2],Glyph.File,fields[1],()=>Example(file),details));
            }
        } else if (page==1) {
            var imported=Reference.Imports(active.Editor.Content);
            foreach (var row in Resources.Read("libraries.txt").Trim().Split('\n')) {
                var cells=row.Split('|');
                string include="+ "+cells[0];
                bool loaded=imported.Contains(cells[0]);
                string info=cells[1]+"\n\n"+String.Join("\n\n",cells.Skip(2).Select(Reference.Describe));
                Action insert=()=>{
                    var box=active.Editor;
                    int caret=box.SelectionStart;
                    var first=System.Text.RegularExpressions.Regex.Match(box.Content,@"(?m)^\+[ \t]+\w+(?:[ \t]+\w+)*");
                    string addition=first.Success ? " "+cells[0] : include+"\n";
                    int insertion=first.Index+first.Length;
                    box.Select(insertion,0);
                    box.SelectedText=addition;
                    box.Select(caret>=insertion ? caret+addition.Length : caret,0);
                    box.Focus();
                };
                entries.Add(new Choice(cells[0],Glyph.Library,loaded ? "Included" : "",loaded ? null : insert,info));
            }
        } else if(page==2) {
            var chapters=System.Text.RegularExpressions.Regex.Split(Resources.Read("guide.txt").Replace("{release}",Release.Label),@"\n\n(?=[A-Z][A-Z ]+\n)");
            foreach(string chapter in chapters) {
                int end=chapter.IndexOf('\n');
                if(end<0) continue;
                string heading=chapter.Substring(0,end);
                string title=heading.StartsWith("KAZE") ? "Shortcuts" : heading.Substring(0,1)+heading.Substring(1).ToLowerInvariant();
                entries.Add(new Choice(title,Glyph.Guide,"",null,chapter.Substring(end).Trim()));
            }
        } else {
            entries.Add(new Choice(stop==null ? "Run program" : "Stop program",stop==null ? Glyph.Play : Glyph.Stop,"F5",Run));
            StudioCommands(entries);
            entries.Add(new Choice("New file",Glyph.New,"Ctrl N",NewFile));
            entries.Add(new Choice("Open file",Glyph.Open,"Ctrl O",OpenDialog));
            entries.Add(new Choice("Save",Glyph.Save,"Ctrl S",()=>Save(active,false)));
            entries.Add(new Choice("Save as",Glyph.Save,"Ctrl Shift S",()=>Save(active,true)));
            entries.Add(new Choice("Build native console app",Glyph.Save,"",BuildNative));
            entries.Add(new Choice("Export console app",Glyph.Save,"",()=>PackageApp(true)));
            entries.Add(new Choice("Export Windows app",Glyph.Save,"",ExportApp));
            entries.Add(new Choice("Browse examples",Glyph.Examples,"",()=>Browse(0)));
            entries.Add(new Choice("Insert a library",Glyph.Library,"",()=>Browse(1)));
            entries.Add(new Choice("Language guide",Glyph.Guide,"F1",()=>Browse(2)));
            entries.Add(new Choice("Toggle console",Glyph.Console,"Ctrl `",ToggleConsole));
            entries.Add(new Choice("Move console to "+(workspace.Orientation==Orientation.Vertical ? "bottom" : "side"),dock.Symbol,"",ToggleDock));
            entries.Add(new Choice("Save full console output",Glyph.Save,"",ExportOutput));
            entries.Add(new Choice("Clear console",Glyph.Trash,"",Clear));
            entries.Add(new Choice("Copy output",Glyph.Copy,"",CopyOutput));
            entries.Add(new Choice("Increase text size",Glyph.Plus,"Ctrl +",()=>Zoom(1)));
            entries.Add(new Choice("Decrease text size",Glyph.Minus,"Ctrl −",()=>Zoom(-1)));
            foreach(var file in files) {
                var doc=file;
                entries.Add(new Choice(TabName(doc),Glyph.File,"Open tab",()=>SelectDoc(doc)));
            }
        }
        new Palette(this,page,entries,Px).Show(this);
    }
}


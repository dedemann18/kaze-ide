using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

sealed class SetupWindow : Form {
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    static readonly Color Ink=Color.FromArgb(239,244,249),Muted=Color.FromArgb(176,189,204),
        Cyan=Color.FromArgb(78,229,224),Coral=Color.FromArgb(255,125,109),Panel=Color.FromArgb(38,42,52);
    readonly Bitmap logo;
    readonly float scale;
    readonly Button primary,cancel,close;
    readonly Label eyebrow,heading,body,caption,detail,foot;
    readonly ToolTip tips=new ToolTip();
    bool busy;
    int progress;
    public int Result;
    public Action Start;
    public Action<Action<int,string>> Install {get;set;}
    public Action Launch {get;set;}
    int P(int n){return (int)Math.Round(n*scale);}
    Font Type(float size,bool bold,bool mono){
        return new Font(mono?"Courier New":"Segoe UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    Label Line(int x,int y,int w,int h,float size,Color color,bool bold=false,bool mono=false){
        var label=new Label{Bounds=new Rectangle(P(x),P(y),P(w),P(h)),ForeColor=color,BackColor=Color.Transparent,
            TextAlign=ContentAlignment.MiddleLeft,Font=Type(size,bold,mono),UseMnemonic=false,AutoEllipsis=true};
        Controls.Add(label);return label;
    }
    Button Key(string text,int x,int y,int w,int h,bool accent){
        var button=new Button{Text=text,Bounds=new Rectangle(P(x),P(y),P(w),P(h)),FlatStyle=FlatStyle.Flat,
            BackColor=accent?Coral:Panel,ForeColor=accent?Color.FromArgb(29,25,32):Ink,
            Cursor=Cursors.Hand,Font=Type(15,true,false),UseMnemonic=false};
        button.FlatAppearance.BorderSize=0;
        button.FlatAppearance.MouseOverBackColor=accent?Color.FromArgb(255,151,134):Color.FromArgb(58,65,79);
        button.FlatAppearance.MouseDownBackColor=accent?Color.Salmon:Color.FromArgb(46,52,64);
        Controls.Add(button);return button;
    }
    void Drag(object sender,MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);
    }
    public SetupWindow(){
        AutoScaleMode=AutoScaleMode.None;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=Math.Min(g.DpiX/96f,Math.Min((area.Width-16)/576f,(area.Height-16)/416f));
        ClientSize=new Size(P(576),P(416));
        Text="Kaze Setup "+Release.Label;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;BackColor=Color.FromArgb(29,32,40);
        logo=KazeMark.Render(P(21));
        Line(53,5,220,36,16,Ink,true,true).Text="Kaze Setup";
        close=Key("×",528,4,43,37,false);close.AccessibleName="Close";close.BackColor=BackColor;
        close.FlatAppearance.MouseOverBackColor=Color.FromArgb(167,52,66);
        close.Click+=delegate{Close();};
        eyebrow=Line(30,67,255,21,14,Cyan,true,true);
        heading=Line(28,92,370,50,35,Ink,true,true);
        body=Line(30,164,516,60,15,Ink);
        caption=Line(45,241,480,21,13,Muted,true,true);
        detail=Line(45,264,480,32,15,Ink,false,true);
        caption.BackColor=detail.BackColor=Panel;
        foot=Line(30,341,253,56,13,Muted);
        cancel=Key("Cancel",295,348,95,42,false);
        primary=Key("Install",402,348,143,42,true);
        cancel.Click+=delegate{Close();};
        primary.Click+=delegate{if(!busy && Start!=null)Start();};
        Extras();
        AcceptButton=primary;CancelButton=cancel;
        primary.TabIndex=0;cancel.TabIndex=1;close.TabIndex=2;
        MouseDown+=Drag;foreach(Control c in Controls)if(c is Label)c.MouseDown+=Drag;
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
    }
    protected override void Dispose(bool disposing){
        if(disposing){tips.Dispose();if(logo!=null)logo.Dispose();}
        base.Dispose(disposing);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;
        using(var edge=new Pen(Color.FromArgb(66,74,90))){
            g.DrawRectangle(edge,0,0,Width-1,Height-1);
            g.DrawLine(edge,1,P(46),Width-2,P(46));
            g.DrawLine(edge,1,P(323),Width-2,P(323));
        }
        g.DrawImageUnscaled(logo,P(24),P(13));
        using(var brush=new SolidBrush(Panel))g.FillRectangle(brush,P(30),P(234),P(516),P(68));
        if(progress>0)using(var brush=new SolidBrush(Cyan))g.FillRectangle(brush,P(30),P(299),P(516)*progress/100,P(3));
        var state=g.Save();
        g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.SetClip(new Rectangle(306,47,269,110));
        for(int i=0;i<17;i++){
            using(var gradient=new LinearGradientBrush(new Point(333,0),new Point(578,0),Color.FromArgb(0,BackColor),i<11?Cyan:Coral))
            using(var pen=new Pen(gradient,1.25f)){
                g.DrawBezier(pen,335,118+i*2,406,172-i*5,449,35+i*2,501,81+i*3);
                g.DrawBezier(pen,501,81+i*3,547,122+i*4,561,47+i*3,610,59+i*2);
            }
        }
        g.Restore(state);
    }
    public Action<bool> Uninstall {get;set;}
    public Func<string,string> Choose {get;set;}
    Button remove,change;
    CheckBox clear;
    void Extras(){
        change=Key("Change",441,249,92,36,false);change.ForeColor=Cyan;
        change.Click+=delegate{
            using(var pick=new FolderBrowserDialog{Description="Choose a parent folder for a new Kaze subfolder"}){
                if(pick.ShowDialog(this)!=DialogResult.OK)return;
                try{detail.Text=Choose(pick.SelectedPath);tips.SetToolTip(detail,detail.Text);foot.Text="Close Kaze before continuing.";}
                catch(Exception e){foot.Text=e.Message;}
            }
        };
        remove=Key("Uninstall Kaze",30,348,148,42,false);remove.ForeColor=Coral;
        clear=new CheckBox{Bounds=new Rectangle(P(30),P(337),P(252),P(62)),ForeColor=Ink,Font=Type(14,false,false),Text="Also remove preferences and cached builds"};
        Controls.Add(clear);
        remove.Click+=delegate{
            Page("Remove Kaze?","Remove the editor, shortcut and Kaze file associations. Your projects, packages and drafts will stay on this PC.","INSTALL FOLDER",detail.Text,"","Uninstall",DoRemove);
            clear.Visible=true;foot.Visible=false;cancel.Focus();
        };
        remove.Visible=change.Visible=clear.Visible=false;
    }
    void DoRemove(){
        try{
            Uninstall(clear.Checked);Result=0;
            Page("Removed","Kaze has been uninstalled. Other files in the install folder were left in place.","PROJECTS","Your project files were kept.","","Close",Close);
        }catch(Exception e){Error(e.Message,DoRemove);}
    }
    void Page(string title,string text,string label,string value,string note,string button,Action click){
        remove.Visible=clear.Visible=change.Visible=false;detail.Width=P(480);foot.Visible=true;
        busy=false;progress=0;close.Enabled=true;
        eyebrow.Text=Release.Name.ToUpperInvariant()+"   /   "+Release.Number;
        heading.Text=title;body.Text=text;caption.Text=label;detail.Text=value;foot.Text=note;
        tips.SetToolTip(detail,value);tips.SetToolTip(body,text);
        primary.Enabled=true;primary.Text=button;Start=click;
        cancel.Visible=button!="Close";cancel.Text=button=="Open Kaze"?"Finish":"Cancel";
        CancelButton=button=="Close"?close:cancel;
        Invalidate(true);
    }
    public void Prompt(string mode,Version old,string path,string other){
        string extra=other==null?"Save your work and close Kaze before continuing.":"Your other copy stays in place. Close Kaze before continuing.";
        string title=mode=="Update"?"Update Kaze":mode=="Repair"?"Repair Kaze":"Install Kaze";
        string text=mode=="Update"?"Update from "+old.ToString(3)+" to "+Release.Number+" for this Windows account.":mode=="Repair"?"Restore the editor and guides for this Windows account.":"Set up the Kaze editor for this Windows account.";
        Page(title,text+"\nSetup adds a Start menu shortcut and registers .kz and .kaze files.",
            "INSTALL FOLDER",path,extra,mode,Run);
        if(Uninstall!=null){remove.Visible=true;foot.Visible=false;body.Text+=" Close Kaze first.";}
        if(Choose!=null){detail.Width=P(383);change.Visible=true;}
        if(other!=null){foot.Text="Your other copy stays in place. Close Kaze before continuing.";tips.SetToolTip(foot,other);}
    }
    public void Blocked(Version version){
        Page("Newer version","This PC already has a newer release of Kaze. Setup left it in place.",
            "DETECTED VERSION",version.ToString(3),"No files changed.","Close",Close);
    }
    public void Error(string message,Action retry){
        Result=1;
        Page("Setup paused",message,"NEXT STEP",retry==null?"Check the install folder.":"Resolve the issue, then try again.",
            "Your projects stay in place.",retry==null?"Close":"Try again",retry??Close);
    }
    public void Complete(){
        Result=0;
        Page("Kaze is ready","Open Kaze now or find it later in the Start menu.",
            "TRY YOUR FIRST PROGRAM","Examples  >  Start here  >  Double it twice","Press F5 to run a program.","Open Kaze",()=>{
                try{Launch();Close();}catch(Exception e){Error(e.Message,null);}
            });
    }
    async void Run(){
        remove.Visible=change.Visible=false;foot.Visible=true;detail.Width=P(480);
        busy=true;close.Enabled=false;cancel.Visible=false;primary.Enabled=false;primary.Text="Working…";
        heading.Text="Setting up";body.Text="Keep this window open until setup finishes.";
        foot.Text="";caption.Text="PROGRESS";tips.SetToolTip(detail,null);detail.Text="Preparing files…";
        try{
            await Task.Run(()=>Install((amount,status)=>Invoke(new Action(()=>{
                progress=amount;detail.Text=status;Invalidate(true);
            }))));
            Complete();
        }catch(Exception e){Error(e.Message,Run);}
    }
}

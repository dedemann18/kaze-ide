using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Timer=System.Windows.Forms.Timer;

sealed partial class CodeBox {
    public readonly HashSet<int> Breaks=new HashSet<int>();
    public string Problem;
    public int ProblemLine;
    readonly ToolTip hint=new ToolTip{InitialDelay=350,AutoPopDelay=9000};
    string shown,describedSource;
    readonly Dictionary<string,string> localHints=new Dictionary<string,string>();
    static readonly Lazy<Dictionary<string,string>> docs=new Lazy<Dictionary<string,string>>(()=>Reference.Libraries.SelectMany(r=>r.Skip(2)).ToDictionary(x=>x.Split('(')[0],Reference.Describe));
    string AtWord(int pos){
        int l=Math.Min(pos,Content.Length),r=l;
        while(l>0 && (Char.IsLetterOrDigit(Content[l-1])||Content[l-1]=='_'))l--;
        while(r<Content.Length && (Char.IsLetterOrDigit(Content[r])||Content[r]=='_'))r++;
        return Content.Substring(l,r-l);
    }
    string Describe(string name){
        if(name.Length==0)return "";
        string info;
        if(docs.Value.TryGetValue(name,out info))return info;
        if(Content.Length>200000)return "";
        if(!Object.ReferenceEquals(Content,describedSource)){
            describedSource=Content;localHints.Clear();
            foreach(Match m in Regex.Matches(Content,@"(?m)^[ \t]*(?:async[ \t]+)?(?:fn|function)[ \t]+(\w+)[ \t]*\([^\n)]*\)"))
                localHints[m.Groups[1].Value]=m.Value.Trim();
        }
        return localHints.TryGetValue(name,out info)?info:"";
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(ReadOnly || Content.Length>200000)return;
        int pos=GetCharIndexFromPosition(e.Location);
        string info=ProblemLine==GetLineFromCharIndex(pos)+1?Problem:Describe(AtWord(pos));
        if(info!=shown){shown=info;hint.SetToolTip(this,info);}
    }
    public void ParametersHint(){
        if(!Focused || ReadOnly)return;
        int end=Math.Min(SelectionStart,Content.Length);
        var match=Regex.Match(Content.Substring(Math.Max(0,end-256),Math.Min(end,256)),@"(\w+)\s*\([^()\n]*$");
        string info=match.Success?Describe(match.Groups[1].Value):"";
        if(info.Length==0){hint.Hide(this);return;}
        var p=GetPositionFromCharIndex(end);
        hint.Show(info.Split('\n')[0],this,Math.Max(0,p.X-40),Math.Max(0,p.Y-32),4500);
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg!=15 || ProblemLine<1 || !IsHandleCreated)return;
        int start=GetFirstCharIndexFromLine(ProblemLine-1);
        if(start<0 || start>Content.Length)return;
        int end=Content.IndexOf('\n',start);
        if(end<0)end=Content.Length;
        while(start<end && Char.IsWhiteSpace(Content[start]))start++;
        Point p=GetPositionFromCharIndex(start);
        int right=Math.Min(ClientSize.Width,Math.Max(p.X+10,GetPositionFromCharIndex(end).X));
        if(p.Y<0 || p.Y>=Height)return;
        using(var g=Graphics.FromHwnd(Handle))
        using(var pen=new Pen(Color.Salmon,1.5f)){
            int y=p.Y+Font.Height;
            for(int x=Math.Max(0,p.X);x<right;x+=6){g.DrawLine(pen,x,y,x+3,y+2);g.DrawLine(pen,x+3,y+2,x+6,y);}
        }
    }
    public static string Clean(string line){return Regex.Replace(line,@"""(?:\\.|[^""\\])*""|>>.*","");}
    public void FormatSource(){
        ExpandFold();
        var lines=Content.Split('\n');int depth=0;
        int line=GetLineFromCharIndex(SelectionStart);
        for(int i=0;i<lines.Length;i++){
            string body=lines[i].Trim(),code=Clean(body);
            int indent=Math.Max(0,depth-(code.StartsWith("}")?1:0));
            lines[i]=body==""?"":new string(' ',Math.Min(160,indent)*4)+body;
            depth=Math.Max(0,depth+code.Count(c=>c=='{')-code.Count(c=>c=='}'));
        }
        SelectAll();SelectedText=String.Join("\n",lines);
        Select(Math.Max(0,GetFirstCharIndexFromLine(line)),0);ScrollToCaret();
    }
    bool folded;
    public void Fold(){
        int pos=SelectionStart;
        int first=GetLineFromCharIndex(pos);
        if(folded)SelectAll();
        else {
            var lines=Content.Split('\n');
            int depth=0,begin=-1;
            for(int i=first;i>=0;i--){
                string s=Clean(lines[i]);depth+=s.Count(c=>c=='{')-s.Count(c=>c=='}');
                if(depth>0){begin=i;break;}
            }
            if(begin<0)return;
            depth=0;int last=begin;
            for(;last<lines.Length;last++){
                string s=Clean(lines[last]);depth+=s.Count(c=>c=='{')-s.Count(c=>c=='}');
                if(depth==0)break;
            }
            if(last>=lines.Length||last<=begin+1)return;
            int start=GetFirstCharIndexFromLine(begin+1);
            pos=GetFirstCharIndexFromLine(begin);
            Select(start,GetFirstCharIndexFromLine(last)-start);
        }
        var format=new byte[116];BitConverter.GetBytes(116).CopyTo(format,0);
        BitConverter.GetBytes(0x100).CopyTo(format,4);
        if(!folded)BitConverter.GetBytes(0x100).CopyTo(format,8);
        var ptr=Marshal.AllocHGlobal(format.Length);
        formatting=true;
        try{
            Marshal.Copy(format,0,ptr,format.Length);SendMessage(Handle,0x444,new IntPtr(1),ptr);
            folded=!folded;
            Select(pos,0);
        }finally{formatting=false;Marshal.FreeHGlobal(ptr);}
        Notify();
    }
    public void ExpandFold(){if(folded)Fold();}
}

sealed partial class KazeWindow {
    readonly Timer lint=new Timer{Interval=420},backup=new Timer{Interval=4000};
    readonly string storage=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Kaze");
    readonly Dictionary<Document,string> copies=new Dictionary<Document,string>();
    readonly Dictionary<Document,string> backed=new Dictionary<Document,string>();
    TreeView explorer;
    string folder;
    bool autoSave;
    bool debugNext,profileNext;
    volatile bool stepping,paused;
    readonly ManualResetEventSlim resume=new ManualResetEventSlim(false);
    void SaveDrafts(bool allowAutoSave){
            foreach(var d in files.ToArray()){
                if(!d.Dirty){Forget(d);continue;}
                string old;
                if(backed.TryGetValue(d,out old) && old==d.Editor.Content)continue;
                try{
                    if(allowAutoSave && autoSave && d.Path!=null && d==active && File.Exists(d.Path) && File.ReadAllText(d.Path).Replace("\r\n","\n")==d.Saved){
                        Save(d,false);if(!d.Dirty){Forget(d);continue;}
                    }
                    string dir=Directory.CreateDirectory(Path.Combine(storage,"Recovery")).FullName;
                    if(!copies.ContainsKey(d))copies[d]=Path.Combine(dir,Guid.NewGuid().ToString("N")+"-"+d.Name+".kz");
                    string target=copies[d];
                    File.WriteAllText(target+".tmp",d.Editor.Content);
                    if(File.Exists(target))File.Replace(target+".tmp",target,null);else File.Move(target+".tmp",target);
                    backed[d]=d.Editor.Content;
                }catch(Exception e){state.Text="Recovery: "+e.Message;}
            }
    }
    void SetupStudio(){
        lint.Tick+=delegate{lint.Stop();CheckCode();};
        backup.Tick+=delegate{SaveDrafts(true);};
        backup.Start();
        if(File.Exists(AutoCheck))Updates(false);
        Disposed+=delegate{lint.Dispose();backup.Dispose();resume.Set();};
        FormClosed+=delegate{if(!endingSession)foreach(var d in files)Forget(d);};
        try{
            string config=Path.Combine(storage,"editor.txt");
            if(File.Exists(config)){
                var values=File.ReadAllLines(config);
                if(values.Length>=3){autoSave=values[0]=="True";size=Math.Max(8,Math.Min(26,int.Parse(values[1])));ApplyTheme(values[2]);Zoom(0);}
            }
            string dir=Path.Combine(storage,"Recovery");
            if(Directory.Exists(dir)&&Directory.GetFiles(dir,"*.kz").Length>0)state.Text="Recovery drafts available · Ctrl+K → Recover";
        }catch(Exception){state.Text="Using default editor settings";}
    }
    void Forget(Document d){
        string path;
        if(copies.TryGetValue(d,out path)){
            try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
            copies.Remove(d);backed.Remove(d);
        }
    }
    async void CheckCode(){
        var d=active;if(d==null||stop!=null)return;
        string original=d.Editor.Content,path=d.Path;
        if(original.Length>200000)return;
        var rt=new Runtime(s=>{},()=>"");
        string source=original;
        try{
            await Task.Run(()=>{source=Project.Expand(original,path);new Compiler(rt,source).Validate();});
            if(IsDisposed||d!=active||original!=d.Editor.Content||stop!=null)return;
            if(d.Editor.Problem!=null)state.Text="Ready";
            d.Editor.Problem=null;d.Editor.ProblemLine=0;
        }catch(Exception e){
            if(IsDisposed||d!=active||original!=d.Editor.Content||stop!=null)return;
            var issue=new Diagnostic(e,rt.Line,d.Name,source);
            d.Editor.Problem=issue.Message+" "+issue.Hint;
            d.Editor.ProblemLine=issue.Origin==null || issue.Origin.Root?issue.Line:0;
            state.Text=issue.Location+" · "+issue.Message;
        }
        if(!d.Editor.IsDisposed)d.Editor.Invalidate();
    }
    void ToggleBreak(){
        var box=active.Editor;int n=box.GetLineFromCharIndex(box.SelectionStart)+1;
        if(!box.Breaks.Add(n))box.Breaks.Remove(n);
        gutter.Invalidate();state.Text=box.Breaks.Contains(n)?"Breakpoint on line "+n+" · F6 to debug":"Removed breakpoint";
    }
    void Debug(bool step){
        if(paused){stepping=step;resume.Set();return;}
        if(stop!=null)return;
        debugNext=true;stepping=step;Run();
    }
    void Inspect(Document doc,int line,string[] names,object[] values,CancellationToken token,Project.Origin origin){

        var text=new StringBuilder("\nPaused before line "+line+"     F10 Step    F6 Continue\n");
        for(int i=0;i<names.Length;i++){
            object value=values[i];
            string s=value is Values && ((Values)value).Count>40?"List of "+((Values)value).Count+" items":Runtime.Format(value);
            text.AppendLine("  "+names[i]+" = "+(s.Length>180?s.Substring(0,180)+"…":s));
        }
        resume.Reset();
        Invoke(new Action(()=>{
            if(token.IsCancellationRequested)return;
            paused=true;
            if(origin!=null&&!origin.Root){OpenFiles(new[]{origin.File});doc=active;}
            if(files.Contains(doc)){
                SelectDoc(doc);
                var box=doc.Editor;box.ExpandFold();int start=box.GetFirstCharIndexFromLine(line-1);
                if(start>=0){box.Select(start,0);box.ScrollToCaret();}
            }
            state.Text="Paused · F10 step · F6 continue · Esc stop";
            Append(text.ToString(),Look.Cyan);
        }));
        resume.Wait(token);paused=false;
    }
    sealed class Meter {
        class Row {public int Count;public long Ticks,Bytes;}
        readonly Dictionary<int,Row> rows=new Dictionary<int,Row>();
        Row last;long time,bytes;
        public void Hit(int line){
            long now=Stopwatch.GetTimestamp(),memory=GC.GetAllocatedBytesForCurrentThread();
            if(last!=null){last.Ticks+=now-time;last.Bytes+=memory-bytes;}
            if(!rows.TryGetValue(line,out last))rows[line]=last=new Row();
            last.Count++;time=Stopwatch.GetTimestamp();bytes=GC.GetAllocatedBytesForCurrentThread();
        }
        public string Report(){
            Hit(0);
            var result=new StringBuilder("\nProfile · main thread · includes time waiting\n Line    Visits        ms      Allocated B\n");
            foreach(var pair in rows.Where(r=>r.Key!=0).OrderByDescending(r=>r.Value.Ticks).Take(20))
                result.AppendFormat("{0,5} {1,9} {2,9:F3} {3,16}\n",pair.Key,pair.Value.Count,pair.Value.Ticks*1000d/Stopwatch.Frequency,pair.Value.Bytes);
            return result.ToString();
        }
    }
    void FindPanel(){
        var dialog=new Form{Text="Find and replace",BackColor=Look.Panel,ForeColor=Look.Light,Font=Look.UI(10),ClientSize=new Size(Px(480),Px(206)),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        var box=active.Editor;
        box.ExpandFold();
        var all=new CheckBox{Text="Search all open files",AutoSize=true};
        var find=new TextBox{Text=box.SelectedText,BackColor=Look.Canvas,ForeColor=Look.Light};
        var replace=new TextBox{BackColor=Look.Canvas,ForeColor=Look.Light};
        var note=new Label{Text="Literal, case-sensitive",AutoSize=true};
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=2,RowCount=5};
        dialog.Controls.Add(layout);
        layout.Controls.Add(new Label{Text="Find"});layout.Controls.Add(find);find.Dock=DockStyle.Fill;
        layout.Controls.Add(new Label{Text="Replace"});layout.Controls.Add(replace);replace.Dock=DockStyle.Fill;
        var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,Height=Px(40)};
        Action next=()=>{
            if(find.Text=="")return;
            int start=box.SelectionStart+box.SelectionLength;
            int p=box.Content.IndexOf(find.Text,start,StringComparison.Ordinal);
            if(p<0 && all.Checked){
                int first=files.IndexOf(active);
                for(int n=1;n<files.Count;n++){
                    var d=files[(first+n)%files.Count];
                    p=d.Editor.Content.IndexOf(find.Text,StringComparison.Ordinal);
                    if(p<0)continue;
                    box.HideSelection=true;
                    SelectDoc(d);box=d.Editor;box.ExpandFold();
                    break;
                }
            }
            if(p<0)p=box.Content.IndexOf(find.Text,StringComparison.Ordinal);
            if(p>=0){box.HideSelection=false;box.Select(p,find.Text.Length);box.ScrollToCaret();note.Text=active.Name+" · line "+(1+box.GetLineFromCharIndex(p));}
            else note.Text="No matches";
        };
        actions.Controls.Add(Look.Button("Next",Px(30),next));
        actions.Controls.Add(Look.Button("Replace",Px(30),()=>{if(find.Text!=""&&box.SelectedText==find.Text)box.SelectedText=replace.Text;next();}));
        actions.Controls.Add(Look.Button("Replace all",Px(30),()=>{
            if(find.Text=="")return;
            int count=0;
            foreach(var d in all.Checked?files.ToArray():new[]{active}){
                var target=d.Editor;
                string result=target.Content.Replace(find.Text,replace.Text);
                if(result!=target.Content){
                    target.ExpandFold();target.SelectAll();target.SelectedText=result;count++;
                }
            }
            note.Text=count==0?"No changes":"Changed "+count+" file(s) · Ctrl+Z in each to undo";
        }));
        foreach(Control item in actions.Controls)item.Width=Px(112);
        layout.Controls.Add(all);layout.SetColumnSpan(all,2);layout.Controls.Add(actions);layout.SetColumnSpan(actions,2);layout.Controls.Add(note);layout.SetColumnSpan(note,2);
        dialog.AcceptButton=(Button)actions.Controls[0];
        using(dialog)dialog.ShowDialog(this);
        box.HideSelection=true;
    }
    void OpenFolder(){
        using(var picker=new FolderBrowserDialog()){
            if(picker.ShowDialog(this)!=DialogResult.OK)return;
            folder=picker.SelectedPath;
        }
        if(explorer==null){
            explorer=new TreeView{Dock=DockStyle.Left,Width=Px(215),BorderStyle=BorderStyle.None,BackColor=Look.Panel,ForeColor=Look.Light,Font=Look.UI(10),ShowLines=false,ItemHeight=Px(29)};
            explorer.BeforeExpand+=(s,e)=>Populate(e.Node);
            explorer.NodeMouseDoubleClick+=(s,e)=>{string file=(string)e.Node.Tag;if(File.Exists(file))OpenFiles(new[]{file});};
            Controls.Add(explorer);explorer.BringToFront();workspace.BringToFront();
        }
        explorer.Visible=true;explorer.Nodes.Clear();
        var root=explorer.Nodes.Add(Path.GetFileName(folder));root.Tag=folder;root.Nodes.Add("…");root.Expand();
    }
    void Populate(TreeNode node){
        string dir=(string)node.Tag;
        if(!Directory.Exists(dir))return;
        node.Nodes.Clear();
        try{
            foreach(var item in Directory.EnumerateDirectories(dir).OrderBy(n=>n)){
                var child=node.Nodes.Add(Path.GetFileName(item));child.Tag=item;child.Nodes.Add("…");
            }
            foreach(var item in Directory.EnumerateFiles(dir).Where(n=>Regex.IsMatch(n,@"\.k(aze|z)$",RegexOptions.IgnoreCase)).OrderBy(n=>n))
                node.Nodes.Add(Path.GetFileName(item)).Tag=item;
        }catch(Exception ex){state.Text=ex.Message;}
    }
    string theme="Slate";
    void ApplyTheme(string name){
        theme=name;
        Look.Canvas=name=="Midnight"?Color.FromArgb(17,24,39):name=="Plum"?Color.FromArgb(38,30,44):Color.FromArgb(30,33,40);
        Look.Cyan=name=="Midnight"?Color.SkyBlue:name=="Plum"?Color.Plum:Color.FromArgb(100,212,224);
        foreach(var d in files)d.Editor.BackColor=Look.Canvas;
        output.BackColor=editor.BackColor=gutter.BackColor=Look.Canvas;
        output.ForeColor=Look.Light;
        Invalidate(true);
    }
    void Settings(){
        using(var dlg=new Form{Text="Preferences",BackColor=Look.Panel,ForeColor=Look.Light,Font=Look.UI(10),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(Px(440),Px(284)),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
            var choices=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=Px(250)};
            choices.Items.AddRange(new[]{"Slate","Midnight","Plum"});choices.SelectedItem=theme;
            var zoom=new NumericUpDown{Minimum=8,Maximum=26,Value=(decimal)size};
            var updates=new CheckBox{Text="Check GitHub for updates on startup",Checked=File.Exists(AutoCheck),AutoSize=true};
            var save=new CheckBox{Text="Auto-save the active file every 4 seconds",Checked=autoSave,AutoSize=true};
            var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(14),FlowDirection=FlowDirection.TopDown};
            panel.Controls.AddRange(new Control[]{new Label{Text="Editor theme",AutoSize=true},choices,new Label{Text="Font size",AutoSize=true},zoom,save,updates});
            panel.Controls.Add(Look.Button("Apply",Px(32),()=>dlg.DialogResult=DialogResult.OK));
            dlg.Controls.Add(panel);
            if(dlg.ShowDialog(this)!=DialogResult.OK)return;
            autoSave=save.Checked;ApplyTheme(choices.Text);Zoom((float)zoom.Value-size);
            try{Directory.CreateDirectory(storage);if(updates.Checked)File.WriteAllText(AutoCheck,"on");else if(File.Exists(AutoCheck))File.Delete(AutoCheck);File.WriteAllLines(Path.Combine(storage,"editor.txt"),new[]{autoSave.ToString(),size.ToString(),theme});}
            catch(Exception e){state.Text=e.Message;}
        }
    }
    void InstallPackage(bool update){
        using(var pick=new OpenFileDialog{Filter="Local package|*.kz;*.kaze"}){
            if(pick.ShowDialog(this)!=DialogResult.OK)return;
            try{if(update)Project.Update(pick.FileName);else Project.Install(pick.FileName);state.Text="Ready · use "+Path.GetFileNameWithoutExtension(pick.FileName);}
            catch(Exception e){MessageBox.Show(this,e.Message,"Package");}
        }
    }
    void Recover(){
        string path=Directory.CreateDirectory(Path.Combine(storage,"Recovery")).FullName;
        using(var picker=new OpenFileDialog{InitialDirectory=path,Filter="Drafts|*.kz"}){
            if(picker.ShowDialog(this)==DialogResult.OK){
                try{Add("recovered.kz",File.ReadAllText(picker.FileName),null);active.Saved="";UpdateTitle();}
                catch(Exception e){state.Text=e.Message;}
            }
        }
    }
    void StudioCommands(List<Choice> entries){
        Action<string,string,Action> add=(title,key,act)=>entries.Add(new Choice(title,Glyph.File,key,act));
        GustCommands(add);
        add("Open project folder","Ctrl Shift O",OpenFolder);
        add("Toggle project explorer","Ctrl B",()=>{if(explorer==null)OpenFolder();else explorer.Visible=!explorer.Visible;});
        add("Find and replace","Ctrl H",FindPanel);
        add("Format code","Ctrl Shift F",()=>active.Editor.FormatSource());
        add("Fold or unfold block","Ctrl M",()=>active.Editor.Fold());
        add("Toggle breakpoint","F9",ToggleBreak);
        add("Debug or continue","F6",()=>Debug(false));
        add("Step and inspect","F10",()=>Debug(true));
        add("Profile program","F7",()=>{if(stop==null){profileNext=true;Run();}});
        add("Preferences","Ctrl ,",Settings);
        add("Recover a draft","",Recover);
        add("Install a local package","",()=>InstallPackage(false));
        add("Update a local package","",()=>InstallPackage(true));
        add("Open installed packages","",()=>{Directory.CreateDirectory(Project.Packages);Process.Start("explorer.exe","\""+Project.Packages+"\"");});
    }
}

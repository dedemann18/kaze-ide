using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed partial class CodeBox {
    public void AddUndoVersion(string text,string after){
        if(text!=after)undo.Push(new Edit{Start=0,Was=text,Now=after});
    }
}
sealed partial class KazeWindow {
    static string HistoryFolder(string path){
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            string key=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()))).Replace("-","");
            return Path.Combine(Project.Home,"History",key);
        }
    }
    void Remember(string path,string before,string after){
        if(before==after||before.Length>500000||after.Length>500000)return;
        try{
            var dir=Directory.CreateDirectory(HistoryFolder(path));
            using(var file=File.Create(Path.Combine(dir.FullName,DateTime.UtcNow.Ticks+".edit")))
            using(var writer=new BinaryWriter(file)){writer.Write(before);writer.Write(after);}
            foreach(var file in dir.GetFiles("*.edit").OrderByDescending(f=>f.Name).Skip(10))
                if(Regex.IsMatch(file.Name,@"^\d+\.edit$"))file.Delete();
        }catch(Exception){state.Text="Could not store undo history";}
    }
    void LoadHistory(Document doc){
        if(doc.Path==null)return;
        try{
            string folder=HistoryFolder(doc.Path);
            if(!Directory.Exists(folder))return;
            string last=doc.Saved;
            var versions=new List<string>();
            foreach(var file in new DirectoryInfo(folder).GetFiles("*.edit").OrderByDescending(f=>f.Name).Take(10)){
                if(file.Length>4000000)break;
                using(var reader=new BinaryReader(file.OpenRead())){
                    string old=reader.ReadString();
                    if(reader.ReadString()!=last)break;
                    versions.Add(old);last=old;
                }
            }
            for(int i=versions.Count-1;i>=0;i--)doc.Editor.AddUndoVersion(versions[i],i==0?doc.Saved:versions[i-1]);
        }catch(Exception){state.Text="Undo history unavailable";}
    }
    string WordAtCaret(){
        var e=active.Editor;int a=e.SelectionStart,b=a;
        while(a>0&&(char.IsLetterOrDigit(e.Content[a-1])||e.Content[a-1]=='_'))a--;
        while(b<e.Content.Length&&(char.IsLetterOrDigit(e.Content[b])||e.Content[b]=='_'))b++;
        return e.Content.Substring(a,b-a);
    }
    void Definition(){
        string name=WordAtCaret();if(name=="")return;
        var pattern=new Regex(@"(?m)^[ \t]*(?:(?:async\s+)?fn|struct|enum|input|set(?:\s+ct)?)\s+"+Regex.Escape(name)+@"\b");
        foreach(var d in files.OrderByDescending(x=>x==active)){
            var match=pattern.Match(d.Editor.Content);
            if(match.Success){SelectDoc(d);d.Editor.ExpandFold();d.Editor.Select(match.Index+match.Length-name.Length,name.Length);d.Editor.ScrollToCaret();return;}
        }
        state.Text="No declaration in open files for "+name;
    }
    static string RenameText(string code,string name,string next){
        return Regex.Replace(code,@">>[^\n]*|""(?:\\.|[^""\\\n])*""|\b\w+\b",m=>{
            if(m.Value==name)return next;
            if(!m.Value.StartsWith("\""))return m.Value;
            return Regex.Replace(m.Value,@"(?<!\{)\{[a-zA-Z_][^{}]*\}",p=>Regex.Replace(p.Value,@"\b"+Regex.Escape(name)+@"\b",next));
        });
    }
    void Rename(){
        string name=WordAtCaret();if(!Regex.IsMatch(name,@"^[A-Za-z_]\w*$")){state.Text="Select a variable or function first";return;}
        using(var dialog=new Form{Text="Rename "+name,BackColor=Look.Panel,ForeColor=Look.Light,ClientSize=new Size(Px(440),Px(160)),Font=Look.UI(10),StartPosition=FormStartPosition.CenterParent}){
            var box=new TextBox{Dock=DockStyle.Top,Text=name,BackColor=Look.Canvas,ForeColor=Look.Light};
            var button=Look.Button("Review rename",Px(36),()=>dialog.DialogResult=DialogResult.OK);button.Dock=DockStyle.Bottom;
            dialog.Controls.Add(new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Text="All matching identifiers in open files will change, including other scopes and field names."});
            dialog.Controls.Add(box);dialog.Controls.Add(button);dialog.AcceptButton=button;
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            string next=box.Text;
            if(!Regex.IsMatch(next,@"^[A-Za-z_]\w*$")||files.Any(d=>RenameText(d.Editor.Content,next,"")!=d.Editor.Content)){state.Text="Choose an unused identifier";return;}
            var edits=files.Select(d=>new{d,s=RenameText(d.Editor.Content,name,next)}).Where(x=>x.s!=x.d.Editor.Content).ToArray();
            if(edits.Length==0)return;
            if(MessageBox.Show(this,"Rename "+name+" to "+next+" in "+String.Join(", ",edits.Select(x=>x.d.Name))+"?","Kaze",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            foreach(var edit in edits){edit.d.Editor.ExpandFold();edit.d.Editor.SelectAll();edit.d.Editor.SelectedText=edit.s;}
        }
    }
    static string Manual(string source){
        var b=new StringBuilder("# Kaze reference\n\n");
        var notes=new List<string>();
        foreach(var line in source.Split('\n')){
            string s=line.Trim();
            if(s.StartsWith(">>")){notes.Add(s.Substring(2).Trim());continue;}
            if(Regex.IsMatch(s,@"^(?:async\s+fn|fn|enum|struct)\s+")){
                b.AppendLine("## "+WebUtility.HtmlEncode(s.Split('{')[0].Trim())).AppendLine();
                foreach(var note in notes)b.AppendLine(WebUtility.HtmlEncode(note));
                b.AppendLine();
            }
            notes.Clear();
        }
        return b.ToString();
    }
    void Docs(){
        using(var dlg=new SaveFileDialog{Filter="Markdown|*.md",FileName=Path.GetFileNameWithoutExtension(active.Name)+".md"}){
            if(dlg.ShowDialog(this)!=DialogResult.OK)return;
            try{File.WriteAllText(dlg.FileName,Manual(active.Editor.Content));state.Text="Documentation saved";}
            catch(Exception e){state.Text=e.Message;}
        }
    }
    async void Git(string command){
        if(stop!=null)return;
        string dir=folder??(active.Path==null?null:Path.GetDirectoryName(active.Path));
        if(dir==null){state.Text="Open a folder first";return;}
        try{
            string git=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe");
            if(!File.Exists(git))throw new Exception("Install Git for Windows in Program Files.");
            var info=new ProcessStartInfo(git,"--no-pager -c core.fsmonitor=false -c core.hooksPath=NUL "+command){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            using(var p=Process.Start(info)){
                var read=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
                await Task.WhenAll(read,errors);
                if(!IsDisposed&&stop==null){workspace.Panel2Collapsed=false;Clear();Append("git "+command+"\n"+read.Result+errors.Result,Look.Light);}
            }
        }catch(Exception e){if(!IsDisposed)state.Text=e.Message;}
    }
    async void Updates(bool manual){
        try{
            string json;
            using(var web=new WebClient()){
                web.Headers["User-Agent"]="Kaze-IDE/"+Release.Number;
                json=await web.DownloadStringTaskAsync("https://api.github.com/repos/dedemann18/kaze-ide/releases/latest");
            }
            if(IsDisposed)return;
            var data=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
            Version latest=new Version(Convert.ToString(data["tag_name"]).TrimStart('v'));
            if(latest>new Version(Release.Number)){
                if(MessageBox.Show(this,"Kaze "+latest+" is available. Open the releases page?","Kaze",MessageBoxButtons.YesNo)==DialogResult.Yes)
                    Process.Start("https://github.com/dedemann18/kaze-ide/releases");
            }else if(manual)state.Text="No newer stable release found";
        }catch(Exception){if(manual&&!IsDisposed)state.Text="Update check unavailable. Check your connection or GitHub releases.";}
    }
    string AutoCheck {get{return Path.Combine(storage,"updates.txt");}}
    string customIcon;
    void GustCommands(Action<string,string,Action> add){
        add("Go to definition","F12",Definition);
        add("Rename identifier in open files","F2",Rename);
        add("Generate Markdown reference","",Docs);
        add("Design a window","",Design);
        add("Git status","",()=>Git("status --short --branch"));
        add("Git changes","",()=>Git("diff --no-ext-diff --no-textconv"));
        add("Git recent commits","",()=>Git("log -15 --oneline"));
        add("Check for updates","",()=>Updates(true));
        add("Choose export icon","",()=>{
            using(var picker=new OpenFileDialog{Filter="Windows icon|*.ico"}){
                if(picker.ShowDialog(this)==DialogResult.OK){customIcon=picker.FileName;state.Text="Export icon set for this session";}
            }
        });
        add("Reset export icon","",()=>customIcon=null);
        Action<string,string> snippet=(name,code)=>add("Insert "+name,"",()=>{active.Editor.SelectedText=code;active.Editor.Focus();});
        snippet("function","fn twice(n) {\n    return n * 2\n}\n");
        snippet("loop","i from 1 10 {\n    print i endl\n}\n");
        snippet("condition","if true {\n    print \"Hello\" endl\n}\n");
        snippet("request (needs + requests)","set reply get(\"https://example.com/\")\nprint reply.status endl\n");
    }
    void Design(){
        using(var form=new Form{Text="Kaze Designer",StartPosition=FormStartPosition.CenterParent,BackColor=Look.Panel,ForeColor=Look.Light,Font=Look.UI(10),ClientSize=new Size(740,484),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
            var stage=new Panel{Bounds=new Rectangle(16,60,708,360),BackColor=Look.Canvas,AllowDrop=true};
            form.Controls.Add(stage);
            int next=0;
            Action<string,Point> place=(kind,pos)=>{
                var item=new Label{Name="item"+(++next),Tag=kind,Text=kind,Size=new Size(144,36),TextAlign=ContentAlignment.MiddleCenter,BackColor=kind=="button"?Look.Cyan:Look.Panel,ForeColor=kind=="button"?Look.Canvas:Look.Light,Cursor=Cursors.SizeAll};
                Point offset=Point.Empty;
                Action<Point> move=p=>item.Location=new Point(Math.Min(stage.Width-item.Width,Math.Max(0,p.X)),Math.Min(stage.Height-item.Height,Math.Max(0,p.Y)));
                item.MouseDown+=(o,e)=>{offset=e.Location;item.BringToFront();};
                item.MouseMove+=(o,e)=>{if(e.Button==MouseButtons.Left)move(new Point(item.Left+e.X-offset.X,item.Top+e.Y-offset.Y));};
                item.MouseUp+=(o,e)=>{if(e.Button==MouseButtons.Right)item.Dispose();};
                item.DoubleClick+=delegate{
                    var edit=new TextBox{Text=item.Text,Dock=DockStyle.Fill};
                    item.Controls.Add(edit);edit.Focus();edit.SelectAll();
                    edit.LostFocus+=delegate{item.Text=edit.Text;edit.Dispose();};
                    edit.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;form.ActiveControl=null;}};
                };
                stage.Controls.Add(item);move(pos);
            };
            string[] kinds={"label","button","textBox","checkBox"};
            for(int i=0;i<kinds.Length;i++){
                string kind=kinds[i];
                var tool=Look.Button(kind,132,()=>place(kind,new Point(16,16+next*44%296)));
                tool.SetBounds(16+i*144,12,132,36);
                tool.MouseMove+=(o,e)=>{if(e.Button==MouseButtons.Left)tool.DoDragDrop(kind,DragDropEffects.Copy);};
                form.Controls.Add(tool);
            }
            stage.DragEnter+=(o,e)=>{if(kinds.Contains(e.Data.GetData(DataFormats.Text) as string))e.Effect=DragDropEffects.Copy;};
            stage.DragDrop+=(o,e)=>{string kind=e.Data.GetData(DataFormats.Text) as string;if(kinds.Contains(kind))place(kind,stage.PointToClient(new Point(e.X,e.Y)));};
            form.Controls.Add(new Label{Bounds=new Rectangle(16,438,536,40),Text="Drag to move. Double-click to edit. Right-click to remove."});
            var go=Look.Button("Create code",138,()=>form.DialogResult=DialogResult.OK);go.SetBounds(580,432,144,40);form.Controls.Add(go);
            if(form.ShowDialog(this)!=DialogResult.OK)return;
            var src=new StringBuilder("+ windows\nwindow(\"My app\", 708, 360)\n");
            foreach(Control item in stage.Controls.Cast<Control>().Reverse())
                src.AppendFormat("{0}(\"{1}\", \"{2}\", {3}, {4}, {5}, {6})\n",item.Tag,item.Name,item.Text.Replace("\\","\\\\").Replace("\"","\\\"").Replace("{","{{").Replace("}","}}"),item.Left,item.Top,item.Width,item.Height);
            src.Append("while true {\n    set event nextEvent()\n    if event is \"\" { break }\n    >> Handle button clicks here.\n}\n");
            NewFile();active.Editor.SelectedText=src.ToString();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.IO;

static class Look {
    [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr handle,string theme,string subId);
    public static void DarkScroll(Control c) {
        c.HandleCreated+=delegate { SetWindowTheme(c.Handle,"DarkMode_Explorer",null); };
    }
    public static Color Canvas=Color.FromArgb(30,33,40), Panel=Color.FromArgb(23,26,32), Edge=Color.FromArgb(61,67,80),
        Light=Color.FromArgb(235,233,243), Muted=Color.FromArgb(174,184,201),
        Cyan=Color.FromArgb(100,212,224), Coral=Color.FromArgb(255,125,109);
    public static Font UI(float size,bool bold=false) { return new Font(bold ? "Segoe UI Semibold" : "Segoe UI",size); }
    public static Font Mono(float size,bool bold=false) { return new Font("Courier New",size,bold ? FontStyle.Bold : FontStyle.Regular); }
    public static int TextWidth(string text,Font font) {
        return TextRenderer.MeasureText(text,font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
    }
    public static int Fit(Control control,string label,int padding) {
        return Math.Max(control.GetPreferredSize(Size.Empty).Width,TextWidth(label,control.Font)+padding);
    }
    public static ActionButton Button(string label,int width,Action click) {
        var b=new ActionButton { Text=label,Width=width,Height=34,Font=UI(10,true) };
        if (click!=null) b.Click+=(s,e)=>click();
        return b;
    }
}

sealed class MenuColors : ToolStripProfessionalRenderer {
    public MenuColors() { RoundedEdges=false; }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
        using (var fill=new SolidBrush(e.Item.Selected ? Color.FromArgb(8,50,53) : Look.Panel))
            e.Graphics.FillRectangle(fill,new Rectangle(Point.Empty,e.Item.Size));
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
        using (var pen=new Pen(Look.Edge))
            e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
    }
}

// Measure controls with the same GDI fonts WinForms uses to draw them.
sealed class CommandBar : Panel {
    readonly List<Control> left=new List<Control>(),right=new List<Control>();
    readonly int inset,rowHeight,controlHeight;
    public ActionButton Search;
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        using (var pen=new Pen(Look.Edge)) e.Graphics.DrawLine(pen,0,Height-1,Width,Height-1);
    }
    public CommandBar(int inset,int rowHeight,int controlHeight) {
        this.inset=inset;
        this.rowHeight=rowHeight;
        this.controlHeight=controlHeight;
        BackColor=Look.Panel;
        Dock=DockStyle.Top;
        Height=rowHeight;
        DoubleBuffered=true;
    }
    public void Add(Control item,bool atRight=false) {
        item.Height=controlHeight;
        (atRight ? right : left).Add(item);
        Controls.Add(item);
    }
    public int MinimumRowWidth {
        get { return Math.Max(Total(left)+(Search==null ? 0 : controlHeight),Total(right))+2*inset; }
    }
    static int Total(List<Control> items) {
        int width=0;
        foreach (var item in items) width+=item.Width;
        return width;
    }
    protected override void OnLayout(LayoutEventArgs e) {
        base.OnLayout(e);
        if (rowHeight==0 || left==null) return;
        int usable=ClientSize.Width-2*inset;
        int second=Total(right);
        bool split=Total(left)+second+(Search==null ? 0 : controlHeight)>usable;
        int y=(rowHeight-controlHeight)/2;
        int x=inset;
        foreach (var item in left) {
            item.Location=new Point(x,y);
            x+=item.Width;
        }
        if (Search!=null) {
            int free=ClientSize.Width-inset-second-x-2*inset;
            bool full=free>=controlHeight*7;
            Search.Text=full ? "Search commands" : "";
            Search.Shortcut=full ? "Ctrl K" : "";
            Search.SearchField=full;
            Search.BackColor=full ? Color.FromArgb(38,42,51) : Look.Panel;
            Search.Width=full ? Math.Min(free,controlHeight*9) : controlHeight;
            Search.Height=controlHeight;
            int center=(Width-Search.Width)/2;
            Search.Location=new Point(full ? Math.Max(x+inset,Math.Min(center,Width-inset*2-second-Search.Width)) : x,y);
        }
        x=Math.Max(inset,ClientSize.Width-inset-second);
        if (split) y+=controlHeight;
        foreach (var item in right) {
            item.Location=new Point(x,y);
            x+=item.Width;
        }
        int height=rowHeight+(split ? controlHeight : 0);
        if (Height!=height) Height=height;
    }
}

sealed class Document {
    public string Path, Name;
    public string Saved;
    public bool Dirty { get { return Saved!=Editor.Content; } }
    public readonly CodeBox Editor;
    public string CompiledSource;
    public Action<Runtime> Compiled;
    public Document(string name,string code,string path,float size) {
        Name=name; Path=path;
        Editor=new CodeBox(size);
        Editor.SetCode(code);
        Saved=Editor.Content;
    }
}

sealed class Gutter : Control {
    public CodeBox Editor;
    int hovered=-1;
    public Gutter() { DoubleBuffered=true; BackColor=Look.Canvas; Width=58; Dock=DockStyle.Left; }
    int LineAt(int y) {
        if (Editor==null || Editor.IsDisposed) return -1;
        int line=Editor.GetLineFromCharIndex(Editor.GetCharIndexFromPosition(new Point(0,y)));
        int top=Editor.GetPositionFromCharIndex(Editor.GetFirstCharIndexFromLine(line)).Y;
        return y<top+Editor.Font.Height*1.35 ? line : -1;
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        int line=LineAt(e.Y);
        if (line==hovered) return;
        hovered=line;
        Cursor=line<0 ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) {
        base.OnMouseLeave(e); hovered=-1; Cursor=Cursors.Default; Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        int line=LineAt(e.Y);
        if(line>=0 && e.Button==MouseButtons.Right){if(!Editor.Breaks.Add(line+1))Editor.Breaks.Remove(line+1);Invalidate();return;}
        if (line<0 || e.Button!=MouseButtons.Left) return;
        int start=Editor.GetFirstCharIndexFromLine(line);
        int end=Editor.GetFirstCharIndexFromLine(line+1);
        Editor.Focus();
        Editor.Select(start,(end<0 ? Editor.TextLength : end)-start);
    }
    protected override void OnPaint(PaintEventArgs e) {
        if (Editor==null || Editor.IsDisposed || !Editor.IsHandleCreated) return;
        int line=Editor.GetLineFromCharIndex(Editor.GetCharIndexFromPosition(Point.Empty));
        int selected=Editor.GetLineFromCharIndex(Editor.SelectionStart);
        for (;;line++) {
            int offset=Editor.GetFirstCharIndexFromLine(line);
            if (offset<0) break;
            int y=Editor.GetPositionFromCharIndex(offset).Y;
            if (y>Height) break;
            if(Editor.Breaks.Contains(line+1))e.Graphics.FillEllipse(Brushes.Coral,5,y+3,10,10);
            if (line==selected) {
                using (var marker=new SolidBrush(Look.Cyan))
                    e.Graphics.FillRectangle(marker,0,y,Math.Max(2,Width/25),Editor.Font.Height);
            }
            TextRenderer.DrawText(e.Graphics,(line+1).ToString(),Editor.Font,new Rectangle(0,y,Width-13,Editor.Font.Height+3),
                line==hovered ? Look.Light : line==selected ? Look.Cyan : Color.FromArgb(148,157,175),TextFormatFlags.Right|TextFormatFlags.NoPadding);
        }
    }
}

sealed partial class CodeBox : RichTextBox {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,ref Point point);
    static readonly Regex words=new Regex(@">>[^\n]*|""(?:\\.|[^""\\\n])*""?|\b(?:struct|enum|match|case|use|async|await|repeat|times|try|catch|throw|assert|increase|decrease|by|each|input|set|ct|for|in|from|while|if|else|fn|step|return|print|break|continue|and|or|not|is|mod)\b|[A-Za-z_]\w*(?=\s*\()|\b(?:true|false|null|endl|\d+(?:\.\d+)?)\b|[+\-*/%=!<>&]+");
    public string Content="";
    public Action Changed, Moved;
    bool formatting,loading;
    Suggest suggestions;
    readonly Timer complete=new Timer{Interval=55};
    void Dismiss(){complete.Stop();if(suggestions!=null && !suggestions.IsDisposed)suggestions.Hide();}
    void Offer(bool manual){
        complete.Stop();
        if(!Focused || ReadOnly)return;
        if(suggestions==null || suggestions.IsDisposed)suggestions=new Suggest(this);
        suggestions.RefreshItems(manual);
    }
    readonly Timer delay=new Timer { Interval=65 };
    readonly Stack<Edit> undo=new Stack<Edit>(), redo=new Stack<Edit>();
    struct Edit { public int Start; public string Was,Now; }
    public CodeBox(float size) {
        Look.DarkScroll(this);
        Dock=DockStyle.Fill;
        BorderStyle=BorderStyle.None;
        DetectUrls=false; WordWrap=false; AcceptsTab=true;
        ScrollBars=RichTextBoxScrollBars.Both;
        Font=Look.Mono(size); BackColor=Look.Canvas; ForeColor=Look.Light;
        MaxLength=int.MaxValue;
        EnableAutoDragDrop=false;
        complete.Tick+=delegate{Offer(false);};
        LostFocus+=delegate{Dismiss();}; MouseDown+=delegate{Dismiss();};
        VScroll+=delegate{if(!formatting)Dismiss();};HScroll+=delegate{if(!formatting)Dismiss();};
        delay.Tick+=delegate { delay.Stop(); Highlight(); };
        VScroll+=delegate { if (!formatting) { Notify(); Schedule(); } };
        SelectionChanged+=delegate { if (!formatting) Notify(); };
        TextChanged+=delegate {
            if (formatting) return;
            string text=Text;
            if (text==Content) return;
            if (!loading) {
                int start=0,tail=0,limit=Math.Min(text.Length,Content.Length);
                while (start<limit && text[start]==Content[start]) start++;
                while (tail<limit-start && text[text.Length-1-tail]==Content[Content.Length-1-tail]) tail++;
                undo.Push(new Edit { Start=start,Was=Content.Substring(start,Content.Length-start-tail),
                    Now=text.Substring(start,text.Length-start-tail) });
                redo.Clear();
            }
            lastHighlight=null;
            Content=text;
            if(!loading && Focused && !ReadOnly && IsHandleCreated)BeginInvoke(new Action(()=>{if(!IsDisposed)ParametersHint();}));
            if (Changed!=null) Changed();
            Schedule();
        };
    }
    void Schedule() { delay.Stop(); delay.Start(); }
    void Notify() { if (Moved!=null) Moved(); }
    protected override void Dispose(bool disposing) { if (disposing) {hint.Dispose();delay.Dispose();complete.Dispose();if(suggestions!=null)suggestions.Dispose();} base.Dispose(disposing); }
    // Rich Edit uses twentieths of a line for proportional paragraph spacing.
    public static void SetSpacing(RichTextBox box) {
        var format=new byte[188];
        BitConverter.GetBytes(format.Length).CopyTo(format,0);
        BitConverter.GetBytes(0x100).CopyTo(format,4);
        BitConverter.GetBytes(26).CopyTo(format,164);
        format[170]=5;
        var buffer=Marshal.AllocHGlobal(format.Length);
        try {
            Marshal.Copy(format,0,buffer,format.Length);
            SendMessage(box.Handle,0x447,IntPtr.Zero,buffer);
        } finally { Marshal.FreeHGlobal(buffer); }
    }
    public void SetCode(string code) {
        loading=true;
        lastHighlight=null;
        Text=code.Replace("\r\n","\n").Replace('\r','\n');
        Content=Text;
        SelectAll();
        SetSpacing(this);
        Select(0,0);
        loading=false;
        undo.Clear(); redo.Clear(); ClearUndo();
    }
    void History(bool back) {
        var stack=back ? undo : redo;
        if (stack.Count==0) return;
        Edit edit=stack.Pop();
        loading=true;
        Select(edit.Start,(back ? edit.Now : edit.Was).Length);
        SelectedText=back ? edit.Was : edit.Now;
        loading=false;
        (back ? redo : undo).Push(edit);
        ScrollToCaret();
    }
    static char Partner(char key) {
        switch(key) {
            case '(': return ')';
            case '[': return ']';
            case '{': return '}';
            case '"': return '"';
            default: return '\0';
        }
    }
    protected override void OnKeyPress(KeyPressEventArgs e) {
        base.OnKeyPress(e);
        if (ReadOnly || e.Handled) return;
        ExpandFold();
        char key=e.KeyChar;
        if(char.IsLetterOrDigit(key)||key=='_'||key=='\b'){complete.Stop();complete.Start();}
        else Dismiss();
        int pos=SelectionStart, length=SelectionLength;
        if (key=='\b' && pos==0 && length==0) { e.Handled=true; return; }
        char right=pos<Content.Length ? Content[pos] : '\0';
        if (key=='\b' && length==0 && pos>0 && right!='\0' && Partner(Content[pos-1])==right) {
            Select(pos-1,2);
            SelectedText="";
            e.Handled=true;
            return;
        }
        if ("()[]{}\"".IndexOf(key)<0) return;
        bool quoted=false,escaped=false;
        for(int i=Math.Max(0,GetFirstCharIndexOfCurrentLine());i<pos;i++) {
            if (escaped) { escaped=false; continue; }
            if (quoted && Content[i]=='\\') escaped=true;
            if (Content[i]=='"') quoted=!quoted;
            if (!quoted && Content[i]=='>' && i+1<pos && Content[i+1]=='>') return;
        }
        if (escaped || (quoted && key!='"')) return;
        if (length==0 && key==right && ")]}\"".IndexOf(key)>=0) {
            Select(pos+1,0); e.Handled=true; return;
        }
        char close=Partner(key);
        if (quoted || close=='\0') return;
        SelectedText=key+SelectedText+close;
        Select(pos+1,length);
        e.Handled=true;
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(!ReadOnly && key==(Keys.Control|Keys.Space)){Offer(true);return true;}
        if(suggestions!=null && !suggestions.IsDisposed && suggestions.HandleKey(key))return true;
        if(key!=Keys.Back && (key<Keys.A || key>Keys.Z) && (key<Keys.D0 || key>Keys.D9))Dismiss();
        if (key==Keys.Back && SelectionStart==0 && SelectionLength==0) return true;
        if (ReadOnly) return base.ProcessCmdKey(ref msg,key);
        if(key==Keys.Delete || key==(Keys.Control|Keys.V) || key==(Keys.Control|Keys.X))ExpandFold();
        if (key==(Keys.Control|Keys.Z) || key==(Keys.Control|Keys.Y) || key==(Keys.Control|Keys.Shift|Keys.Z)) {
            History(key==(Keys.Control|Keys.Z)); return true;
        }
        if (key==(Keys.Control|Keys.V) || key==(Keys.Shift|Keys.Insert)) {
            if (Clipboard.ContainsText()) SelectedText=Clipboard.GetText();
            return true;
        }
        if (key==Keys.Tab || key==(Keys.Shift|Keys.Tab)) {
            if (SelectionLength==0 && key==Keys.Tab) SelectedText="    ";
            else {
                int start=GetFirstCharIndexOfCurrentLine();
                int end=SelectionStart+SelectionLength;
                string lines=Content.Substring(start,end-start);
                string updated=key==Keys.Tab ? Regex.Replace(lines,@"(?m)^","    ") : Regex.Replace(lines,@"(?m)^ {1,4}","");
                Select(start,end-start); SelectedText=updated; Select(start,updated.Length);
            }
            return true;
        }
        if (key==Keys.Enter) {
            int start=GetFirstCharIndexOfCurrentLine();
            string before=Content.Substring(start,SelectionStart-start);
            string indent=Regex.Match(before,@"^[ \t]*").Value;
            string trimmed=before.TrimEnd();
            bool block=trimmed.EndsWith("{") || trimmed.EndsWith("[") || trimmed.EndsWith("(");
            bool close=block && SelectionStart<Content.Length && Content[SelectionStart]==Partner(trimmed[trimmed.Length-1]);
            SelectedText="\n"+indent+(block ? "    " : "")+(close ? "\n"+indent : "");
            if (close) SelectionStart-=indent.Length+1;
            return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
    string lastHighlight;
    int lastStart,lastEnd,lastColor;
    public void Highlight() {
        delay.Stop();
        if (formatting || !IsHandleCreated || Content.Length==0) return;
        int caret=SelectionStart, length=SelectionLength;
        var scroll=new Point();
        SendMessage(Handle,0x04DD,IntPtr.Zero,ref scroll);
        int start=GetFirstCharIndexFromLine(GetLineFromCharIndex(GetCharIndexFromPosition(Point.Empty)));
        int end=GetFirstCharIndexFromLine(GetLineFromCharIndex(GetCharIndexFromPosition(new Point(Width,Height)))+2);
        start=Math.Max(0,start);
        if (end<start) end=Content.Length;
        end=Math.Min(end,Math.Min(Content.Length,start+32000));
        if(Object.ReferenceEquals(lastHighlight,Content) && start==lastStart && end==lastEnd && lastColor==Look.Light.ToArgb())return;
        string part=Content.Substring(start,end-start);
        formatting=true;
        SendMessage(Handle,11,IntPtr.Zero,IntPtr.Zero);
        try {
            Select(start,part.Length); SelectionColor=Look.Light;
            foreach (Match m in words.Matches(part)) {
                string token=m.Value;
                Color ink=Color.FromArgb(209,168,255);
                if (token.StartsWith(">>")) ink=Color.FromArgb(158,169,189);
                else if (token.StartsWith("\"")) ink=Color.FromArgb(172,236,163);
                else if (char.IsDigit(token[0]) || token=="true" || token=="false" || token=="null" || token=="endl") ink=Color.FromArgb(255,195,121);
                else if (!char.IsLetter(token[0]) && token[0]!='_') ink=Color.FromArgb(205,213,225);
                else if (m.Index+m.Length<part.Length && part[m.Index+m.Length]=='(') ink=Color.FromArgb(120,188,255);
                Select(start+m.Index,m.Length); SelectionColor=ink;
            }
            lastHighlight=Content;lastStart=start;lastEnd=end;lastColor=Look.Light.ToArgb();
            Select(caret,length);
            SendMessage(Handle,0x04DE,IntPtr.Zero,ref scroll);
            ClearUndo();
        } finally {
            SendMessage(Handle,11,new IntPtr(1),IntPtr.Zero);
            formatting=false;
            Invalidate(); Notify();
        }
    }
}


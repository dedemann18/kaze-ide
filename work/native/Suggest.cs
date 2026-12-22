using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

static class Reference {
    static readonly Dictionary<string,string> notes=Resources.Read("help.txt").Split('\n').Where(x=>x.Length>0).Select(x=>x.Split('|')).ToDictionary(x=>x[0],x=>x[1]);
    public static HashSet<string> Imports(string text){
        var names=new HashSet<string>{"core"};
        foreach(Match m in Regex.Matches(text,@"(?m)^[ \t]*\+([^>\n]*)"))
            foreach(Match name in Regex.Matches(m.Groups[1].Value,@"\w+")) names.Add(name.Value);
        return names;
    }
    public static string Describe(string signature){return signature+"\n>> "+notes[signature];}
    public static readonly string[][] Libraries=Resources.Read("libraries.txt").Trim().Split('\n').Select(x=>x.Split('|')).ToArray();
}
sealed class Suggest : Form {
    class Entry {public string Name,Kind,Hint,Prefix; public int Score;}
    readonly List<Entry> rows=new List<Entry>();
    readonly CodeBox box;
    int selected,row,caret;
    readonly Timer fade=new Timer{Interval=15};
    readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
    static readonly Regex symbols=new Regex(@"(?m)^\s*(?:input[ \t]+(?<inputs>[^\n{}]+)|(?:set\s+|for\s+)?(?<loop>\w+)\s+(?:in|from)\b|set\s+(?:ct\s+)?(?<var>[a-zA-Z_]\w*)|(?:async\s+)?(?:fn|function)\s+(?<fn>\w+)\((?<args>[^)\n]*)\))|[{}]");
    static readonly Regex skip=new Regex(@"""(?:\\.|[^""\\\n])*""?|>>[^\n]*");
    public Suggest(CodeBox editor){
        box=editor;
        DoubleBuffered=true; ShowInTaskbar=false; FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None;
        BackColor=Color.FromArgb(36,40,50);
        fade.Tick+=delegate{Opacity=Math.Min(1,0.65+clock.Elapsed.TotalMilliseconds/260);if(Opacity>=1)fade.Stop();};
        MouseMove+=(s,e)=>{int i=(e.Y-2)/Math.Max(1,row);if(i>=0 && i<rows.Count && i!=selected){selected=i;Invalidate();}};
        Disposed+=delegate{fade.Dispose();};
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
    public void RefreshItems(bool manual){
        if(!box.Focused || box.SelectionLength!=0){Hide();return;}
        string text=box.Content;
        caret=box.SelectionStart;
        int start=caret==0?0:text.LastIndexOf('\n',caret-1)+1;
        string line=text.Substring(start,caret-start).TrimStart();
        string prefix=Regex.Match(line,@"[a-zA-Z_]\w*$").Value;
        if((prefix==""&&!manual) || Regex.IsMatch(line,@"^(?:[^"">]|>(?!>)|""(?:\\.|[^""\\])*"")*(?:>>|""(?:\\.|[^""\\])*$)") ||
           (caret<text.Length && (char.IsLetterOrDigit(text[caret])||text[caret]=='_'))){Hide();return;}
        var options=new Dictionary<string,Entry>();
        Action<string,string,string,int,string> add=(name,kind,hint,score,match)=>{
            if(name.Length<=match.Length || !name.StartsWith(match,StringComparison.OrdinalIgnoreCase))return;
            Entry prev;
            if(options.TryGetValue(name,out prev)&&prev.Score>score)return;
            options[name]=new Entry{Name=name,Kind=kind,Hint=hint,Prefix=match,Score=score};
        };
        string before=text.Substring(Math.Max(0,start-60000),Math.Min(start,60000));
        string clean=skip.Replace(before,m=>new string(' ',m.Length));
        var scopes=new Stack<List<string>>();scopes.Push(new List<string>());
        string args="";
        foreach(Match m in symbols.Matches(clean)){
            if(m.Value=="{"){scopes.Push(args.Split(',').Select(x=>x.Trim()).ToList());args="";}
            else if(m.Value=="}"){if(scopes.Count>1)scopes.Pop();}
            else if(m.Groups["inputs"].Success)scopes.Peek().AddRange(m.Groups["inputs"].Value.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries));
            else if(m.Groups["fn"].Success)args=m.Groups["args"].Value;
            else if(m.Groups["loop"].Success)args=m.Groups["loop"].Value;
            else scopes.Peek().Add(m.Groups["var"].Value);
        }
        foreach(var list in scopes)foreach(var name in list) add(name,"local","Variable or parameter",100,prefix);
        foreach(Match m in Regex.Matches(skip.Replace(text.Substring(0,Math.Min(text.Length,120000))," "),@"(?m)^\s*(?:fn|function)\s+(\w+)\(([^)\n]*)\)"))
            add(m.Groups[1].Value+"()","fn",m.Value.Trim(),96,prefix);
        foreach(var word in "set input print fn async await use match case enum struct return if else while repeat increase decrease break continue try catch throw assert true false null endl from step and or not ct".Split(' '))
            add(word,"keyword",word=="input" ? "input name \"Your name? \"" : "Tab to insert",word=="input"?95:80,prefix);
        bool importing=line.StartsWith("+");
        if(importing) options.Clear();
        var imports=Reference.Imports(before+line);
        foreach(var lib in Reference.Libraries){
            bool loaded=imports.Contains(lib[0]);
            if(importing){if(!loaded)add(lib[0],"library",lib[1],100,prefix);continue;}
            foreach(var sig in lib.Skip(2)){
                string name=sig.Split('(')[0];
                if(loaded || manual || prefix.Length>=2)
                    add(name+"()",lib[0],(loaded?"": "Needs + "+lib[0]+"   ")+sig,loaded?90:40,prefix);
            }
        }
        if(!importing && line.Length>=2 && (caret==text.Length||text[caret]=='\n')){
            foreach(var group in before.Split('\n').Select(x=>x.Trim()).Where(x=>x.Length<=120 && x.StartsWith(line,StringComparison.Ordinal)).GroupBy(x=>x))
                add(group.Key,"repeat","Reuse a previous line",group.Count()>1?98:70,line);
        }
        rows.Clear(); rows.AddRange(options.Values.OrderByDescending(x=>x.Score).ThenBy(x=>x.Name.Length).ThenBy(x=>x.Name).Take(6));
        if(rows.Count==0){Hide();return;}
        selected=0; row=box.Font.Height+12;
        var point=box.PointToScreen(box.GetPositionFromCharIndex(caret-prefix.Length));
        var area=Screen.FromPoint(point).WorkingArea;
        Size=new Size(Math.Min(area.Width,Math.Max(360,row*14)),row*(rows.Count+1)+4);
        int y=point.Y+box.Font.Height+6;
        Location=new Point(Math.Max(area.Left,Math.Min(point.X-8,area.Right-Width)),y+Height>area.Bottom?Math.Max(area.Top,point.Y-Height-4):y);
        if(!Visible){
            bool animate=SystemInformation.IsMenuAnimationEnabled;
            Opacity=animate?0.65:1;
            Show(box.FindForm());
            if(animate){clock.Restart();fade.Start();}
        }
        Invalidate();
    }
    public bool HandleKey(Keys key){
        if(!Visible)return false;
        if(key==Keys.Escape){Hide();return true;}
        if(key==Keys.Up||key==Keys.Down){selected=(selected+(key==Keys.Up?-1:1)+rows.Count)%rows.Count;Invalidate();return true;}
        if(key!=Keys.Tab && key!=Keys.Enter)return false;
        var entry=rows[selected];
        Hide();
        if(box.SelectionStart!=caret||box.SelectionLength!=0)return false;
        string insert=entry.Name;
        bool call=insert.EndsWith("()")&&entry.Kind!="repeat";
        if(call&&caret<box.Content.Length&&box.Content[caret]=='('){insert=insert.Substring(0,insert.Length-2);call=false;}
        box.Select(caret-entry.Prefix.Length,entry.Prefix.Length);
        box.SelectedText=insert;
        if(call&&!entry.Hint.EndsWith("()"))box.SelectionStart--;
        return true;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        int i=(e.Y-2)/row;
        if(i>=0&&i<rows.Count){selected=i;HandleKey(Keys.Tab);}
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        using(var bold=new Font(box.Font,FontStyle.Bold))
        using(var tiny=Look.UI(9))
        using(var fill=new SolidBrush(Color.FromArgb(48,65,79)))
        using(var bar=new SolidBrush(Look.Cyan)){
            var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
            for(int i=0;i<rows.Count;i++){
                var a=rows[i];int y=2+i*row;
                if(i==selected){g.FillRectangle(fill,2,y,Width-4,row);g.FillRectangle(bar,2,y,3,row);}
                string typed=a.Name.Substring(0,a.Prefix.Length);
                int tag=Width/4;
                int w=Math.Min(Width-tag-14,TextRenderer.MeasureText(g,typed,bold,new Size(10000,1000),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width);
                TextRenderer.DrawText(g,typed,bold,new Rectangle(11,y,Width-tag-12,row),Look.Light,flags);
                TextRenderer.DrawText(g,a.Name.Substring(typed.Length),box.Font,new Rectangle(11+w,y,Width-tag-12-w,row),Look.Muted,flags);
                TextRenderer.DrawText(g,a.Kind,tiny,new Rectangle(Width-tag,y,tag-12,row),Look.Cyan,flags|TextFormatFlags.Right);
            }
            if(rows.Count>0)TextRenderer.DrawText(g,rows[selected].Hint,tiny,new Rectangle(11,Height-row-2,Width-22,row),Look.Light,flags);
            g.DrawRectangle(Pens.SlateGray,0,0,Width-1,Height-1);
        }
    }
}

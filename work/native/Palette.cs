using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class Choice {
    public readonly string Name,Key,Details;
    public readonly Glyph Symbol;
    public readonly Action Execute;
    public Choice(string name,Glyph symbol,string key,Action execute,string details="") {
        Name=name; Symbol=symbol; Key=key; Execute=execute; Details=details;
    }
    public override string ToString() { return Name; }
}

sealed class Palette : Form {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,string lp);
    readonly TextBox query=new TextBox();
    readonly ListBox results=new ListBox();
    readonly CodeBox preview=new CodeBox(10.5f);
    readonly ActionButton use;
    readonly Label empty=new Label();
    readonly Label keys=new Label();
    readonly List<Choice> choices;
    readonly int page,icon;
    readonly Font hint=Look.UI(9);
    Choice Current { get { return results.SelectedItem as Choice; } }

    public Palette(Form owner,int mode,List<Choice> entries,Func<int,int> px) {
        choices=entries;
        page=mode;
        icon=px(17);
        bool showDetails=page!=3;
        bool guide=page==2;
        Font=Look.UI(10);
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        BackColor=Look.Panel;
        ForeColor=Look.Light;
        Padding=new Padding(1);
        KeyPreview=true;
        StartPosition=FormStartPosition.Manual;
        Text=new[]{"Examples","Libraries","Kaze guide","Commands"}[mode];
        var area=Screen.FromControl(owner).WorkingArea;
        int w=Math.Min(px(showDetails ? 820 : 560),Math.Min(owner.Width-px(36),area.Width));
        int h=Math.Min(px(showDetails ? 534 : 410),Math.Min(owner.Height-px(88),area.Height));
        int frame=px(50)+px(44)+2;
        if (!showDetails) h=frame+Math.Max(1,(h-frame+px(18))/px(36))*px(36);
        int x=Math.Max(area.Left,Math.Min(area.Right-w,owner.Left+(owner.Width-w)/2));
        int y=Math.Max(area.Top,Math.Min(area.Bottom-h,owner.Top+px(82)));
        Bounds=new Rectangle(x,y,w,h);

        var header=new Panel { Dock=DockStyle.Top,Height=px(50),BackColor=Color.FromArgb(37,41,51) };
        var close=Look.Button("",px(44),Close);
        close.Symbol=Glyph.Close; close.GlyphSize=icon; close.AccessibleName="Close"; close.Dock=DockStyle.Right;
        close.BackColor=header.BackColor;
        header.Controls.Add(close);
        header.Paint+=(s,e)=>Ink.Icon(e.Graphics,Glyph.Search,Look.Cyan,px(16),(header.Height-icon)/2,icon);
        query.BorderStyle=BorderStyle.None;
        query.Font=Look.UI(11);
        query.BackColor=header.BackColor; query.ForeColor=Look.Light;
        query.AccessibleName="Search "+Text;
        query.Bounds=new Rectangle(px(46),(header.Height-query.PreferredHeight)/2,w-px(100),query.PreferredHeight);
        header.Controls.Add(query);

        var body=new Panel { Dock=DockStyle.Fill,BackColor=Look.Panel };
        Look.DarkScroll(results);
        results.BorderStyle=BorderStyle.None;
        results.BackColor=Look.Panel; results.ForeColor=Look.Light;
        results.IntegralHeight=false; results.DrawMode=DrawMode.OwnerDrawFixed;
        results.ItemHeight=px(page==0?54:36);
        results.Dock=showDetails ? DockStyle.Left : DockStyle.Fill;
        results.Width=Math.Min(px(page==0?245:216),w*2/5);
        results.DrawItem+=DrawRow;
        results.SelectedIndexChanged+=delegate { ShowChoice(); };
        if (showDetails) results.DoubleClick+=delegate { Accept(); };
        else results.MouseClick+=(s,e)=>{ if(results.IndexFromPoint(e.Location)>=0) Accept(); };
        results.MouseMove+=(s,e)=>{
            int index=results.IndexFromPoint(e.Location);
            if(!showDetails && index>=0 && index!=results.SelectedIndex) results.SelectedIndex=index;
        };
        results.Cursor=Cursors.Hand;
        if(showDetails) {
            var inset=new Panel { Dock=DockStyle.Fill,BackColor=Look.Canvas,Padding=new Padding(px(15)) };
            preview.ReadOnly=true;
            preview.WordWrap=true;
            preview.ForeColor=Look.Light;
            inset.Controls.Add(preview);
            body.Controls.Add(inset);
        }
        body.Controls.Add(results);
        empty.Text="No results"; empty.Dock=DockStyle.Fill;
        empty.ForeColor=Look.Muted; empty.TextAlign=ContentAlignment.MiddleCenter;
        body.Controls.Add(empty);
        empty.BringToFront();

        var bottom=new Panel { Dock=DockStyle.Bottom,Height=px(44),BackColor=header.BackColor };
        keys.Dock=DockStyle.Fill; keys.Font=hint; keys.ForeColor=Look.Muted;
        keys.TextAlign=ContentAlignment.MiddleLeft; keys.Padding=new Padding(px(14),0,0,0);
        keys.Text=guide ? "↑ ↓  Browse     Esc  Close" : "↑ ↓  Select     Enter  Confirm     Esc  Close";
        use=Look.Button("",px(178),Accept);
        use.Primary=true; use.BackColor=Look.Coral;
        use.Dock=DockStyle.Right; use.Visible=page<2;
        bottom.Controls.Add(keys); bottom.Controls.Add(use);
        Controls.Add(body); Controls.Add(bottom); Controls.Add(header);
        query.TextChanged+=delegate { Filter(); };
        Shown+=delegate {
            SendMessage(query.Handle,0x1501,new IntPtr(1),new[]{"Find an example by topic, name or code","Find a library or function","Search the guide","Search commands and open files"}[page]);
            Filter();
            query.Focus();
        };
        Deactivate+=delegate { if (!IsDisposed && Visible) BeginInvoke(new Action(Close)); };
        FormClosed+=delegate { hint.Dispose(); };
    }
    protected override void OnPaint(PaintEventArgs e) {
        using (var p=new Pen(Color.FromArgb(29,103,109))) e.Graphics.DrawRectangle(p,0,0,Width-1,Height-1);
    }
    void DrawRow(object sender,DrawItemEventArgs e) {
        if(e.Index<0 || e.Index>=results.Items.Count) return;
        var item=(Choice)results.Items[e.Index];
        bool selected=(e.State&DrawItemState.Selected)!=0;
        var box=e.Bounds;
        using(var fill=new SolidBrush(selected ? Color.FromArgb(8,49,53) : Look.Panel))
            e.Graphics.FillRectangle(fill,box);
        Ink.Icon(e.Graphics,item.Symbol,selected ? Look.Cyan : Look.Muted,icon*3/4,box.Y+(box.Height-icon)/2,icon);
        var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
        if(page==0){
            int left=icon*2+3;
            var title=new Rectangle(left,box.Y+box.Height/12,Math.Max(1,box.Width-left-icon/2),box.Height/2);
            var topic=new Rectangle(left,title.Bottom,title.Width,box.Height*2/5);
            TextRenderer.DrawText(e.Graphics,item.Name,Font,title,Look.Light,flags|TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics,item.Key,hint,topic,selected?Look.Cyan:Look.Muted,flags|TextFormatFlags.EndEllipsis);
            return;
        }
        int keySpace=item.Key.Length==0 ? 0 : Look.TextWidth(item.Key,hint)+icon;
        if(keySpace!=0) TextRenderer.DrawText(e.Graphics,item.Key,hint,new Rectangle(box.Right-keySpace-icon,box.Y,keySpace,box.Height),Look.Muted,flags|TextFormatFlags.Right);
        var label=new Rectangle(icon*2+3,box.Y,Math.Max(1,box.Width-keySpace-icon*3),box.Height);
        TextRenderer.DrawText(e.Graphics,item.Name,Font,label,Look.Light,flags|TextFormatFlags.EndEllipsis);
    }
    void Filter() {
        var words=query.Text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        results.BeginUpdate();
        results.Items.Clear();
        bool byTopic=page==0 && choices.Any(c=>c.Key.Equals(query.Text.Trim(),StringComparison.OrdinalIgnoreCase));
        foreach(var entry in choices) {
            if(byTopic && !entry.Key.Equals(query.Text.Trim(),StringComparison.OrdinalIgnoreCase))continue;
            string fields=entry.Name+" "+entry.Key+" "+entry.Details;
            if(words.All(word=>fields.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0)) results.Items.Add(entry);
        }
        if(page==0)keys.Text=results.Items.Count+" of "+choices.Count+" examples     ↑ ↓  Browse     Enter  Open";
        empty.Visible=results.Items.Count==0;
        if(results.Items.Count>0) results.SelectedIndex=0;
        else ShowChoice();
        results.EndUpdate();
    }
    void ShowChoice() {
        var entry=Current;
        use.Enabled=entry!=null && entry.Execute!=null;
        use.Text=entry==null ? "" : page==0 ? "Open example" : entry.Execute==null ? "Already included" : "Insert "+entry.Name;
        if(page==3) return;
        preview.SetCode(entry==null ? "" : entry.Details);
        preview.Highlight();
    }
    void Accept() {
        var choice=Current;
        if(choice==null || choice.Execute==null) return;
        Close();
        choice.Execute();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==Keys.Escape) { Close(); return true; }
        if(key==Keys.Enter) { Accept(); return true; }
        if((key==Keys.Down || key==Keys.Up) && results.Items.Count>0 && !preview.Focused) {
            results.SelectedIndex=(results.SelectedIndex+(key==Keys.Up ? -1 : 1)+results.Items.Count)%results.Items.Count;
            return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
}

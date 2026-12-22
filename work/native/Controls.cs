using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

enum Glyph {
    None, New, Open, Save, Down, Examples, Library, Guide, Play, Stop, File, Close, Plus, Minus,
    Console, Copy, Trash, Bottom, Side, Search, Check, Hide, Enter
}

static class Ink {
    public static Color Blend(Color from,Color to,float t) {
        return Color.FromArgb((int)(from.R+(to.R-from.R)*t),(int)(from.G+(to.G-from.G)*t),(int)(from.B+(to.B-from.B)*t));
    }
    public static void Icon(Graphics g,Glyph glyph,Color color,int x,int y,int size) {
        var state=g.Save();
        g.TranslateTransform(x,y);
        g.ScaleTransform(size/24f,size/24f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using (var p=new Pen(color,1.8f) { LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round })
        using (var fill=new SolidBrush(color)) {
            switch(glyph) {
                case Glyph.New: case Glyph.File:
                    g.DrawPolygon(p,new[]{new Point(5,2),new Point(14,2),new Point(20,8),new Point(20,22),new Point(5,22)});
                    g.DrawLines(p,new[]{new Point(14,2),new Point(14,8),new Point(20,8)});
                    g.DrawLine(p,9,14,16,14);
                    if (glyph==Glyph.New) g.DrawLine(p,12.5f,10.5f,12.5f,17.5f);
                    else g.DrawLine(p,9,18,14,18);
                    break;
                case Glyph.Open:
                    g.DrawLines(p,new[]{new Point(2,20),new Point(2,5),new Point(9,5),new Point(11,8),new Point(20,8),new Point(20,11)});
                    g.DrawPolygon(p,new[]{new Point(2,20),new Point(5,11),new Point(23,11),new Point(20,20)});
                    break;
                case Glyph.Save:
                    g.DrawPolygon(p,new[]{new Point(3,3),new Point(16,3),new Point(21,8),new Point(21,21),new Point(3,21)});
                    g.DrawRectangle(p,7,13,10,8); g.DrawRectangle(p,8,3,7,6); break;
                case Glyph.Down:
                    g.DrawLines(p,new[]{new Point(6,9),new Point(12,15),new Point(18,9)}); break;
                case Glyph.Examples:
                    g.DrawLines(p,new[]{new Point(7,6),new Point(1,12),new Point(7,18)});
                    g.DrawLines(p,new[]{new Point(17,6),new Point(23,12),new Point(17,18)});
                    g.DrawLine(p,14,3,10,21); break;
                case Glyph.Library:
                    g.DrawRectangle(p,2,4,8,7); g.DrawRectangle(p,14,4,8,7);
                    g.DrawRectangle(p,2,15,8,6); g.DrawRectangle(p,14,15,8,6); break;
                case Glyph.Guide:
                    g.DrawPolygon(p,new[]{new Point(2,4),new Point(8,4),new Point(12,6),new Point(16,4),new Point(22,4),
                        new Point(22,19),new Point(16,19),new Point(12,21),new Point(8,19),new Point(2,19)});
                    g.DrawLine(p,12,6,12,21); break;
                case Glyph.Play:
                    g.FillPolygon(fill,new[]{new Point(5,2),new Point(21,12),new Point(5,22)}); break;
                case Glyph.Stop: g.FillRectangle(fill,4,4,16,16); break;
                case Glyph.Close: g.DrawLine(p,6,6,18,18); g.DrawLine(p,6,18,18,6); break;
                case Glyph.Plus: case Glyph.Minus:
                    g.DrawLine(p,4,12,20,12);
                    if (glyph==Glyph.Plus) g.DrawLine(p,12,4,12,20);
                    break;
                case Glyph.Hide: g.DrawLine(p,4,12,20,12); break;
                case Glyph.Console:
                    g.DrawLines(p,new[]{new Point(3,5),new Point(10,12),new Point(3,19)});
                    g.DrawLine(p,12,19,21,19); break;
                case Glyph.Copy:
                    g.DrawRectangle(p,9,9,12,12);
                    g.DrawLines(p,new[]{new Point(5,15),new Point(3,15),new Point(3,3),new Point(15,3),new Point(15,5)}); break;
                case Glyph.Trash:
                    g.DrawLine(p,3,6,21,6); g.DrawRectangle(p,9,3,6,3);
                    g.DrawLines(p,new[]{new Point(5,6),new Point(6,21),new Point(18,21),new Point(19,6)});
                    g.DrawLine(p,10,10,10,17); g.DrawLine(p,14,10,14,17); break;
                case Glyph.Bottom: case Glyph.Side:
                    g.DrawRectangle(p,2,4,20,16);
                    if(glyph==Glyph.Bottom) g.DrawLine(p,2,13,22,13);
                    else g.DrawLine(p,14,4,14,20);
                    break;
                case Glyph.Search: g.DrawEllipse(p,3,3,13,13); g.DrawLine(p,14,14,21,21); break;
                case Glyph.Check:
                    g.DrawLines(p,new[]{new Point(3,12),new Point(9,18),new Point(21,5)}); break;
                case Glyph.Enter:
                    g.DrawLines(p,new[]{new Point(20,5),new Point(20,15),new Point(5,15)});
                    g.DrawLines(p,new[]{new Point(10,10),new Point(5,15),new Point(10,20)}); break;
            }
        }
        g.Restore(state);
    }
}

sealed class ActionButton : Button {
    public Glyph Symbol;
    public string Shortcut="";
    public bool ActiveTab,SearchField,Primary;
    public int GlyphSize;
    public Color IconColor=Color.Empty;
    readonly Timer fade=new Timer { Interval=15 };
    float hover;
    bool inside,pressed;
    public ActionButton() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        UseMnemonic=false; Cursor=Cursors.Hand; TabStop=false;
        Margin=Padding.Empty; Padding=Padding.Empty;
        BackColor=Look.Panel; ForeColor=Look.Light;
        fade.Tick+=delegate {
            hover=Math.Max(0,Math.Min(1,hover+(inside ? .21f : -.17f)));
            if (hover==0 || hover==1) fade.Stop();
            Invalidate();
        };
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); inside=true; fade.Start(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); inside=pressed=false; fade.Start(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); pressed=true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed=false; Invalidate(); }
    protected override void Dispose(bool disposing) { if(disposing) fade.Dispose(); base.Dispose(disposing); }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        int unit=Math.Max(1,Font.Height/12);
        Color hot=Primary ? Color.FromArgb(255,162,149) : Color.FromArgb(46,56,73);
        Color bg=Ink.Blend(BackColor,hot,hover);
        if(pressed) bg=Primary ? Color.FromArgb(240,97,88) : Color.FromArgb(57,70,88);
        g.Clear(bg);
        if(ActiveTab) {
            using(var brush=new SolidBrush(Look.Cyan)) g.FillRectangle(brush,0,0,Width,Math.Max(2,Height/19));
        }
        if(SearchField || (Focused && ShowFocusCues)) {
            using(var pen=new Pen(hover>.25f || Focused ? Look.Cyan : Look.Edge)) g.DrawRectangle(pen,0,0,Width-1,Height-1);
        }
        int sz=Symbol==Glyph.None ? 0 : GlyphSize;
        int gap=sz>0 && Text.Length>0 ? Math.Max(4,sz*2/5) : 0;
        int labelWidth=Text.Length==0 ? 0 : TextRenderer.MeasureText(g,Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
        int keyWidth=Shortcut=="" ? 0 : Look.TextWidth(Shortcut,Font)+sz/2;
        int x=SearchField ? sz*2/3 : Math.Max(0,(Width-sz-gap-labelWidth-keyWidth)/2);
        int y=pressed ? unit : 0;
        var ink=Primary ? Color.Black : Ink.Blend(ForeColor,Color.White,hover);
        if(sz>0) Ink.Icon(g,Symbol,IconColor.IsEmpty ? ink : IconColor,x,(Height-sz)/2+y,sz);
        var flags=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter;
        if(Text.Length>0) {
            var box=new Rectangle(x+sz+gap,y,Math.Max(1,Width-x-sz-gap-keyWidth),Height);
            if(Text.Contains("\n")) {
                box=new Rectangle(sz+gap+2,y,Width-sz-gap-4,Height);
                flags|=TextFormatFlags.HorizontalCenter;
            } else flags|=TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g,Text,Font,box,ink,flags);
        }
        if(keyWidth>0) {
            var keyBox=new Rectangle(SearchField ? Width-keyWidth-sz/2 : Width-x-keyWidth,y,keyWidth,Height);
            TextRenderer.DrawText(g,Shortcut,Font,keyBox,Primary ? Color.FromArgb(103,34,29) : Look.Muted,flags|TextFormatFlags.Right);
        }
    }
}

sealed class LiveSplit : SplitContainer {
    bool dragging,over;
    int origin,initial;
    public LiveSplit() {
        DoubleBuffered=true;
        IsSplitterFixed=true;
        MouseLeave+=delegate { over=false; Invalidate(); };
    }
    int PositionOnScreen() { return Orientation==Orientation.Vertical ? MousePosition.X : MousePosition.Y; }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left || !SplitterRectangle.Contains(e.Location)) return;
        origin=PositionOnScreen(); initial=SplitterDistance; dragging=Capture=true;
        Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        bool vertical=Orientation==Orientation.Vertical;
        over=SplitterRectangle.Contains(e.Location);
        Cursor=over || dragging ? (vertical ? Cursors.VSplit : Cursors.HSplit) : Cursors.Default;
        if(dragging) {
            int maximum=(vertical ? Width : Height)-Panel2MinSize-SplitterWidth;
            SplitterDistance=Math.Max(Panel1MinSize,Math.Min(maximum,initial+PositionOnScreen()-origin));
        }
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        dragging=Capture=false; Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) {
        base.OnMouseCaptureChanged(e);
        if (!Capture) dragging=false;
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if(Panel2Collapsed) return;
        var rect=SplitterRectangle;
        using (var bg=new SolidBrush(Look.Canvas)) e.Graphics.FillRectangle(bg,rect);
        using(var fill=new SolidBrush(dragging || over ? Look.Cyan : Look.Edge)) {
            int thickness=over || dragging ? 3 : 1;
            if(Orientation==Orientation.Vertical)
                e.Graphics.FillRectangle(fill,rect.X+(rect.Width-thickness)/2,rect.Y,thickness,rect.Height);
            else e.Graphics.FillRectangle(fill,rect.X,rect.Y+(rect.Height-thickness)/2,rect.Width,thickness);
        }
    }
}

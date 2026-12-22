using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Xml;

static class KazeMark {
    // Kaze.svg uses absolute moves, lines and cubic curves in a 100-unit square.
    static GraphicsPath Outline(string data) {
        var path=new GraphicsPath();
        var parts=data.Split(new[]{' ','\n','\r','\t'},StringSplitOptions.RemoveEmptyEntries);
        int i=0;
        Func<Point> point=()=>new Point(int.Parse(parts[i++]),int.Parse(parts[i++]));
        var current=Point.Empty;
        while (i<parts.Length) {
            switch (parts[i++]) {
                case "M": current=point(); break;
                case "L":
                    var end=point();
                    path.AddLine(current,end);
                    current=end;
                    break;
                case "C":
                    var first=point();
                    var second=point();
                    var last=point();
                    path.AddBezier(current,first,second,last);
                    current=last;
                    break;
                case "Z": path.CloseFigure(); break;
                default: throw new InvalidDataException("Unsupported path command in Kaze.svg");
            }
        }
        return path;
    }

    public static Bitmap Render(int size) {
        var svg=new XmlDocument { XmlResolver=null };
        using (var stream=typeof(KazeMark).Assembly.GetManifestResourceStream("Kaze.svg")) svg.Load(stream);
        var image=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using (var canvas=Graphics.FromImage(image)) {
            canvas.SmoothingMode=SmoothingMode.AntiAlias;
            canvas.PixelOffsetMode=PixelOffsetMode.Half;
            canvas.ScaleTransform(size/100f,size/100f);
            foreach (XmlElement shape in svg.GetElementsByTagName("path")) {
                using (var outline=Outline(shape.GetAttribute("d")))
                using (var brush=new SolidBrush(ColorTranslator.FromHtml(shape.GetAttribute("fill"))))
                    canvas.FillPath(brush,outline);
            }
        }
        return image;
    }
#if ICON_BUILD
    static Bitmap Document(int size) {
        var image=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using (var g=Graphics.FromImage(image))
        using (var paper=Outline("M 13 3 L 62 3 L 87 28 L 87 97 L 13 97 Z"))
        using (var fold=Outline("M 62 3 L 87 28 L 62 28 Z"))
        using (var slate=new SolidBrush(Color.FromArgb(22,33,40)))
        using (var edge=new Pen(Color.FromArgb(197,218,224),Math.Max(2f,90f/size)))
        using (var logo=Render((int)Math.Round(size*0.49))) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.ScaleTransform(size/100f,size/100f);
            g.FillPath(slate,paper);
            g.DrawPath(edge,paper);
            g.FillPath(edge.Brush,fold);
            g.ResetTransform();
            g.DrawImageUnscaled(logo,(size-logo.Width)/2,(int)Math.Round(size*0.35));
        }
        return image;
    }
    static void Main() {
        WriteIcon("Kaze.ico",Render);
        WriteIcon("KazeFile.ico",Document);
    }
    static void WriteIcon(string file,Func<int,Bitmap> render) {
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        using (var icon=new BinaryWriter(File.Create(file))) {
            icon.Write((ushort)0);
            icon.Write((ushort)1);
            icon.Write((ushort)sizes.Length);
            int offset=6+sizes.Length*16;
            using (var pixels=new MemoryStream()) {
                foreach (int size in sizes) {
                    int start=(int)pixels.Position;
                    using (var png=new MemoryStream())
                    using (var image=render(size)) {
                        image.Save(png,ImageFormat.Png);
                        png.WriteTo(pixels);
                    }
                    icon.Write((byte)size);
                    icon.Write((byte)size);
                    icon.Write((ushort)0);
                    icon.Write((ushort)1);
                    icon.Write((ushort)32);
                    icon.Write((int)pixels.Position-start);
                    icon.Write(offset+start);
                }
                icon.Write(pixels.ToArray());
            }
        }
    }
#endif
}

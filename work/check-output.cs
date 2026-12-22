// Compile with the .NET Framework csc and pass the path to the IDE executable.
using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
class CheckOutput {
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr h,int message,IntPtr wp,IntPtr lp);
    [STAThread] static void Main(string[] args) {
        var type=Assembly.LoadFrom(args[0]).GetType("KazeWindow",true);
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        // Exercise the real append and history paths without opening a user session.
        var window=FormatterServices.GetUninitializedObject(type);
        var field=type.GetField("output",flags);
        using(var box=(RichTextBox)Activator.CreateInstance(field.FieldType,true)){
            field.SetValue(window,box);
            type.GetField("writeAt",flags).SetValue(window,-1);
            box.ReadOnly=true;
            box.DetectUrls=false;
            box.Width=750;
            var append=type.GetMethod("Append",flags);
            var expected=new StringBuilder();
            try{
                for(int i=0;i<20;i++){
                    if(i==10)typeof(Control).GetMethod("RecreateHandle",flags).Invoke(box,null);
                    var style=SendMessage(box.Handle,0x400+205,IntPtr.Zero,IntPtr.Zero).ToInt32();
                    if((style&256)!=0)throw new Exception("Console beep enabled");
                    string batch=new string((char)('a'+i),65536)+"\n";
                    expected.Append(batch);
                    append.Invoke(window,new object[]{batch,Color.White});
                    if(!box.ReadOnly)throw new Exception("Console left editable");
                    if(!box.Text.EndsWith(batch)||box.TextLength>120000)throw new Exception("Display mismatch "+i+" length "+box.TextLength+" actual "+box.Text.Length+" max "+box.MaxLength+" end "+(box.Text.Length>0?(int)box.Text[box.Text.Length-1]:-1));
                }
                for(int i=0;i<32;i++){
                    string rows=new StringBuilder().Insert(0,"A line of text 12345\n",300).ToString();
                    append.Invoke(window,new object[]{rows,Color.White});
                    expected.Append(rows);
                    if(!box.ReadOnly||box.TextLength>120000||!box.Text.EndsWith(rows))
                        throw new Exception("Multiline rollover failed");
                }
                var history=(FileStream)type.GetField("history",flags).GetValue(window);
                history.Flush();
                history.Position=0;
                var actual=new StreamReader(history).ReadToEnd();
                if(actual!=expected.ToString())throw new Exception("History mismatch");
                Console.WriteLine("OK: quiet console, handle recreation, "+actual.Length+" characters retained.");
            }finally{type.GetMethod("CloseHistory",flags).Invoke(window,null);}
        }
    }
}

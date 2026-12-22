using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Globalization;
class KazeBench {
    // Use the release CLI assembly. Build a typed delegate once, outside the timer.
    static void Main(string[] args){
        var lib=Assembly.LoadFrom(args[1]);
        string answer="";
        Action<string> write=s=>answer+=s;
        var rt=Activator.CreateInstance(lib.GetType("Runtime"),write,new Func<string>(()=>""));
        var setSource=rt.GetType().GetMethod("SetSource");
        if(setSource!=null)setSource.Invoke(rt,new object[]{Path.GetFullPath("bench-"+args[0]+".kaze")});
        var compiler=Activator.CreateInstance(lib.GetType("Compiler"),rt,File.ReadAllText("bench-"+args[0]+".kaze"));
        var program=compiler.GetType().GetMethod("Compile").Invoke(compiler,null);
        typeof(KazeBench).GetMethod("Run").MakeGenericMethod(rt.GetType()).Invoke(null,new object[]{
            program,rt,new Action(()=>answer=""),new Func<string>(()=>answer),int.Parse(args[2])});
    }
    public static void Run<T>(Action<T> run,T rt,Action reset,Func<string> output,int rounds){
        var timer=new Stopwatch();
        for(int i=0;i<rounds;i++){
            reset();
            timer.Restart();
            run(rt);
            timer.Stop();
            Console.WriteLine(timer.Elapsed.TotalMilliseconds.ToString(CultureInfo.InvariantCulture)+" "+output());
        }
    }
}

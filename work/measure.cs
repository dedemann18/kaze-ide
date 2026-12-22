using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
class Measure {
    static int Main(string[] args) {
        foreach (var file in args) {
            string answer="";
            var runtime=new Runtime(s=>answer+=s,()=>"Kaze");
            try {
                var timer=Stopwatch.StartNew();
                var run=new Compiler(runtime,File.ReadAllText(file)).Compile();
                run(runtime);
                Console.WriteLine(file+" "+timer.Elapsed.TotalMilliseconds+" ms | "+answer.Trim().Replace("\n"," "));
                if (file.Contains("bench")) {
                    string expected=answer;
                    double[] times=new double[15];
                    for (int i=0;i<times.Length;i++) {
                        answer=""; timer.Restart(); run(runtime); timer.Stop();
                        if (answer!=expected) throw new Exception("inconsistent");
                        times[i]=timer.Elapsed.TotalMilliseconds;
                    }
                    Console.WriteLine("Kaze "+times.OrderBy(t=>t).ElementAt(7));
                }
            } catch (Exception e) { Console.WriteLine(file+" line "+runtime.Line+" "+e); return 1; }
        }
        return 0;
    }
}

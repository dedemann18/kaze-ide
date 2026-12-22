using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using E=System.Linq.Expressions.Expression;

// Lower the checked expression tree to a closed set of C++ operations.
// User identifiers never enter the generated source. Text is UTF-8 bytes.
sealed class Native {
    readonly StringBuilder code=new StringBuilder();
    readonly Dictionary<object,string> ids=new Dictionary<object,string>();
    readonly Dictionary<string,string> functions=new Dictionary<string,string>();
    readonly HashSet<string> numeric=new HashSet<string>();
    static bool Returns(E e){
        var block=e as BlockExpression;
        if(block!=null)return block.Expressions.Any(Returns);
        var branch=e as ConditionalExpression;
        if(branch!=null)return Returns(branch.IfTrue) && Returns(branch.IfFalse);
        var jump=e as GotoExpression;
        return jump!=null && jump.Kind==GotoExpressionKind.Return;
    }
    readonly Runtime runtime;
    Native(Runtime rt){runtime=rt;}
    string Id(object key) {
        string v;
        if(!ids.TryGetValue(key,out v)) ids[key]=v="v"+ids.Count;
        return v;
    }
    Exception Unsupported(string feature) {
        return new Exception("Native export does not support "+feature+". Use Run for the full language.");
    }
    string TypeName(Type t){
        if(t==typeof(double)) return "double";
        if(t==typeof(bool)) return "bool";
        if(t==typeof(int)) return "int";
        if(t==typeof(string)) return "std::string";
        if(t==typeof(Values) || t==typeof(object)) return "List";
        if(t==typeof(double[])) return "std::vector<double>";
        throw Unsupported(t.Name);
    }
    static E Unbox(E e) {
        while(e.NodeType==ExpressionType.Convert && e.Type==typeof(object)) e=((UnaryExpression)e).Operand;
        return e;
    }
    string Number(E e){
        e=Unbox(e);
        if(e.Type!=typeof(double)) throw Unsupported("a nonnumeric operand");
        return Expr(e);
    }
    static readonly Dictionary<ExpressionType,string> ops=new Dictionary<ExpressionType,string>{
        {ExpressionType.Add,"+"},{ExpressionType.Subtract,"-"},{ExpressionType.Multiply,"*"},
        {ExpressionType.Assign,"="},{ExpressionType.AddAssign,"+="},{ExpressionType.LessThan,"<"},
        {ExpressionType.LessThanOrEqual,"<="},{ExpressionType.GreaterThan,">"},
        {ExpressionType.GreaterThanOrEqual,">="},{ExpressionType.Equal,"=="},{ExpressionType.NotEqual,"!="},
        {ExpressionType.AndAlso,"&&"},{ExpressionType.OrElse,"||"}
    };
    string Expr(E e) {
        e=Unbox(e);
        var literal=e as ConstantExpression;
        if(literal!=null) {
            if(e.Type==typeof(double)){
                string s=((double)literal.Value).ToString("G17",CultureInfo.InvariantCulture);
                return s.IndexOfAny(new[]{'.','E'})<0 ? s+".0" : s;
            }
            if(e.Type==typeof(int))return ((int)literal.Value).ToString(CultureInfo.InvariantCulture);
            if(e.Type==typeof(bool))return (bool)literal.Value ? "true" : "false";
            if(e.Type==typeof(string)){
                var bytes=Encoding.UTF8.GetBytes((string)literal.Value);
                return "std::string(\""+String.Concat(bytes.Select(b=>"\\x"+b.ToString("X2")))+"\","+bytes.Length+")";
            }
        }
        if(e is ParameterExpression) return Id(e);
        var bin=e as BinaryExpression;
        if(bin!=null){
            string op;
            if(ops.TryGetValue(e.NodeType,out op)){
                string lhs=Expr(bin.Left),rhs=Expr(bin.Right);
                if(functions.Count!=0 && e.NodeType!=ExpressionType.Assign && e.NodeType!=ExpressionType.AddAssign &&
                    e.NodeType!=ExpressionType.AndAlso && e.NodeType!=ExpressionType.OrElse)
                    return "([&](){auto left="+lhs+";auto right="+rhs+";return left"+op+"right;}())";
                return "("+lhs+op+rhs+")";
            }
            if(e.NodeType==ExpressionType.ArrayIndex)return Expr(bin.Left)+"["+Expr(bin.Right)+"]";
            if(e.NodeType==ExpressionType.Power)return "std::pow("+Expr(bin.Left)+","+Expr(bin.Right)+")";
        }
        var u=e as UnaryExpression;
        if(u!=null){
            string x=Expr(u.Operand);
            switch(e.NodeType){
                case ExpressionType.Negate:return "(-("+x+"))";
                case ExpressionType.Not:return "(!("+x+"))";
                case ExpressionType.ArrayLength:return "double("+x+".size())";
                case ExpressionType.Convert:if(e.Type==typeof(double))return "double("+x+")";if(e.Type==typeof(int))return "int("+x+")";break;
                case ExpressionType.PostIncrementAssign:return "("+x+"++)";
                case ExpressionType.PostDecrementAssign:return "("+x+"--)";
            }
        }
        var ternary=e as ConditionalExpression;
        if(ternary!=null)return "("+Expr(ternary.Test)+"?"+Expr(ternary.IfTrue)+":"+Expr(ternary.IfFalse)+")";
        var call=e as MethodCallExpression;
        if(call!=null){
            var a=call.Arguments;
            string name=call.Method.Name;
            if(call.Method.DeclaringType==typeof(string) && name=="Concat" && a.Count==1 && a[0] is NewArrayExpression){
                return "([&](){std::string msg;"+String.Concat(((NewArrayExpression)a[0]).Expressions.Select(x=>"msg+="+Expr(x)+";"))+"return msg;}())";
            }
            if(call.Method.DeclaringType==typeof(Math)){
                string fn=name=="Ceiling" ? "ceil" : name=="Truncate" ? "trunc" : name.ToLowerInvariant();
                return "std::"+fn+"("+String.Join(",",a.Select(Number))+")";
            }
            if(call.Method.DeclaringType==typeof(Values) && name=="Number") {
                var index=(MethodCallExpression)a[0];
                return "read("+Expr(call.Object)+","+Number(index.Arguments[1])+")";
            }
            if(call.Method.DeclaringType==typeof(Values) && name=="Reserve")
                return "reserve("+Expr(call.Object)+","+Number(a[0])+")";
            if(call.Method.DeclaringType==typeof(object) && name=="Equals" && a.Count==2 &&
                Unbox(a[0]).Type==Unbox(a[1]).Type && (Unbox(a[0]).Type==typeof(string)||Unbox(a[0]).Type==typeof(bool)))
                return "([&](){auto left="+Expr(a[0])+";auto right="+Expr(a[1])+";return left==right;}())";
            if(call.Method.DeclaringType!=typeof(Runtime))throw Unsupported(name);
            switch(name){
                case "Add":
                    if(Unbox(a[0]).Type==typeof(string) && Unbox(a[1]).Type==typeof(string))
                        return "([&](){auto left="+Expr(a[0])+";left+="+Expr(a[1])+";return left;}())";
                    throw Unsupported("dynamic addition");
                case "Format":return "display("+Expr(a[0])+")";
                case "Print":return "out("+Expr(a[0])+")";
                case "Finite":return "safe("+Number(a[0])+")";
                case "Whole":case "Step":case "Prime":case "Divide":case "Mod":
                    return name.ToLowerInvariant()+"("+String.Join(",",a.Select(Number))+")";
                case "Num":
                    if(a[0].NodeType==ExpressionType.ArrayIndex)return Expr(a[0]);
                    return Number(a[0]);
                case "Truth":
                    if(Unbox(a[0]).Type!=typeof(double))throw Unsupported("dynamic conditions");
                    return "("+Number(a[0])+"!=0)";
                case "Make":return "make({"+String.Join(",",((NewArrayExpression)a[0]).Expressions.Select(Number))+"})";
                case "NumericSnapshot":return "values("+Expr(a[0])+")";
                case "Aggregate":
                    string op=(string)((ConstantExpression)a[1]).Value;
                    return "aggregate("+Expr(a[0])+","+(op=="sum" ? "0" : op=="mean" ? "1" : "2")+")";
                case "VectorOp":
                    string action=(string)((ConstantExpression)a[0]).Value;
                    return "combine("+Expr(a[1])+","+(action=="scale" ? "nullptr,"+Number(a[2])+",2" :
                        Expr(a[2])+",0,"+(action=="vectorAdd" ? "0" : "1"))+")";
                case "TextLength":
                case "Length":
                    if(Unbox(a[0]).Type==typeof(string))return "textLength("+Expr(a[0])+")";
                    if(name=="TextLength")throw Unsupported("dynamic text conversion");
                    if(Unbox(a[0]).Type!=typeof(Values))throw Unsupported("text length");
                    return "double(values("+Expr(a[0])+").size())";
                case "NumericRange":return "range("+Number(a[0])+","+Number(a[1])+")";
                case "Call":
                    string key=(string)((ConstantExpression)a[0]).Value;
                    if(!numeric.Contains(key))throw Unsupported(key+"() without a guaranteed numeric return");
                    return functions[key]+"({"+String.Join(",",((NewArrayExpression)a[1]).Expressions.Select(Number))+"})";
            }
            throw Unsupported(name);
        }
        throw Unsupported(e.NodeType.ToString());
    }
    void Declare(BlockExpression b){
        foreach(var v in b.Variables)code.AppendLine(TypeName(v.Type)+" "+Id(v)+"{};");
    }
    void Emit(E e){
        if(e.NodeType==ExpressionType.Default)return;
        var block=e as BlockExpression;
        if(block!=null){
            code.AppendLine("{"); Declare(block);
            foreach(var x in block.Expressions)Emit(x);
            code.AppendLine("}");return;
        }
        var branch=e as ConditionalExpression;
        if(branch!=null && e.Type==typeof(void)){
            code.AppendLine("if("+Expr(branch.Test)+"){");Emit(branch.IfTrue);
            code.AppendLine("}else{");Emit(branch.IfFalse);code.AppendLine("}");return;
        }
        var loop=e as LoopExpression;
        if(loop!=null){
            code.AppendLine("for(;;){");Emit(loop.Body);code.AppendLine("}"+Id(loop.BreakLabel)+":;");return;
        }
        var jump=e as GotoExpression;
        if(jump!=null){
            if(jump.Kind==GotoExpressionKind.Return){code.AppendLine("return "+Number(jump.Value)+";");return;}
            code.AppendLine("goto "+Id(jump.Target)+";");return;
        }
        var label=e as LabelExpression;
        if(label!=null){code.AppendLine(Id(label.Target)+":;");return;}
        var assign=e as BinaryExpression;
        if(assign!=null && assign.NodeType==ExpressionType.Assign && assign.Left is MemberExpression){
            runtime.Line=(int)((ConstantExpression)assign.Right).Value;
            code.AppendLine("line="+runtime.Line+";");return;
        }
        if(e.NodeType==ExpressionType.Convert && ((UnaryExpression)e).Operand is MethodCallExpression)e=((UnaryExpression)e).Operand;
        var call=e as MethodCallExpression;
        if(call!=null && call.Method.Name=="PushNumber"){
            code.AppendLine("push("+Expr(call.Arguments[0])+","+Number(call.Arguments[1])+");");return;
        }
        if(call!=null && call.Method.Name=="Call"){
            string fn;
            if(functions.TryGetValue((string)((ConstantExpression)call.Arguments[0]).Value,out fn)){
                code.AppendLine(fn+"({"+String.Join(",",((NewArrayExpression)call.Arguments[1]).Expressions.Select(Number))+"});");
                return;
            }
        }
        code.AppendLine(Expr(e)+";");
    }
    string Program(BlockExpression root){
        Declare(root);
        var defs=root.Expressions.OfType<BinaryExpression>().Where(x=>x.Right is LambdaExpression).ToList();
        foreach(var fn in defs){
            string name=(string)((ConstantExpression)((IndexExpression)fn.Left).Arguments[0]).Value;
            functions[name]=Id(fn);
            if(Returns(((LambdaExpression)fn.Right).Body))numeric.Add(name);
            code.AppendLine("std::function<double(const std::vector<double>&)> "+Id(fn)+";");
        }
        foreach(var fn in defs){
            var lambda=(LambdaExpression)fn.Right;
            code.AppendLine(Id(fn)+"=[&](const std::vector<double>& "+Id(lambda.Parameters[0])+")->double{Frame frame;");
            Emit(lambda.Body);code.AppendLine("return 0.;};");
        }
        foreach(var e in root.Expressions)if(!(e is BinaryExpression && ((BinaryExpression)e).Right is LambdaExpression))Emit(e);
        return Resources.Read("Console.cpp").Replace("// PROGRAM",code.ToString());
    }
    public static string Generate(Runtime rt,string source){
        return new Native(rt).Program(new Compiler(rt,source).NativeTree());
    }
    public static string FindCompiler(){
        string configured=Environment.GetEnvironmentVariable("KAZE_CXX");
        if(!String.IsNullOrEmpty(configured) && Path.IsPathRooted(configured) && File.Exists(configured)) return configured;
        foreach(string entry in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
            string dir=entry.Trim('"');
            if(!Path.IsPathRooted(dir)) continue;
            string path=Path.Combine(dir,"clang++.exe");
            if(File.Exists(path))return path;
        }
        string settings=Path.Combine(Path.GetDirectoryName(typeof(Native).Assembly.Location),"Kaze.compiler");
        if(File.Exists(settings)){
            string path=File.ReadAllText(settings).Trim();
            if(Path.IsPathRooted(path) && String.Equals(Path.GetFileName(path),"clang++.exe",StringComparison.OrdinalIgnoreCase) && File.Exists(path))return path;
        }
        return null;
    }
    const string Flags="-std=c++17 -O3 -ffp-contract=off -static -s main.cpp -o app.exe";
    static string Digest(byte[] bytes){
        using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    static bool Cache(string compiler,string cpp,string binary,bool save){
        try {
            var tool=new FileInfo(compiler);
            string key=Digest(Encoding.UTF8.GetBytes(tool.FullName+"|"+tool.LastWriteTimeUtc.Ticks+"|"+tool.Length+"|"+Flags+"|"+cpp));
            var dir=Directory.CreateDirectory(Path.Combine(Project.Home,"Builds"));
            string path=Path.Combine(dir.FullName,key+".bin");
            if(!save){
                if(!File.Exists(path)||!File.Exists(path+".hash"))return false;
                byte[] bytes=File.ReadAllBytes(path);
                if(Digest(bytes)!=File.ReadAllText(path+".hash"))return false;
                File.WriteAllBytes(binary,bytes);return true;
            }
            byte[] data=File.ReadAllBytes(binary);
            File.WriteAllBytes(path,data);
            File.WriteAllText(path+".hash",Digest(data));
            foreach(var old in dir.GetFiles("*.bin").Where(f=>f.Name.Length==68 && File.Exists(f.FullName+".hash")).OrderByDescending(f=>f.LastWriteTimeUtc).Skip(16)){
                if(old.Name.Take(64).All(ch=>Uri.IsHexDigit(ch))){File.Delete(old.FullName+".hash");old.Delete();}
            }
        } catch(IOException){}catch(UnauthorizedAccessException){}
        return false;
    }
    public static void Build(string cpp,string output,string compiler,bool overwrite){
        if(compiler==null)throw new Exception("Set KAZE_CXX to the full path of clang++.exe or put Clang on PATH.");
        output=Path.GetFullPath(output);
        if(!String.Equals(Path.GetExtension(output),".exe",StringComparison.OrdinalIgnoreCase) ||
           String.Equals(output,typeof(Native).Assembly.Location,StringComparison.OrdinalIgnoreCase))
            throw new Exception("Choose a new .exe file for the console program.");
        if(!overwrite && File.Exists(output))throw new Exception("Output already exists. Choose a new name.");
        string folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Kaze-"+Guid.NewGuid().ToString("N"))).FullName;
        try{
            string app=Path.Combine(folder,"app.exe");
            if(!Cache(compiler,cpp,app,false)){
            File.WriteAllText(Path.Combine(folder,"main.cpp"),cpp);
            var info=new ProcessStartInfo(compiler,Flags){
                WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true
            };
            info.EnvironmentVariables["PATH"]=Path.GetDirectoryName(compiler)+";"+info.EnvironmentVariables["PATH"];
            using(var process=Process.Start(info)){
                string log=process.StandardError.ReadToEnd();
                process.WaitForExit();
                if(process.ExitCode!=0) throw new Exception("Clang failed. "+log.Substring(0,Math.Min(1200,log.Length)));
            }
            Cache(compiler,cpp,app,true);
            }
            string temp=Path.Combine(Path.GetDirectoryName(output),Guid.NewGuid().ToString("N")+".tmp");
            File.Copy(Path.Combine(folder,"app.exe"),temp);
            try {
                if(overwrite && File.Exists(output)) File.Replace(temp,output,null);
                else File.Move(temp,output);
            } finally {if(File.Exists(temp))File.Delete(temp);}
        } finally { Directory.Delete(folder,true); }
    }
}

using System; using System.Diagnostics;
class Bench{
 static double run(int k,int n){
 if(k==3){int t=0;for(int i=1;i<=n;i++){if(i%17<8)t+=i%97;else t-=i%13;}return t;}
if(k>=4){string s1=System.IO.File.ReadAllText("fixture.txt");return k==4?s1.Length:s1.IndexOf("END!",StringComparison.Ordinal);}
if(k==0){
 int c=0;
 for(int i=2;i<=n;i++){
  int d=2;
  while(d*d<=i && i%d!=0)d++;
  if(d*d>i)c++;
 }
 return c;
}
double s=0;
if(k==1){for(int i=1;i<=n;i++)s+=Math.Sqrt(i);return s;}
double[] a=new double[n];
for(int i=0;i<n;i++)a[i]=i+1;
for(int i=0;i<n;i++)s+=a[i];
return s;
 }
 public static void Main(string[] v){
 int k=int.Parse(v[0]),n=int.Parse(v[1]);
 for(int j=0;j<int.Parse(v[2]);j++){
 var t=Stopwatch.StartNew();double r=run(k,n);t.Stop();Console.WriteLine(t.Elapsed.TotalMilliseconds+" "+r);
 }
 }
}

using System; using System.Diagnostics;
class Bench{
 static double run(int k,int n){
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

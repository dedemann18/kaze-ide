
class Bench{
 static double run(int k,int n) throws Exception{
 if(k==3){int t=0;for(int i=1;i<=n;i++){if(i%17<8)t+=i%97;else t-=i%13;}return t;}
if(k>=4){String s1=java.nio.file.Files.readString(java.nio.file.Path.of("fixture.txt"));return k==4?s1.length():s1.indexOf("END!");}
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
if(k==1){for(int i=1;i<=n;i++)s+=Math.sqrt(i);return s;}
double[] a=new double[n];
for(int i=0;i<n;i++)a[i]=i+1;
for(int i=0;i<n;i++)s+=a[i];
return s;
 }
 public static void main(String[] v) throws Exception{
 int k=Integer.parseInt(v[0]),n=Integer.parseInt(v[1]);
 for(int j=0;j<Integer.parseInt(v[2]);j++){
 long t=System.nanoTime();double r=run(k,n);System.out.println((System.nanoTime()-t)/1e6+" "+r);
 }
 }
}

#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#include <windows.h>

__attribute__((noinline)) double run(int k,int n){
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
if(k==1){for(int i=1;i<=n;i++)s+=sqrt(i);return s;}
double *a=(double*)malloc(n*sizeof(double));
for(int i=0;i<n;i++)a[i]=i+1;
for(int i=0;i<n;i++)s+=a[i];
free(a);
return s;
}
int main(int argc,char **v){
 volatile int n=atoi(v[2]); int k=atoi(v[1]);LARGE_INTEGER a,b,f;QueryPerformanceFrequency(&f);
 for(int j=0;j<atoi(v[3]);j++){
 QueryPerformanceCounter(&a);
 double r=run(k,n);
 QueryPerformanceCounter(&b);
 printf("%.8f %.12f\n",1000.0*(b.QuadPart-a.QuadPart)/f.QuadPart,r);
 }
}

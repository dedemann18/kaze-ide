#include <string.h>
#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#include <windows.h>

__attribute__((noinline)) double run(int k,int n){
if(k==3){int t=0;for(int i=1;i<=n;i++){if(i%17<8)t+=i%97;else t-=i%13;}return t;}
if(k>=4){
 FILE* fp=fopen("fixture.txt","rb");if(!fp)abort();
 char* buf=(char*)malloc(n+1);size_t got=fread(buf,1,n,fp);fclose(fp);
 buf[got]=0;double val=k==4?strlen(buf):(size_t)(strstr(buf,"END!")-buf);
 free(buf);return val;
}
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

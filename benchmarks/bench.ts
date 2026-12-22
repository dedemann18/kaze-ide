function run(k:number,n:number):number{
if(k==3){let t=0;for(let i=1;i<=n;i++){if(i%17<8)t+=i%97;else t-=i%13;}return t;}
if(k>=4){const str=require("fs").readFileSync("fixture.txt","utf8");return k===4?str.length:str.indexOf("END!");}
if(k==0){
 let c=0;
 for(let i=2;i<=n;i++){
  let d=2;
  while(d*d<=i && i%d!=0)d++;
  if(d*d>i)c++;
 }
 return c;
}
let s=0;
if(k==1){for(let i=1;i<=n;i++)s+=Math.sqrt(i);return s;}
let a=new Float64Array(n);
for(let i=0;i<n;i++)a[i]=i+1;
for(let i=0;i<n;i++)s+=a[i];
return s;
}
const [k,n,m]=process.argv.slice(2).map(Number);
for(let j=0;j<m;j++){
 const t=performance.now(),r=run(k,n);
 console.log(performance.now()-t,r);
}

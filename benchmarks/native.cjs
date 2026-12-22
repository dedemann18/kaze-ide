// First run the IDE's Kaze.exe --native bench-primes.kaze prime-native.exe
const {spawnSync}=require('child_process'),fs=require('fs');
const samples={};
const commands=[process.argv[2]||'prime-native.exe','Kaze.exe bench-primes.kaze','cpp.exe 0 50000 1','rust.exe 0 50000 1'];
for(let i=0;i<10;i++)for(let j=0;j<4;j++){
 const [exe,...args]=commands[(i+j)%4].split(" ");
 const start=performance.now(),p=spawnSync(exe,args,{encoding:'utf8',windowsHide:true}),ms=performance.now()-start;
 if(p.status!==0||Number(p.stdout.trim().split(/\s+/).at(-1))!==5133)throw Error(exe);
 if(i)(samples[require('path').basename(exe)]??=[]).push(ms);
}
fs.writeFileSync('native.json',JSON.stringify(samples,null,2));
for(let [name,v] of Object.entries(samples))console.log(name,v.sort((a,b)=>a-b)[4]);

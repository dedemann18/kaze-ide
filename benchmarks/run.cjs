const fs=require('fs'), {spawnSync}=require('child_process');
const cmds={Kaze:'warm.exe',Rust:'rust.exe',C:'c.exe','C++':'cpp.exe','C#':'cs.exe',Go:'golang.exe',Java:'java -cp . Bench',Python:'python bench.py',PHP:'php -n bench.php',JavaScript:'node bench.js',TypeScript:'node bench.ts',PowerShell:'pwsh -NoLogo -NoProfile -NonInteractive -File bench.ps1'};
const tasks=['primes','math','list'],limit=[50000,200000,100000],answers=[5133,59628702.79899978,5000050000];
const median=v=>[...v].sort((a,b)=>a-b)[Math.floor(v.length/2)];
const rows=[];
function sample(lang,i,m,fresh){
 let [cmd,...args]=cmds[lang].split(' ');
 if(lang==='Kaze'){
 if(fresh){cmd='Kaze.exe';args=['bench-'+tasks[i]+'.kaze']}
 else args=[tasks[i],0,m];
 } else args.push(i,limit[i],m);
 const t=performance.now(),p=spawnSync(cmd,args.map(String),{encoding:'utf8',timeout:45000,windowsHide:true}),wall=performance.now()-t;
 if(p.status!==0)throw Error(lang+' '+p.error+' '+p.stderr+' '+p.stdout);
 const lines=p.stdout.trim().split(/\r?\n/);
 if(lines.length!==m)throw Error(lang+' rows '+lines.length);
 return lines.map(line=>{
 const nums=line.trim().split(/\s+/).map(Number);
 if(Math.abs(nums.at(-1)-answers[i])>(i===1?0.00001:0)||!Number.isFinite(nums.at(-1))||(!fresh&&!(nums[0]>0)))throw Error(lang+' wrong '+line);
 return fresh?wall:nums[0];
 })
}
const quick=process.argv.includes('--check'),names=Object.keys(cmds);
for(let round=0;round<(quick?1:3);round++){
 for(let j=0;j<names.length;j++){
 const lang=names[(j*5+round*7)%names.length];
 const warm=tasks.map((_,i)=>sample(lang,i,quick?2:24,false).slice(quick?1:9));
 const fresh=Array.from({length:quick?1:3},()=>sample(lang,0,1,true)[0]);
 rows.push({lang,round,primes:warm[0],math:warm[1],list:warm[2],fresh});
 console.log(round,lang,...warm.map(a=>median(a).toFixed(4)),median(fresh).toFixed(2));
 if(!quick)fs.writeFileSync('samples.json',JSON.stringify(rows,null,2))
 }}
if(!quick){
 const summary=names.map(lang=>[lang,...[...tasks,'fresh'].map(k=>median(rows.filter(r=>r.lang===lang).flatMap(r=>r[k])))]);
 summary.sort((a,b)=>a[1]-b[1]);
 fs.writeFileSync('results.csv','Language,Primes_ms,SquareRoots_ms,List_ms,LaunchWithPrimes_ms\n'+summary.map(r=>r.join(',')).join('\n')+'\n');
}

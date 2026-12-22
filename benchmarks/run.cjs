const fs=require('fs'), {spawnSync}=require('child_process');
const cmds={OldCore:"warm.exe",Previous:"warm.exe",Core:"warm.exe",Kaze:'warm.exe',Rust:'rust.exe',C:'c.exe','C++':'cpp.exe','C#':'cs.exe',Go:'golang.exe',Java:'java -cp . Bench',Python:'python bench.py',PHP:'php -n bench.php',JavaScript:'node bench.js',TypeScript:'node bench.ts',PowerShell:'pwsh -NoLogo -NoProfile -NonInteractive -File bench.ps1'};
const tasks=['primes','math','list','branch','read','search'],limit=[50000,200000,100000,200000,262144,262144],answers=[5133,59628702.79899978,5000050000,3882125,262144,262140];
const median=v=>[...v].sort((a,b)=>a-b)[Math.floor(v.length/2)];
const rows=[];
const payload="kaze".repeat(65535)+"END!";
if(!fs.existsSync("fixture.txt"))fs.writeFileSync("fixture.txt",payload,{flag:"wx"});
if(fs.readFileSync("fixture.txt","utf8")!==payload)throw Error("Unexpected fixture");
function sample(lang,i,m,fresh){
 let [cmd,...args]=cmds[lang].split(' ');
 if(cmd==='warm.exe'){
 const binary=lang==='OldCore'?'kaze-core.exe':lang==='Core'?'core.exe':lang==='Previous'?'previous.exe':'Kaze.exe';
 if(fresh){cmd=binary;args=['bench-'+tasks[i]+'.kaze']}
 else args=[tasks[i],binary,m];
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
 const lang=names[(j*11+round*7)%names.length];
 const warm=tasks.map((_,i)=>lang.endsWith('Core') && ![0,3].includes(i)?[]:sample(lang,i,quick?2:24,false).slice(quick?1:9));
 const fresh=Array.from({length:quick?1:3},()=>sample(lang,0,1,true)[0]);
 rows.push({lang,round,primes:warm[0],math:warm[1],list:warm[2],branch:warm[3],read:warm[4],search:warm[5],fresh});
 console.log(round,lang,...warm.map(a=>median(a)?.toFixed(4)??"-"),median(fresh).toFixed(2));
 if(!quick)fs.writeFileSync('samples.json',JSON.stringify(rows,null,2))
 }}
if(!quick){
 const summary=names.map(lang=>[lang,...[...tasks,'fresh'].map(k=>median(rows.filter(r=>r.lang===lang).flatMap(r=>r[k])))]);
 summary.sort((a,b)=>a[1]-b[1]);
 fs.writeFileSync('results.csv','Language,Primes_ms,SquareRoots_ms,List_ms,Branch_ms,Read_ms,SearchWithRead_ms,LaunchWithPrimes_ms\n'+summary.map(r=>r.join(',')).join('\n')+'\n');
}

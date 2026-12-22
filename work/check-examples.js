const fs = require("node:fs");
const path = require("node:path");
const assert = require("node:assert/strict");
const {spawnSync} = require("node:child_process");
const exe = process.argv[2] || "outputs/Kaze.exe";
const folder = fs.mkdtempSync("work/example-check-");
const rows = fs.readFileSync("work/native/examples.txt","utf8").trim().split(/\r?\n/).map(x=>x.split("|"));
const all = fs.readdirSync("work/native").filter(f=>f.endsWith(".kaze"));
assert.deepEqual(rows.map(row=>row[0]+".kaze").sort(), all.sort());
const input = {greeting:"Mira",double:"4",table:"5",temperature:"20",guess:"4\n6\n5",
    palindrome:"Never odd or even",quiz:"EARTH\n3\nIce",adventure:"left\nsing"};
const want = {double:"you get 16.",table:"5 x 10 = 50",staircase:"######",temperature:"68.0 F",
    quiz:"3 out of 3",adventure:"harmony",palindrome:"same both ways",words:"rain appears 2",
    leaderboard:"Winner: Theo!",postcard:"Greetings from",rainfall:"26 mm",books:"A Day on Mars has 74 pages."};
input.badge="Sam";
Object.assign(want,{
  "tickets": "Total = 12",
  "badge": "Welcome, Sam!",
  "door": "Open",
  "evening": "10:00",
  "savings": "4 weeks",
  "relay": "Double = 24",
  "packing": "First = map",
  "warmdays": "3 warm days",
  "labels": "JUICE",
  "shelf": "42 pages",
  "alias": "Copy = 7",
  "checkarea": "Both tests passed"
});
function run(name, answer="", expected=""){
    const file=path.join(folder,name+".kaze");
    fs.copyFileSync("work/native/"+name+".kaze",file);
    const result=spawnSync(exe,["--run",file],{encoding:"utf8",input:answer+"\n",timeout:10000});
    assert.equal(result.status,0,name+": "+(result.error||result.stderr));
    assert(result.stdout.includes(expected),name+": "+result.stdout);
    return result.stdout;
}
let count=0;
for(const [name,topic,title,challenge] of rows){
    assert(topic && title && challenge);
    if(["flashcards","counter","notes","paint"].includes(name))continue;
    const out=run(name,input[name],want[name]);
    if(name==="guess")assert(/You found it!|It was [1-7]\./.test(out));
    count++;
}
run("adventure","right","sunlit pond");
run("palindrome","hello","different word");
run("quiz","air\n4\nsnow","0 out of 3");
run("double","-2.5","you get -10.");
run("books","","A Pocket of Stars");
run("rainfall","","already exists");
assert.equal(fs.readFileSync(path.join(folder,"Kaze-rain.png")).toString("ascii",1,4),"PNG");
fs.writeFileSync(path.join(folder,"Kaze-postcard.txt"),"saved text");
run("postcard","","saved text");
console.log("Passed "+count+" console examples, repeat runs, alternative answers and catalog checks.");


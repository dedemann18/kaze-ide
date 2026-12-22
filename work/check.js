const {spawnSync} = require("node:child_process");
const assert = require("node:assert/strict");
const primes = require("node:fs").readFileSync("outputs/primes.kaze","utf8");
async function run(source) {
    require("node:fs").writeFileSync("work/test.kaze",source);
    const r=spawnSync("outputs/Kaze.exe",["--run","work/test.kaze"],{encoding:"utf8",input:"8\n",timeout:3500});
    if(r.status!==0) throw new Error(r.stderr || r.error);
    return r.stdout.replaceAll("\r","");
}
(async () => {
    for (const [count,last] of [[0,undefined],[1,2],[10,29],[100,541],[1000,7919]]) {
        const values = (await run(primes.replace("i 10","i "+count))).trimEnd().split("\n").slice(2).map(Number);
        assert.equal(values.length,count);
        assert.equal(values.at(-1),last);
    }
    const checks = [
        ['input n\nprint n+1','9'],
        ['input n ""\nprint n*2','16'],
        ['set x 4\nset p &x\nset *p 21\nprint "v " *p endl','v 21\n'],
        ['set a [1, [2,3]]\nset a[1][0] 7\nprint a','[1, [7, 3]]'],
        ['set a (2+3)*4\nprint a','20'],
        ['set a []\nprint len(a)','0'],
        ['set a [5]\nprint a[0]','5'],
        ['i from 5 1 step -2 {\n print i\n}','531'],
        ['set x 0\nwhile true {\n set x x+1\n if x == 3 { continue }\n if x > 4 { break }\n print x\n}','124'],
        ['if false { print 1 } else if true {print 2} else {print 3}', '2'],
        ['print ">> hi" endl >> yes','>> hi\n'],
        ['fn add(a,b) { return a+b }\nprint add(4,5)','9'],
        ['input value "n"\nprint number(value) + 1','n9'],
        ['set ct x 6\nprint x','6'],
        ['set x 0\nset x "purple"\nprint x','purple'],
        ['set a [1,2]\nset a[0] 3\nprint a','[3, 2]'],
        ['print false and (1/0) endl true or (1/0)','false\ntrue'],
        ['+ lists\nset a [2]\nset p &a[0]\npush(a,3)\nset *p 4\nprint a','[4, 3]'],
    ];
    for (const [code,result] of checks) assert.equal(await run(code),result);
    for (const [code,pattern] of [
        ['set ct x 5\nset x 2',/change a constant/],
        ['set ct x 5\nset p &x\nset *p 0',/change a constant/],
        ['set z [1]\nprint z[1]',/no item at index/],
        ['print 2/0',/zero/],
        ['print sqrt(4)',/math/],
        ['print "abc',/Close/],
        ['print *7',/pointer/],
        ['i from 1 2 step 0 {\n}',/step/],
        ['function add(n){return n}',/fn/],
        ['set constant n 3',/set ct/],
        ['i from (1,3) {print i}',/without parentheses/],
        ['set a input("name")',/input followed/],
        ['+ missing',/library/],
        ['+"missing"',/library/],
        ['+ time\nsleep(1)',/removed/],
        ['fn f() {return f()}\nf()',/too deep/],
    ]) await assert.rejects(run(code),pattern);
    console.log("Passed primes for 0, 1, 10, 100, 1000, plus",checks.length,"programs and 16 error cases.");
})().catch(err=>{console.error(err);process.exitCode=1;});


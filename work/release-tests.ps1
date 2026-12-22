param([string]$Kaze="outputs/Kaze.exe")
$ErrorActionPreference="Stop"
$Kaze=(Resolve-Path $Kaze).Path
$dir=(New-Item -ItemType Directory -Path "work/verify-$(New-Guid)").FullName
$oldHome=$env:KAZE_HOME
$oldRegistry=$env:KAZE_REGISTRY
try {
 $env:KAZE_HOME="$dir/home"
 $env:KAZE_REGISTRY="$dir/share"
 function Invoke-KazeTest([string[]]$Params) {
    $out=& $Kaze @Params 2>&1 | Out-String
    if($LASTEXITCODE){throw "Failed $Params $out"}
    $out.Trim()
 }
 'fn twice(n){return n*2}'|Set-Content "$dir/twins.kz"
 'fn plus(a, b = 1){return a+b}'|Set-Content "$dir/add.kz"
 @'
+ "add.kz"
+ "add.kz"
use twins
+ testing
set value int twice(plus(20))
value += 3
expect(value,45)
print "Total {value}" endl
'@|Set-Content "$dir/main.kz"
 Invoke-KazeTest @("publish","$dir/twins.kz")
 Invoke-KazeTest @("install","twins")
 if((Invoke-KazeTest @("--run","$dir/main.kz")) -cne "Total 45"){throw "Import mismatch"}
 Copy-Item work/features.kz $dir
 Invoke-KazeTest @("--run","$dir/features.kz")
 foreach($file in "work/packed-tests.kaze","work/optimizer.kaze","work/native/totals.kaze","work/language-check.kz"){
    Invoke-KazeTest @("--run",$file)
 }
 foreach($file in "$dir/main.kz","work/native/jobs.kaze","work/native/team.kaze","work/native/primes.kaze") {
    $binary=Join-Path $dir ([IO.Path]::GetFileNameWithoutExtension($file)+".exe")
    Invoke-KazeTest @("--build",$file,$binary)
    $expected=Invoke-KazeTest @("--run",$file)
    $actual=& $binary | Out-String
    if($actual.Trim() -cne $expected -or $LASTEXITCODE){throw "Export mismatch on $file"}
 }
 @'
+ files strings
set content "oak🌱"
writeFile("sample.txt",content)
assert readFile("sample.txt") is content
assert readLines("sample.txt")[0] is content
assert findText(content,"🌱") is 3
'@|Set-Content "$dir/lines.kz"
 Invoke-KazeTest @("--run","$dir/lines.kz")
 $help=Get-Content work/native/help.txt
 $documented=@{}
 foreach($line in $help){$pair=$line.Split('|');if($pair[1]){$documented[$pair[0]]=1}}
 $count=0
 foreach($lib in (Get-Content work/native/libraries.txt)){
    foreach($sig in ($lib.Split('|')|Select-Object -Skip 2)){
       if(!$documented[$sig]){throw "Missing help for $sig"}
       $count++
    }
 }
 "Passed package, library, export and language tests. Verified $count signatures."
} finally {
 $env:KAZE_HOME=$oldHome
 $env:KAZE_REGISTRY=$oldRegistry
}

param([Parameter(Mandatory=$true)][string]$IDE)
$ErrorActionPreference='Stop'
$IDE=(Resolve-Path $IDE).Path
$dir=New-Item -ItemType Directory -Path "scratch-$(New-Guid)"
$old=$env:KAZE_HOME
try {
    'print 1' | Set-Content "$dir/short.kz"
    $startup=@()
    $jobs=@('previous.exe','Kaze.exe','core.exe','kaze-core.exe')
    for($i=0;$i -lt 16;$i++){
        for($j=0;$j -lt 4;$j++){
            $app=$jobs[($i+$j)%4]
            $timer=[Diagnostics.Stopwatch]::StartNew()
            $result=& "./$app" "$dir/short.kz"
            $timer.Stop()
            if($LASTEXITCODE -or $result -ne '1'){throw $app}
            if($i){$startup+=[pscustomobject]@{app=$app;ms=$timer.Elapsed.TotalMilliseconds}}
        }
    }
    $startup|Export-Csv startup.csv -NoTypeInformation
    $builds=@()
    foreach($i in 1..3){
        $env:KAZE_HOME="$dir/build$i"
        foreach($state in 'empty','cached'){
            $exe="$dir/$state-$i.exe"
            $timer=[Diagnostics.Stopwatch]::StartNew()
            & $IDE --native bench-primes.kaze $exe | Out-Null
            $timer.Stop()
            if($LASTEXITCODE -or (& $exe) -ne '5133'){throw 'Native export failed'}
            $builds+=[pscustomobject]@{cache=$state;ms=$timer.Elapsed.TotalMilliseconds}
        }
    }
    $builds|Export-Csv compile.csv -NoTypeInformation
    Copy-Item "$dir/empty-1.exe" "$dir/native.exe"
    $commands=@('previous.exe bench-primes.kaze','Kaze.exe bench-primes.kaze','core.exe bench-primes.kaze','kaze-core.exe bench-primes.kaze',
        'cpp.exe 0 50000 1','rust.exe 0 50000 1','c.exe 0 50000 1','golang.exe 0 50000 1',
        'java.exe -cp . Bench 0 50000 1','cs.exe 0 50000 1','python.exe bench.py 0 50000 1',
        'php.exe -n bench.php 0 50000 1','node.exe bench.js 0 50000 1','node.exe bench.ts 0 50000 1',
        'pwsh.exe -NoProfile -File bench.ps1 0 50000 1')
    Add-Type -TypeDefinition @"
using System.Diagnostics;
public static class MemorySample {
    public static long Measure(ProcessStartInfo start){
        using(var p=Process.Start(start)){
            long peak=0;
            while(!p.HasExited){
                try{p.Refresh();peak=System.Math.Max(peak,p.PeakWorkingSet64);}
                catch(System.InvalidOperationException){break;}
                System.Threading.Thread.SpinWait(2000);
            }
            p.WaitForExit();
            if(p.ExitCode!=0 || !p.StandardOutput.ReadToEnd().Contains("5133"))throw new System.Exception(start.FileName);
            return peak;
        }
    }
}
"@
    $memory=@()
    foreach($command in $commands){
        $exe,$arguments=$command.Split(' ',2)
        $exe=if(Test-Path "./$exe"){(Resolve-Path "./$exe").Path}else{(Get-Command $exe).Source}
        foreach($i in 1..3){
            $start=[Diagnostics.ProcessStartInfo]::new($exe,$arguments)
            $start.WorkingDirectory=$pwd.Path
            $start.UseShellExecute=$false
            $start.RedirectStandardOutput=$true
            $start.CreateNoWindow=$true
            $peak=[MemorySample]::Measure($start)
            if(!$peak){throw $command}
            $memory+=[pscustomobject]@{command=$command;MiB=$peak/1MB}
        }
    }
    $memory|Export-Csv memory.csv -NoTypeInformation
    node native.cjs "$dir/native.exe"
    if($LASTEXITCODE){throw 'Native benchmark failed'}
}finally{$env:KAZE_HOME=$old}

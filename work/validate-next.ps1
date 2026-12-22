$ErrorActionPreference="Stop"
$kaze="./outputs/Kaze.exe"
$folder=New-Item -ItemType Directory -Path "work/native-tests-$(New-Guid)"
foreach($file in 'work/bench-list.kaze','work/bench-math.kaze','work/bench-primes.kaze','work/native/primes.kaze','work/native-check.kz','work/native-functions.kz','work/native-text.kz','work/bench-simd.kaze','work/bench-stats.kaze'){
 $out=Join-Path $folder.FullName ([IO.Path]::GetFileNameWithoutExtension($file)+".exe")
 $msg=& $kaze --native $file $out 2>&1 | Out-String
 if(!(Test-Path $out)){throw $msg}
 $expected=& $kaze --run $file | Out-String
 if($LASTEXITCODE){throw "Managed error in $file"}
 $result=& $out | Out-String
 if($result -cne $expected -or $LASTEXITCODE){throw "Mismatch on $file. Expected $expected got $result"}
 Write-Output "OK $file"
}
Write-Output $folder.FullName

$ErrorActionPreference="Stop"
$demo=(New-Item -ItemType Directory -Path "work/stress-$(New-Guid)").FullName
@'
+ sequence threads stats
set data range(1,1000000)
repeat 8 times {
    set result parallelScale(data,2)
    assert sum(result) is 1000001000000
}
print "PASS" endl
'@|Set-Content "$demo/million.kz"
$lines=@("set x 0")+(@("x += 1")*5000)+@('assert x is 5000','print "PASS" endl')
$lines|Set-Content "$demo/large.kz"
foreach($file in 'million','large'){
  $p=Start-Process -FilePath (Resolve-Path outputs/Kaze.exe) -ArgumentList "--run `"$demo/$file.kz`"" -PassThru -WindowStyle Hidden -RedirectStandardOutput "$demo/result.txt" -RedirectStandardError "$demo/errors.txt"
  $peak=0
  while(!$p.WaitForExit(10)){$p.Refresh();$peak=[Math]::Max([long]$peak,$p.PeakWorkingSet64)}
  if($p.ExitCode -ne 0 -or (Get-Content "$demo/result.txt") -ne "PASS"){Get-Content "$demo/errors.txt";throw "Failed $file"}
  Write-Output "$file passed, peak working set sampled $([Math]::Round($peak/1MB,1)) MiB"
}

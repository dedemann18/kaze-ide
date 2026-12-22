param([int]$k,[int]$n,[int]$m)
function Measure-Task([int]$k,[int]$n){
 if($k -eq 3){$t=0;for($i=1;$i -le $n;$i++){if($i%17 -lt 8){$t+=$i%97}else{$t-=$i%13}};return $t}
 if($k -ge 4){$s=[IO.File]::ReadAllText("fixture.txt");if($k -eq 4){return $s.Length};return $s.IndexOf("END!",[StringComparison]::Ordinal)}
if($k -eq 0){
 $c=0
 for($i=2;$i -le $n;$i++){
 $d=2
 while($d*$d -le $i -and $i%$d -ne 0){$d++}
 if($d*$d -gt $i){$c++}
 }
 return $c}
 $s=0.0
 if($k -eq 1){for($i=1;$i -le $n;$i++){$s+=[math]::Sqrt($i)};return $s}
 $a=[double[]]::new($n)
 for($i=0;$i -lt $n;$i++){$a[$i]=$i+1}
 foreach($x in $a){$s+=$x}
 return $s
}
for($j=0;$j -lt $m;$j++){
 $t=[Diagnostics.Stopwatch]::StartNew()
 $r=Measure-Task $k $n
 $t.Stop()
 [Console]::WriteLine("$($t.Elapsed.TotalMilliseconds) $r")
}

<?php
function run($k,$n){
 if($k==3){$t=0;for($i=1;$i<=$n;$i++){if($i%17<8)$t+=$i%97;else $t-=$i%13;}return $t;}
 if($k>=4){$s=file_get_contents("fixture.txt");return $k==4?strlen($s):strpos($s,"END!");}
if($k==0){$c=0;
 for($i=2;$i<=$n;$i++){
 $d=2;while($d*$d<=$i && $i%$d!=0)$d++;
 if($d*$d>$i)$c++;}
 return $c;}
 $s=0.0;
 if($k==1){for($i=1;$i<=$n;$i++)$s+=sqrt($i);return $s;}
 $a=array_fill(0,$n,0.0);
 for($i=0;$i<$n;$i++)$a[$i]=(float)($i+1);
 foreach($a as $x)$s+=$x;
 return $s;
}
for($j=0;$j<(int)$argv[3];$j++){
 $t=hrtime(true);$r=run((int)$argv[1],(int)$argv[2]);
 echo (hrtime(true)-$t)/1e6," ",$r,"\n";
}

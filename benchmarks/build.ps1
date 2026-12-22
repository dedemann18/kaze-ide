$ErrorActionPreference='Stop'
function Check-Build {if($LASTEXITCODE){throw 'Build failed'}}
go build -o golang.exe bench.go
Check-Build
rustc -O -C link-self-contained=yes bench.rs -o rust.exe
Check-Build
clang -O3 -static bench.c -o c.exe
Check-Build
clang++ -O3 -static bench.cpp -o cpp.exe
Check-Build
javac Bench.java
Check-Build
$csc="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
& $csc /nologo /optimize+ /out:cs.exe Bench.cs
Check-Build
& $csc /nologo /optimize+ warm.cs
Check-Build

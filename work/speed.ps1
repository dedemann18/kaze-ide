param([string]$Version="latest")
$ErrorActionPreference="Stop"
$target="work\measure-$Version.exe"
$sources=Get-ChildItem work\native\*.cs -Exclude Mark.cs
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /main:Measure /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/out:$target" /r:work\native\System.Numerics.Vectors.dll /resource:work\native\System.Numerics.Vectors.dll,System.Numerics.Vectors.dll /resource:work\native\libraries.txt,libraries.txt work\measure.cs $sources.FullName work\native\Mark.cs
if ($LASTEXITCODE) {throw "Benchmark build failed"}
& ".\$target" (Get-ChildItem work\bench-*.kaze).FullName



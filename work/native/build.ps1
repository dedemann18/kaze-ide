param([string]$Destination="Kaze.exe")
$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
$iconBuilder=Join-Path ([IO.Path]::GetTempPath()) ("KazeIcon-"+[guid]::NewGuid()+".exe")
try {
    $compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $compiler /nologo /define:ICON_BUILD "/out:$iconBuilder" /resource:Kaze.svg Mark.cs
    if ($LASTEXITCODE) { throw "Icon builder compilation failed." }
    & $iconBuilder
    if ($LASTEXITCODE) { throw "Icon rendering failed." }
    $resources=Get-ChildItem *.kaze,*.txt,Kaze.svg,KazeFile.ico | ForEach-Object { "/resource:"+$_.Name+","+$_.Name }
    $resources+=@('Requests.cs','Tools.cs','Canvas.cs','Sql.cs','Language.cs','Values.cs','Runtime.cs','Compiler.cs','Libraries.cs','Windows.cs','AppMain.cs') | ForEach-Object { '/resource:'+$_+','+$_ }
    & $compiler /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /win32icon:Kaze.ico "/out:$Destination" @resources /resource:Console.cpp,Console.cpp Gust.cs Studio.cs Suggest.cs Native.cs /r:System.Numerics.Vectors.dll /resource:System.Numerics.Vectors.dll,System.Numerics.Vectors.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll Requests.cs Tools.cs Canvas.cs Sql.cs Language.cs Values.cs Windows.cs Export.cs Runtime.cs Diagnostic.cs Libraries.cs Compiler.cs Editor.cs Controls.cs Palette.cs Mark.cs Release.cs Kaze.cs
    if ($LASTEXITCODE) { throw "Kaze build failed." }
} finally {
    if (Test-Path -LiteralPath $iconBuilder) { Remove-Item -LiteralPath $iconBuilder }
    Pop-Location
}


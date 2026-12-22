param([switch]$Test)
$ErrorActionPreference="Stop"
Push-Location "$PSScriptRoot\..\.."
try {
    $release=Get-Content work\native\Release.cs -Raw
    $number=[regex]::Match($release,'Number = "(\d+\.\d+\.\d+)"').Groups[1].Value
    $name=[regex]::Match($release,'Name = "([^"]+)"').Groups[1].Value
    if(!$number -or !$name -or (Get-Item outputs\Kaze.exe).VersionInfo.ProductVersion -ne "$number - $name"){throw "Rebuild Kaze.exe before packaging this release."}
    foreach($guide in 'README.md','README.ro.md'){
        if((Get-Content $guide -First 1) -ne "# Kaze $number - $name"){throw "Update the release heading in $guide."}
    }
    $flags=if($Test){@('/define:TEST','/out:work\SetupTest.exe')}else{@('/target:winexe','/out:outputs\Kaze-Setup.exe')}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /win32icon:work\native\Kaze.ico @flags /resource:outputs\Kaze.exe,Kaze.exe /resource:README.md,README.md /resource:README.ro.md,README.ro.md /resource:outputs\ThirdParty.txt,ThirdParty.txt /resource:work\native\Kaze.svg,Kaze.svg work\native\Mark.cs work\native\Release.cs work\setup\SetupWindow.cs work\setup\Setup.cs
    if($LASTEXITCODE){throw "Setup build failed"}
    if($Test){& .\work\SetupTest.exe; if($LASTEXITCODE){throw "Setup test failed"}}
    elseif((Get-Item outputs\Kaze-Setup.exe).Length -ge 20000000){throw "Setup exceeds size limit"}
    else{Copy-Item -LiteralPath outputs\Kaze-Setup.exe -Destination "outputs\Kaze-$number-$name-Setup.exe"}
} finally {Pop-Location}

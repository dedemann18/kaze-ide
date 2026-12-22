$ErrorActionPreference="Stop"
Push-Location "$PSScriptRoot\..\.."
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $title=(Get-Content README.md -First 1).Substring(2)
    $name=($title -replace ' - ','-').Replace(' ','-')
    $dir=New-Item -ItemType Directory -Path "work/examples-$(New-Guid)"
    $lines=@("# $title examples","","Open any .kaze file in Kaze and press F5. Save changes with Ctrl+S. Try one challenge at a time.","","Postcard, rainfall and books create files here. Notes saves when you click Save.")
    $last=""
    foreach($row in Get-Content work/native/examples.txt -Encoding UTF8){
        if([string]::IsNullOrWhiteSpace($row)){continue}
        $file,$topic,$label,$challenge=$row.Split('|')
        if($topic -ne $last){$lines+=@("","## $topic","");$last=$topic}
        $lines+="- [$label]($file.kaze) $challenge"
        Copy-Item -LiteralPath "work/native/$file.kaze" -Destination $dir.FullName
    }
    $lines | Set-Content -LiteralPath (Join-Path $dir.FullName 'README.md') -Encoding UTF8
    $temp="$($dir.FullName).zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($dir.FullName,$temp)
    Copy-Item -LiteralPath $temp -Destination "outputs/$name-Examples.zip"
}finally{Pop-Location}


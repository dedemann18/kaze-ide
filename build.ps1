$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
    & .\work\native\build.ps1 -Destination '..\..\outputs\Kaze.exe'
    & .\work\setup\build.ps1
    & .\work\setup\build.ps1 -Test
    & .\work\setup\examples.ps1
}finally{Pop-Location}

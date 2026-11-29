$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $env:LOCALAPPDATA 'Programs\LisMoi'
$exe = Join-Path $target 'LisMoi.exe'
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'Lis-moi.lnk'

Get-Process LisMoi -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

dotnet publish (Join-Path $root 'LisMoi.csproj') -c Release -o $target --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'La publication a échoué.' }

$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($startup)
$link.TargetPath = $exe
$link.WorkingDirectory = $target
$link.Description = 'Lis-moi : lecture à voix haute de la sélection'
$link.Save()

Start-Process $exe
Write-Host "Lis-moi est installée dans $target et se lancera au démarrage de Windows."

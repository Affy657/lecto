$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $env:LOCALAPPDATA 'Programs\Lecto'
$exe = Join-Path $target 'Lecto.exe'
$description = 'Lecto : lecture à voix haute de la sélection'

function New-Shortcut([string]$folder, [string]$arguments = '') {
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $folder 'Lecto.lnk'))
    $link.TargetPath = $exe
    $link.Arguments = $arguments
    $link.WorkingDirectory = $target
    $link.IconLocation = "$exe,0"
    $link.Description = $description
    $link.Save()
}

# Une tâche planifiée part dès l'ouverture de session. Le dossier Démarrage, lui, passe
# après toutes les autres applis, que Windows lance une par une (jusqu'à 30 s chacune).
function Register-LogonTask {
    $user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $action = New-ScheduledTaskAction -Execute $exe -Argument '--demarrage' -WorkingDirectory $target
    $trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
    $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) -Priority 5
    Register-ScheduledTask -TaskName 'Lecto' -Description $description -Action $action -Trigger $trigger `
        -Principal $principal -Settings $settings -Force | Out-Null
}

Get-Process Lecto -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

dotnet publish (Join-Path $root 'Lecto.csproj') -c Release -o $target --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'La publication a échoué.' }

New-Shortcut ([Environment]::GetFolderPath('Desktop'))
New-Shortcut ([Environment]::GetFolderPath('Programs'))

$startup = [Environment]::GetFolderPath('Startup')
try {
    Register-LogonTask
    Remove-Item (Join-Path $startup 'Lecto.lnk') -ErrorAction SilentlyContinue
    Write-Host 'Démarrage : tâche planifiée, dès l''ouverture de session.'
}
catch {
    New-Shortcut $startup '--demarrage'
    Write-Warning "Tâche planifiée refusée ($($_.Exception.Message.Trim())). Démarrage par le dossier Démarrage, plus lent : relance ce script en administrateur."
}

Start-Process $exe
Write-Host "Lecto est installé dans $target, avec une icône sur le bureau et dans le menu Démarrer."

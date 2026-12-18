# install.ps1 - Compile l'application et installe les commandes hc05 et hc05-pilote.
#
#   install.bat                         -> installe dans %USERPROFILE%\outils\hc05 et l'ajoute au PATH
#   install.bat -Dossier D:\outils\hc05 -> autre dossier
#   install.bat -SansPath               -> n'ajoute pas le dossier au PATH

param(
    [string]$Dossier = (Join-Path $env:USERPROFILE 'outils\hc05'),
    [switch]$SansPath
)

$ErrorActionPreference = 'Stop'
$racine = $PSScriptRoot

if (Get-Process hc05-pilote -ErrorAction SilentlyContinue) {
    Write-Host "HC-05 Pilote est ouvert : fermez-le avant d'installer." -ForegroundColor Red
    exit 1
}

# 1. Compilation (compilateur C# fourni avec Windows)
Write-Host "Compilation de hc05-pilote.exe..."
& cmd /c "`"$racine\pilote\build.bat`""
if ($LASTEXITCODE -ne 0) { Write-Host "La compilation a échoué." -ForegroundColor Red; exit 1 }

# 2. Copie (le fichier de réglages hc05_pilote.cfg déjà présent est conservé)
New-Item -ItemType Directory -Force $Dossier | Out-Null
Copy-Item "$racine\terminal\hc05.bat", "$racine\terminal\hc05.ps1", "$racine\pilote\hc05-pilote.exe" $Dossier -Force
Write-Host "Installé dans $Dossier"

# 3. PATH de l'utilisateur
if (-not $SansPath) {
    $cle = Get-Item 'HKCU:\Environment'
    $brut = $cle.GetValue('Path', '', 'DoNotExpandEnvironmentNames')
    $type = if ($brut) { $cle.GetValueKind('Path') } else { [Microsoft.Win32.RegistryValueKind]::ExpandString }
    $parties = @($brut -split ';' | Where-Object { $_ })
    if ($parties | Where-Object { $_.TrimEnd('\') -ieq $Dossier.TrimEnd('\') }) {
        Write-Host "Le dossier est déjà dans le PATH."
    } else {
        Set-ItemProperty 'HKCU:\Environment' -Name Path -Value (($parties + $Dossier) -join ';') -Type $type
        # Prévient Windows que l'environnement a changé (nouvelles fenêtres cmd)
        [Environment]::SetEnvironmentVariable('HC05_INSTALL', '1', 'User')
        [Environment]::SetEnvironmentVariable('HC05_INSTALL', $null, 'User')
        Write-Host "Dossier ajouté au PATH de l'utilisateur."
    }
    Write-Host ""
    Write-Host "Ouvrez une NOUVELLE fenêtre cmd, puis tapez :  hc05   ou   hc05-pilote" -ForegroundColor Green
}

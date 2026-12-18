# hc05.ps1 - Terminal série minimal pour un module Bluetooth HC-05 (Arduino Nano)
#
# Utilisation (depuis cmd, via hc05) :
#   hc05                       -> demande le port, puis mode interactif
#   hc05 COM5                  -> mode interactif sur COM5
#   hc05 COM5 "ON"             -> envoie "ON" une seule fois, affiche la réponse, quitte
#   hc05 COM4 -Baud 38400      -> autre vitesse (HC-05 en mode AT = 38400)
#   hc05 COM5 -Fin CRLF        -> fin de ligne envoyée : LF (défaut), CRLF, CR ou AUCUN

param(
    [Parameter(Position = 0)][string]$Port,
    [Parameter(Position = 1)][string]$Message,
    [int]$Baud = 9600,
    [ValidateSet('LF', 'CRLF', 'CR', 'AUCUN')][string]$Fin = 'LF'
)

$ErrorActionPreference = 'Stop'

$eol = switch ($Fin) {
    'LF'    { "`n" }
    'CRLF'  { "`r`n" }
    'CR'    { "`r" }
    'AUCUN' { '' }
}

# --- Choix du port ----------------------------------------------------------
$ports = @([System.IO.Ports.SerialPort]::GetPortNames() | Sort-Object -Unique)

if (-not $Port) {
    if ($ports.Count -eq 0) {
        Write-Host "Aucun port série détecté. Le HC-05 est-il bien appairé dans Windows ?" -ForegroundColor Red
        exit 1
    }
    Write-Host ("Ports série disponibles : " + ($ports -join ', '))
    $defaut = @('COM5', 'COM4') | Where-Object { $ports -contains $_ } | Select-Object -First 1
    if (-not $defaut) { $defaut = $ports[0] }
    $rep = Read-Host "Port à utiliser [$defaut]"
    $Port = if ($rep) { $rep } else { $defaut }
}

if ($Port -match '^\d+$') { $Port = "COM$Port" }   # "5" -> "COM5"
$Port = $Port.Trim().ToUpper()

# --- Ouverture --------------------------------------------------------------
$sp = New-Object System.IO.Ports.SerialPort $Port, $Baud, ([System.IO.Ports.Parity]::None), 8, ([System.IO.Ports.StopBits]::One)
$sp.Encoding     = [System.Text.Encoding]::UTF8
$sp.ReadTimeout  = 500
$sp.WriteTimeout = 3000

Write-Host "Connexion à $Port ($Baud bauds)... (le Bluetooth peut prendre quelques secondes)"
try {
    $sp.Open()
} catch {
    Write-Host "Impossible d'ouvrir $Port : $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "  - Le port est peut-être déjà utilisé (moniteur série de l'IDE Arduino ouvert ?)"
    Write-Host "  - Le HC-05 est-il alimenté (LED qui clignote) et appairé (code 1234 ou 0000) ?"
    Write-Host "  - Windows crée 2 ports pour le HC-05 : essayez l'autre (COM4 <-> COM5)."
    if ($ports.Count) { Write-Host ("  Ports détectés : " + ($ports -join ', ')) }
    exit 1
}
Write-Host "Connecté." -ForegroundColor Green

# --- Mode envoi unique ------------------------------------------------------
if ($PSBoundParameters.ContainsKey('Message')) {
    try {
        $sp.Write($Message + $eol)
        Write-Host "> $Message" -ForegroundColor Yellow
        # Laisse 1 seconde à l'Arduino pour répondre
        $limite = (Get-Date).AddSeconds(1)
        $recu = ''
        while ((Get-Date) -lt $limite) {
            if ($sp.BytesToRead -gt 0) { $recu += $sp.ReadExisting() }
            Start-Sleep -Milliseconds 50
        }
        foreach ($l in ($recu -split "`r?`n")) { if ($l) { Write-Host "< $l" -ForegroundColor Cyan } }
    } finally {
        $sp.Close()
    }
    exit 0
}

# --- Mode interactif --------------------------------------------------------
Write-Host "Tapez un message puis Entrée pour l'envoyer. /q ou Ctrl+C pour quitter." -ForegroundColor DarkGray

function Clear-Ligne {
    $largeur = [Math]::Max([Console]::WindowWidth - 1, 1)
    Write-Host -NoNewline ("`r" + (' ' * $largeur) + "`r")
}

$buf       = New-Object System.Text.StringBuilder
$rx        = ''
$dernierRx = Get-Date
$quitter   = $false

[Console]::TreatControlCAsInput = $true
Write-Host -NoNewline "> "

try {
    while (-not $quitter) {
        # Réception : affiche les lignes complètes (ou le reste après 300 ms de silence)
        if (-not $sp.IsOpen) { throw "Connexion perdue." }
        if ($sp.BytesToRead -gt 0) {
            $rx += $sp.ReadExisting()
            $dernierRx = Get-Date
        }
        $aAfficher = @()
        while ($rx -match "^(.*?)\r?\n") {
            $aAfficher += $Matches[1]
            $rx = $rx.Substring($Matches[0].Length)
        }
        if ($rx -and ((Get-Date) - $dernierRx).TotalMilliseconds -gt 300) {
            $aAfficher += $rx
            $rx = ''
        }
        if ($aAfficher.Count) {
            Clear-Ligne
            foreach ($l in $aAfficher) { Write-Host "< $l" -ForegroundColor Cyan }
            Write-Host -NoNewline ("> " + $buf.ToString())
        }

        # Clavier
        while ([Console]::KeyAvailable) {
            $k = [Console]::ReadKey($true)
            if ($k.Key -eq 'C' -and ($k.Modifiers -band [ConsoleModifiers]::Control)) { $quitter = $true; break }

            if ($k.Key -eq 'Enter') {
                $ligne = $buf.ToString()
                [void]$buf.Clear()
                Write-Host ""
                if ($ligne -eq '/q' -or $ligne -eq '/quitter') { $quitter = $true; break }
                if ($ligne.Length -gt 0) {
                    $sp.Write($ligne + $eol)
                }
                Write-Host -NoNewline "> "
            }
            elseif ($k.Key -eq 'Backspace') {
                if ($buf.Length -gt 0) {
                    $buf.Length = $buf.Length - 1
                    Write-Host -NoNewline "`b `b"
                }
            }
            elseif ($k.Key -eq 'Escape') {
                [void]$buf.Clear()
                Clear-Ligne
                Write-Host -NoNewline "> "
            }
            elseif ($k.KeyChar -ne [char]0 -and -not [char]::IsControl($k.KeyChar)) {
                [void]$buf.Append($k.KeyChar)
                Write-Host -NoNewline $k.KeyChar
            }
        }

        Start-Sleep -Milliseconds 20
    }
} catch {
    Write-Host ""
    Write-Host "Erreur : $($_.Exception.Message)" -ForegroundColor Red
} finally {
    [Console]::TreatControlCAsInput = $false
    if ($sp.IsOpen) { $sp.Close() }
    Write-Host ""
    Write-Host "Port $Port fermé."
}

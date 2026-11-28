<#
.SYNOPSIS
  Vérifie la table de traduction et cherche les textes français restés en dur.

.DESCRIPTION
  1. Strings.resx et Strings.en.resx ont exactement les mêmes clés, aucune
     traduction vide, et les mêmes paramètres de format ({0}, {1:N0}…).
  2. Aucune clé n'est inutilisée dans le code (avertissement seulement).
  3. Signale les textes visibles qui semblent encore écrits en français en dur
     dans le code C# et XAML des interfaces (heuristique : lettres accentuées
     ou mots français courants), hors commentaires et messages de journal.

  Code de sortie : nombre d'erreurs des points 1 et 3.

.EXAMPLE
  .\tools\i18n\Test-Strings.ps1
  .\tools\i18n\Test-Strings.ps1 -Path UI\ProcessWindow.xaml.cs
#>
param([string[]]$Path)

$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)

function Get-Entries([string]$file) {
    $doc = New-Object Xml.XmlDocument
    $doc.Load($file)
    $map = @{}
    foreach ($d in $doc.root.SelectNodes('data')) { $map[$d.name] = $d.value }
    $map
}

$fr = Get-Entries (Join-Path $root 'MeshControl.Strings\Strings.resx')
$en = Get-Entries (Join-Path $root 'MeshControl.Strings\Strings.en.resx')
$errors = 0

foreach ($key in $fr.Keys) {
    if (-not $en.ContainsKey($key)) { Write-Host "Traduction anglaise manquante : $key" -ForegroundColor Red; $errors++; continue }
    if (-not $en[$key].Trim()) { Write-Host "Traduction anglaise vide : $key" -ForegroundColor Red; $errors++ }
    $pf = ([regex]::Matches($fr[$key], '\{\d+(:[^}]*)?\}') | ForEach-Object Value | Sort-Object -Unique) -join ' '
    $pe = ([regex]::Matches($en[$key], '\{\d+(:[^}]*)?\}') | ForEach-Object { $_.Value -replace ':[^}]*', '' } | Sort-Object -Unique) -join ' '
    $pfIds = ([regex]::Matches($fr[$key], '\{\d+(:[^}]*)?\}') | ForEach-Object { $_.Value -replace ':[^}]*', '' } | Sort-Object -Unique) -join ' '
    if ($pfIds -ne $pe) { Write-Host "Paramètres différents pour $key : « $pf » / « $pe »" -ForegroundColor Red; $errors++ }
}
foreach ($key in $en.Keys) {
    if (-not $fr.ContainsKey($key)) { Write-Host "Clé seulement en anglais : $key" -ForegroundColor Red; $errors++ }
}

# Fichiers d'interface et du cœur à examiner.
$targets = if ($Path) { $Path | ForEach-Object { Join-Path $root $_ } } else {
    Get-ChildItem $root -Recurse -Include *.cs, *.xaml, *.axaml |
        Where-Object { $_.FullName -notmatch '\\(bin|obj|tools|MeshControl.Strings)\\' } |
        ForEach-Object FullName
}

$used = New-Object 'Collections.Generic.HashSet[string]'
$frenchWord = '\b(le|la|les|des|du|une|est|sont|pour|avec|dans|sur|pas|vous|cette|ce|qui|aucun|aucune|impossible|introuvable|machine|fichier|dossier|appareil|connexion|serveur)\b'
$suspects = 0

foreach ($file in $targets) {
    $text = Get-Content -Raw -Encoding utf8 $file
    foreach ($m in [regex]::Matches($text, 'Strings\.([A-Za-z0-9_]+)')) { [void]$used.Add($m.Groups[1].Value) }

    $lineNo = 0
    foreach ($line in ($text -split "`n")) {
        $lineNo++
        $code = $line.Trim()
        if ($code.StartsWith('//') -or $code.StartsWith('///') -or $code.StartsWith('*') -or $code.StartsWith('<!--')) { continue }
        if ($code -match '\bLog\.(Debug|Info|Warning|Error)\(' -or $code -match '\[(Obsolete|Description)\(') { continue }

        $literals = if ($file -match '\.a?xaml$') {
            [regex]::Matches($code, '\b(Text|Content|Header|ToolTip|ToolTip\.Tip|Title|Watermark|PlaceholderText)="([^"{][^"]*)"') | ForEach-Object { $_.Groups[2].Value }
        } else {
            [regex]::Matches($code, '\$?@?"((?:[^"\\]|\\.)*)"') | ForEach-Object { $_.Groups[1].Value }
        }
        foreach ($lit in $literals) {
            if ($lit -match '[éèêàùçôîûœÉÈÀÇ«»]' -or $lit -match $frenchWord) {
                $rel = $file.Substring($root.Length + 1)
                Write-Host "${rel}:${lineNo} : « $($lit.Substring(0, [Math]::Min(70, $lit.Length))) »" -ForegroundColor Yellow
                $suspects++
            }
        }
    }
}

if (-not $Path) {
    $unused = @($fr.Keys | Where-Object { -not $used.Contains($_) })
    if ($unused) { Write-Host "$($unused.Count) clé(s) inutilisée(s) : $(($unused | Sort-Object | Select-Object -First 20) -join ', ')" -ForegroundColor DarkGray }
}

Write-Host "$($fr.Count) textes · $errors erreur(s) de table · $suspects texte(s) français suspect(s) dans le code"
exit ($errors + $suspects)

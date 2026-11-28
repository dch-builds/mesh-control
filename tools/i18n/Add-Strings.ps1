<#
.SYNOPSIS
  Ajoute des textes traduits à la table commune (MeshControl.Strings/Strings*.resx).

.DESCRIPTION
  Lit un ou plusieurs fichiers TSV (clé <TAB> français <TAB> anglais, une
  ligne par texte, « \n » et « \t » pour un saut de ligne ou une tabulation)
  et les insère dans Strings.resx (français, langue neutre) et Strings.en.resx
  (anglais). Les entrées sont triées par clé, pour des différences lisibles.

  Une clé déjà présente avec le même texte français est ignorée ; avec un
  texte différent, c'est une erreur (deux textes ne partagent pas une clé).

.EXAMPLE
  .\tools\i18n\Add-Strings.ps1 .i18n-work\main.tsv .i18n-work\desktop.tsv
#>
param([Parameter(Mandatory, ValueFromRemainingArguments)][string[]]$Files)

$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$frPath = Join-Path $root 'MeshControl.Strings\Strings.resx'
$enPath = Join-Path $root 'MeshControl.Strings\Strings.en.resx'

function Read-Resx([string]$path) {
    $doc = New-Object Xml.XmlDocument
    $doc.PreserveWhitespace = $false
    $doc.Load($path)
    $doc
}

function Get-Entries([Xml.XmlDocument]$doc) {
    $map = [ordered]@{}
    # Sauts de ligne ramenés à LF : un texte relu doit se comparer à l'identique
    # avec celui du TSV, quelle que soit la fin de ligne du fichier.
    foreach ($d in $doc.root.SelectNodes('data')) { $map[$d.name] = $d.value -replace "`r`n", "`n" }
    $map
}

function Write-Resx([Xml.XmlDocument]$doc, [Collections.IDictionary]$entries, [string]$path) {
    foreach ($d in @($doc.root.SelectNodes('data'))) { [void]$doc.root.RemoveChild($d) }
    foreach ($key in ($entries.Keys | Sort-Object { $_ } -Culture ([Globalization.CultureInfo]::InvariantCulture))) {
        $data = $doc.CreateElement('data')
        $data.SetAttribute('name', $key)
        $data.SetAttribute('xml:space', 'preserve')
        $value = $doc.CreateElement('value')
        $value.InnerText = $entries[$key]
        [void]$data.AppendChild($value)
        [void]$doc.root.AppendChild($data)
    }
    $settings = New-Object Xml.XmlWriterSettings
    $settings.Indent = $true
    # LF partout : sinon les textes de plusieurs lignes prendraient des CRLF.
    $settings.NewLineChars = "`n"
    $settings.Encoding = New-Object Text.UTF8Encoding $false
    $writer = [Xml.XmlWriter]::Create($path, $settings)
    try { $doc.Save($writer) } finally { $writer.Dispose() }
}

function Unescape([string]$s) { $s -replace '\\n', "`n" -replace '\\t', "`t" }

$frDoc = Read-Resx $frPath
$enDoc = Read-Resx $enPath
$fr = Get-Entries $frDoc
$en = Get-Entries $enDoc

$added = 0; $errors = @()
foreach ($file in $Files) {
    $lineNo = 0
    foreach ($line in Get-Content -Encoding utf8 $file) {
        $lineNo++
        if (-not $line.Trim() -or $line.StartsWith('#')) { continue }
        $parts = $line -split "`t"
        if ($parts.Count -ne 3) { $errors += "${file}:${lineNo} : 3 colonnes attendues, $($parts.Count) trouvées"; continue }
        $key = $parts[0].Trim()
        $frText = Unescape $parts[1]
        $enText = Unescape $parts[2]
        if ($key -notmatch '^[A-Za-z][A-Za-z0-9_]*$') { $errors += "${file}:${lineNo} : clé invalide « $key »"; continue }
        if (-not $enText.Trim()) { $errors += "${file}:${lineNo} : traduction anglaise vide pour $key"; continue }
        if ($fr.Contains($key)) {
            if ($fr[$key] -cne $frText) { $errors += "${file}:${lineNo} : $key existe déjà avec un autre texte français" }
            continue
        }
        $fr[$key] = $frText
        $en[$key] = $enText
        $added++
    }
}

if ($errors) { $errors | ForEach-Object { Write-Host $_ -ForegroundColor Red }; exit 1 }

Write-Resx $frDoc $fr $frPath
Write-Resx $enDoc $en $enPath
Write-Host "$added texte(s) ajouté(s) — $($fr.Count) au total."

# Génère les images du bureau à distance fictif (assets/*.jpg) à partir des
# pages HTML de assets-src/, avec Microsoft Edge en mode sans interface.
#
#   .\tools\DemoServer\build-assets.ps1                  # toutes les images
#   .\tools\DemoServer\build-assets.ps1 -Language en     # seulement les anglaises
#   .\tools\DemoServer\build-assets.ps1 -Only desktop-notes*    # seulement ces pages
#
# Chaque page existe en deux langues : desktop-windows.html (français, et
# pages sans texte à traduire comme la console Linux) et desktop-windows-en.html
# (anglais, option --lang en du serveur). Les images produites sont
# versionnées : ce script n'est à relancer qu'après modification d'une page de
# assets-src/, en limitant -Language à la langue modifiée pour ne pas réécrire
# les autres images pour rien.

param(
    [ValidateSet('all', 'fr', 'en')]
    [string] $Language = 'all',

    # Motif des pages à rendre (nom sans extension) : les autres images ne
    # sont pas réécrites.
    [string] $Only = '*'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = $PSScriptRoot
$src = Join-Path $root 'assets-src'
$out = Join-Path $root 'assets'
New-Item -ItemType Directory -Force $out | Out-Null

# Suffixe des fichiers de chaque langue : desktop-windows{suffixe}.html.
$suffixes = @{ fr = ''; en = '-en' }
$languages = if ($Language -eq 'all') { @('fr', 'en') } else { @($Language) }

function Get-PageLanguage([string] $baseName) {
    if ($baseName.EndsWith('-en')) { 'en' } else { 'fr' }
}

$edge = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge introuvable.' }

# Profil temporaire : Edge sans interface ne touche pas au profil de l'utilisateur.
$profileDir = Join-Path ([IO.Path]::GetTempPath()) "meshcontrol-assets-$PID"

$jpegCodec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$quality = New-Object Drawing.Imaging.EncoderParameters 1
$quality.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 88L

try {
    $pages = Get-ChildItem $src -Filter *.html |
        Where-Object { (Get-PageLanguage $_.BaseName) -in $languages -and $_.BaseName -like $Only }
    foreach ($page in $pages) {
        $png = Join-Path $profileDir "$($page.BaseName).png"
        New-Item -ItemType Directory -Force $profileDir | Out-Null
        & $edge --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 `
            --user-data-dir="$profileDir" --window-size=1920,1080 `
            --screenshot="$png" ([Uri]$page.FullName).AbsoluteUri 2>$null | Out-Null

        # Edge rend la main avant d'avoir fini d'écrire le fichier.
        for ($i = 0; $i -lt 50 -and -not (Test-Path $png); $i++) { Start-Sleep -Milliseconds 200 }
        if (-not (Test-Path $png)) { throw "Capture de $($page.Name) impossible." }

        $image = [Drawing.Image]::FromFile($png)
        try {
            $jpg = Join-Path $out "$($page.BaseName).jpg"
            $image.Save($jpg, $jpegCodec, $quality)
            Write-Host "$($page.Name) -> assets\$($page.BaseName).jpg ($([math]::Round((Get-Item $jpg).Length / 1KB)) Ko)"
        }
        finally { $image.Dispose() }
    }

    # « Tous les écrans » d'une machine à deux écrans : les deux côte à côte,
    # pour chaque langue (seulement si l'un des deux écrans vient d'être rendu).
    $screens = @($pages | Where-Object { $_.BaseName -match '^desktop-windows(-2)?(-en)?$' })
    foreach ($lang in $(if ($screens.Count -gt 0) { $languages } else { @() })) {
        $s = $suffixes[$lang]
        $left = [Drawing.Image]::FromFile((Join-Path $out "desktop-windows$s.jpg"))
        $right = [Drawing.Image]::FromFile((Join-Path $out "desktop-windows-2$s.jpg"))
        $both = New-Object Drawing.Bitmap ($left.Width + $right.Width), $left.Height
        try {
            $g = [Drawing.Graphics]::FromImage($both)
            $g.DrawImage($left, 0, 0, $left.Width, $left.Height)
            $g.DrawImage($right, $left.Width, 0, $right.Width, $right.Height)
            $g.Dispose()
            $both.Save((Join-Path $out "desktop-windows-all$s.jpg"), $jpegCodec, $quality)
            Write-Host "desktop-windows$s + desktop-windows-2$s -> assets\desktop-windows-all$s.jpg"
        }
        finally { $left.Dispose(); $right.Dispose(); $both.Dispose() }
    }
}
finally {
    Remove-Item -Recurse -Force $profileDir -ErrorAction SilentlyContinue
}

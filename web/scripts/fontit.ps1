# Lataa käyttöliittymän fontit ja ikonien osajoukon Google Fontsista kansioon public/fonts ja kirjoittaa src/theme/fonts.css.
# Ajetaan vain, kun fontteja tai ikoneita muutetaan; selain ei koskaan hae niitä Googlelta (ADR 0006, CSP 'self').
# Käyttö (kansiossa web/): pwsh ./scripts/fontit.ps1

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$fontDir = Join-Path $root "public/fonts"
$cssPath = Join-Path $root "src/theme/fonts.css"
New-Item -ItemType Directory -Force -Path $fontDir | Out-Null

# Ikonit, joita käyttöliittymä käyttää (Material Symbols Outlined), luetaan tiedostosta src/components/iconNames.ts.
# Lisää nimi sinne ja aja skripti uudelleen. Lista kirjoitetaan fonts.css:n alkuun, ja testi vertaa sitä iconNames.ts:ään.
$iconSource = Get-Content (Join-Path $root "src/components/iconNames.ts") -Raw
$icons = [regex]::Matches(([regex]::Match($iconSource, "(?s)iconNames = \[(.*?)\]").Groups[1].Value), '"([a-z0-9_]+)"') |
    ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
if ($icons.Count -eq 0) { throw "iconNames.ts:stä ei löytynyt kuvakkeita." }

$requests = @(
    @{ Name = "teksti"; Url = "https://fonts.googleapis.com/css2?family=Commissioner:wght@400;600&family=Montserrat:wght@600;700&family=Source+Code+Pro:wght@600&display=swap" },
    @{ Name = "ikonit"; Url = "https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:opsz,wght,FILL,GRAD@24,400,0..1,0&icon_names=$($icons -join ',')&display=block" }
)

# Moderni selain saa woff2-muodon.
$headers = @{ "User-Agent" = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Safari/537.36" }
$css = New-Object System.Text.StringBuilder
[void]$css.AppendLine("/* Generoitu: scripts/fontit.ps1. Älä muokkaa käsin. Fontit: SIL OFL 1.1, Material Symbols: Apache 2.0 (public/fonts/LICENSE.md). */")
[void]$css.AppendLine("/* ikonit: $($icons -join ',') */")

foreach ($request in $requests) {
    $source = (Invoke-WebRequest -Uri $request.Url -Headers $headers -UseBasicParsing).Content
    # Tekstifonteista vain latin ja latin-ext (suomi, englanti); ikonifontissa ei ole alijakoa.
    $blocks = [regex]::Matches($source, "(?s)(/\*\s*([a-z-]+)\s*\*/\s*)?@font-face\s*\{.*?\}")
    foreach ($block in $blocks) {
        $subset = $block.Groups[2].Value
        if ($request.Name -eq "teksti" -and $subset -notin @("latin", "latin-ext")) { continue }
        $face = $block.Value
        $url = [regex]::Match($face, "url\((https://[^)]+)\)").Groups[1].Value
        $family = ([regex]::Match($face, "font-family:\s*'([^']+)'").Groups[1].Value -replace "\s", "")
        $weight = [regex]::Match($face, "font-weight:\s*([0-9 ]+);").Groups[1].Value.Trim() -replace "\s", "-"
        $file = "{0}-{1}{2}.woff2" -f $family.ToLowerInvariant(), $weight, ($(if ($subset) { "-$subset" } else { "" }))
        Invoke-WebRequest -Uri $url -Headers $headers -OutFile (Join-Path $fontDir $file) -UseBasicParsing
        $local = [regex]::Replace($face, "url\(https://[^)]+\)", "url(/fonts/$file)")
        [void]$css.AppendLine($local.Trim())
        "ladattu $file"
    }
}

[IO.File]::WriteAllText($cssPath, $css.ToString(), (New-Object Text.UTF8Encoding $false))
"kirjoitettu $cssPath"

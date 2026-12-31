[CmdletBinding()]
param(
    [string]$BaseUrl = 'http://localhost:5000',
    [string]$OutDir = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($OutDir)) { $OutDir = $PSScriptRoot }

function Invoke-Api {
    param([string]$Method, [string]$Path, $Body)
    $uri = "$BaseUrl$Path"
    if ($null -ne $Body) {
        $json = $Body | ConvertTo-Json -Depth 8 -Compress
        return Invoke-RestMethod -Method $Method -Uri $uri -ContentType 'application/json' -Body $json
    }
    return Invoke-RestMethod -Method $Method -Uri $uri
}

function Save-Screenshot {
    param([string]$SessionId, [string]$Path)
    $shot = Invoke-Api GET "/session/$SessionId/screenshot"
    [IO.File]::WriteAllBytes($Path, [Convert]::FromBase64String($shot.imageBase64))
}

$html = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'demo-page.html')
$dataUrl = 'data:text/html;base64,' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($html))

Invoke-Api GET '/health' | Out-Null
$session = Invoke-Api POST '/session' @{ headless = $true; viewport = @{ width = 900; height = 560 } }

try {
    Invoke-Api POST "/session/$($session.id)/navigate" @{ url = $dataUrl; waitUntil = 'Load' } | Out-Null
    Save-Screenshot $session.id (Join-Path $OutDir 'frame0.png')

    Invoke-Api POST "/session/$($session.id)/dom/type" @{ selector = '#q'; text = 'mechanical'; clearFirst = $true } | Out-Null
    Save-Screenshot $session.id (Join-Path $OutDir 'frame1.png')

    Invoke-Api POST "/session/$($session.id)/dom/click" @{ selector = '#search' } | Out-Null
    Start-Sleep -Milliseconds 250
    Save-Screenshot $session.id (Join-Path $OutDir 'frame2.png')

    $prices = Invoke-Api GET "/session/$($session.id)/extract/prices"
    $prices | ConvertTo-Json -Depth 8 | Set-Content -Encoding UTF8 (Join-Path $OutDir 'extracted-prices.json')
}
finally {
    try { Invoke-Api DELETE "/session/$($session.id)" | Out-Null } catch { }
}

$magick = Get-Command magick -ErrorAction SilentlyContinue
if ($magick) {
    $captions = @(
        '1/3  browse_navigate — Lumen Store loaded',
        '2/3  browse_type — "mechanical" typed into #q',
        '3/3  browse_click + browse_extract_prices — 2 results, $129.00 and $9.90'
    )
    $font = 'C:/Windows/Fonts/segoeuib.ttf'
    if (-not (Test-Path $font)) { $font = 'C:/Windows/Fonts/arial.ttf' }
    for ($i = 0; $i -lt $captions.Count; $i++) {
        & magick (Join-Path $OutDir "frame$i.png") -gravity South -background '#0b1220' -splice 0x54 `
            -gravity South -fill '#e8eefc' -font $font -pointsize 22 -annotate +0+14 $captions[$i] `
            (Join-Path $OutDir "cap$i.png")
        if ($LASTEXITCODE -ne 0) { throw "ImageMagick caption step failed for frame $i." }
    }
    $gif = Join-Path $OutDir 'demo.gif'
    & ffmpeg -y -loglevel error -framerate 1 -i (Join-Path $OutDir 'cap%d.png') `
        -vf 'scale=900:-1:flags=lanczos,split[s0][s1];[s0]palettegen=max_colors=160[p];[s1][p]paletteuse=dither=bayer' `
        $gif
    if ($LASTEXITCODE -ne 0) { throw 'ffmpeg GIF encode failed.' }
    Remove-Item (Join-Path $OutDir 'frame*.png'), (Join-Path $OutDir 'cap*.png')
    Write-Output "Wrote $gif"
} else {
    Write-Output 'ImageMagick (magick) not found; frames and extracted-prices.json were left in place.'
}

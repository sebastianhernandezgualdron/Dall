param(
    [Parameter(Mandatory = $true)]
    [string]$InstallDir
)

$ErrorActionPreference = "Stop"

$binDir = Join-Path $InstallDir "bin"
$tempDir = Join-Path $env:TEMP "DallInstaller"
$ytDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe"
$ffmpegUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl-shared.zip"
$ffmpegZip = Join-Path $tempDir "ffmpeg-win64.zip"
$ffmpegExtractDir = Join-Path $tempDir "ffmpeg"

New-Item -ItemType Directory -Path $binDir -Force | Out-Null
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

$ytDlpPath = Join-Path $binDir "yt-dlp.exe"
$ffmpegPath = Join-Path $binDir "ffmpeg.exe"
$ffprobePath = Join-Path $binDir "ffprobe.exe"

if (-not (Test-Path -LiteralPath $ytDlpPath)) {
    Invoke-WebRequest -Uri $ytDlpUrl -OutFile $ytDlpPath -UseBasicParsing
}

if (Test-Path -LiteralPath $ffmpegExtractDir) {
    Remove-Item -LiteralPath $ffmpegExtractDir -Recurse -Force
}

if (-not ((Test-Path -LiteralPath $ffmpegPath) -and (Test-Path -LiteralPath $ffprobePath))) {
    Invoke-WebRequest -Uri $ffmpegUrl -OutFile $ffmpegZip -UseBasicParsing
    Expand-Archive -LiteralPath $ffmpegZip -DestinationPath $ffmpegExtractDir -Force

    $ffmpegBinDir = Get-ChildItem -LiteralPath $ffmpegExtractDir -Directory -Recurse |
        Where-Object { $_.Name -eq "bin" } |
        Select-Object -First 1

    if ($null -eq $ffmpegBinDir) {
        throw "No se encontro la carpeta bin dentro del paquete descargado de ffmpeg."
    }

    Copy-Item -LiteralPath (Join-Path $ffmpegBinDir.FullName "*") -Destination $binDir -Force

    if (-not (Test-Path -LiteralPath $ffmpegPath)) {
        throw "No se instalo ffmpeg.exe."
    }

    if (-not (Test-Path -LiteralPath $ffprobePath)) {
        throw "No se instalo ffprobe.exe."
    }
}

Remove-Item -LiteralPath $ffmpegZip -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $ffmpegExtractDir -Recurse -Force -ErrorAction SilentlyContinue

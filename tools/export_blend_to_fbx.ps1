<#
.SYNOPSIS
    Mengekspor seluruh file .blend di folder aset3DAR/ ke Assets/Models/*.fbx menggunakan Blender.
    Tidak memodifikasi file .blend asli.
#>

param(
    [string]$InputDir = "aset3DAR",
    [string]$OutputDir = "Assets/Models",
    [string]$BlenderPath = ""
)

$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$PyScript = Join-Path $PSScriptRoot "export_blend_to_fbx.py"
$ResolvedInput = Join-Path $ProjectRoot $InputDir
$ResolvedOutput = Join-Path $ProjectRoot $OutputDir

if ([string]::IsNullOrWhiteSpace($BlenderPath)) {
    $cmd = Get-Command blender -ErrorAction SilentlyContinue
    if ($cmd) {
        $BlenderPath = $cmd.Source
    } else {
        $candidates = Get-ChildItem -Path "C:\Program Files\Blender Foundation" -Recurse -Filter "blender.exe" -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending
        if ($candidates -and $candidates.Count -gt 0) {
            $BlenderPath = $candidates[0].FullName
        }
    }
}

if ([string]::IsNullOrWhiteSpace($BlenderPath) -or -not (Test-Path $BlenderPath)) {
    Write-Error "Blender tidak ditemukan. Jalankan dengan -BlenderPath 'C:\...\blender.exe'."
    exit 1
}

Write-Host "Menggunakan Blender: $BlenderPath"
Write-Host "Input  : $ResolvedInput"
Write-Host "Output : $ResolvedOutput"

& $BlenderPath --background --python $PyScript -- --input $ResolvedInput --output $ResolvedOutput
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "Ekspor FBX selesai."

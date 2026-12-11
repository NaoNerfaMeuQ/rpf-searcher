param(
    [Parameter(Mandatory=$true)]
    [string]$CodeWalkerDir
)

$ErrorActionPreference = 'Stop'
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $csc)) {
    throw "csc.exe (.NET Framework 4.x) not found at $csc"
}

$coreDll = Join-Path $CodeWalkerDir "CodeWalker.Core.dll"
if (!(Test-Path $coreDll)) {
    throw "CodeWalker.Core.dll not found in $CodeWalkerDir"
}

$outDir = Join-Path $PSScriptRoot "dist"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

Copy-Item $coreDll $outDir -Force
foreach ($dep in @("SharpDX.dll", "SharpDX.Mathematics.dll")) {
    $depPath = Join-Path $CodeWalkerDir $dep
    if (Test-Path $depPath) { Copy-Item $depPath $outDir -Force }
}

$outExe = Join-Path $outDir "RPFSearcher.exe"
& $csc /nologo /target:winexe /optimize+ /out:$outExe `
    /r:(Join-Path $outDir "CodeWalker.Core.dll") `
    /r:netstandard.dll `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll `
    /r:System.Core.dll `
    (Join-Path $PSScriptRoot "Program.cs")

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built: $outExe"

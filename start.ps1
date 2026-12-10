param([switch]$SkipBuild, [int]$Port = 5080, [switch]$Demo)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not $SkipBuild) {
    Push-Location (Join-Path $root 'frontend')
    try {
        if (-not (Test-Path -LiteralPath 'node_modules')) { npm ci --no-audit --no-fund; if ($LASTEXITCODE) { throw 'npm ci failed' } }
        npm run build
        if ($LASTEXITCODE) { throw 'Frontend build failed' }
    } finally { Pop-Location }
}
Push-Location (Join-Path $root 'backend/Anybyte.Api')
$previousDemo = $env:Demo__Enabled
$previousEmail = $env:Email__Enabled
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:App__Origin = "http://localhost:$Port"
    if ($Demo) {
        $env:Demo__Enabled = 'true'
        $env:Email__Enabled = 'false'
        Write-Output 'Local demo: role sign-in enabled; email verification disabled for this process.'
    }
    Write-Output "Anybyte: http://localhost:$Port - Ctrl+C to stop"
    dotnet run --urls "http://localhost:$Port"
} finally {
    if ($Demo) {
        $env:Demo__Enabled = $previousDemo
        $env:Email__Enabled = $previousEmail
    }
    Pop-Location
}

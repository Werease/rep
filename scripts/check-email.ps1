$ErrorActionPreference = 'Stop'
Write-Output 'Checking VK WorkSpace SMTP TLS and authentication. No email will be sent.'
Push-Location (Join-Path $PSScriptRoot '../backend/Anybyte.Api')
try {
    dotnet run --configuration Release --no-launch-profile -- --CheckEmail=true
    if ($LASTEXITCODE) { throw 'SMTP check failed. See the safe diagnostic above; do not share your password or config file.' }
} finally { Pop-Location }

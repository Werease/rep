param([string]$Model = 'qwen3.8-27b')
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Model) -or $Model -notmatch '^[a-zA-Z0-9][a-zA-Z0-9._:/-]{0,199}$') { throw 'Copy the exact model ID from the Selectel Token Factory model catalog.' }
Write-Output ('Selectel Token Factory model: ' + $Model)
Write-Output 'If this ID differs from the catalog, restart with -Model EXACT_MODEL_ID. The script does not send network requests.'
$secret = Read-Host 'Selectel Token Factory API key (hidden)' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $plainKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer).Trim()
    if ([string]::IsNullOrWhiteSpace($plainKey) -or $plainKey -match '[\s\x00-\x1F\x7F]') { throw 'Enter a complete Token Factory API key without whitespace or control characters.' }
    $configPath = Join-Path $PSScriptRoot '../backend/Anybyte.Api/appsettings.Local.json'
    $config = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json } else { [pscustomobject]@{} }
    $config | Add-Member -MemberType NoteProperty -Name AI -Value ([pscustomobject]@{
        Provider = 'Selectel'; Enabled = $true; ApiKey = $plainKey; Model = $Model.Trim(); MaxSourceCharacters = 160000; MaxRequests = 4
        MaxBatchCharacters = 16000; RequestTimeoutSeconds = 300; MaxOutputTokens = 16384
        DisableThinking = $false; ReasoningEffort = 'medium'
    }) -Force
    $json = $config | ConvertTo-Json -Depth 20
    [System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($configPath), $json, (New-Object System.Text.UTF8Encoding($false)))
    Write-Output 'Saved AI settings in appsettings.Local.json (ignored by Git). Restart the server. Code is sent only with explicit per-audit consent.'
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    $plainKey = $null
    $json = $null
    $secret.Dispose()
}

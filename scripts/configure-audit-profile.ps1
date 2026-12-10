$ErrorActionPreference = 'Stop'
$configPath = Join-Path $PSScriptRoot '../backend/Anybyte.Api/appsettings.Local.json'
if (-not (Test-Path -LiteralPath $configPath)) { throw 'Configure the Token Factory key with configure-ai.ps1 first.' }
$settings = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($null -eq $settings.AI) { throw 'AI settings are missing. Run configure-ai.ps1 first.' }
$values = @{ MaxOutputTokens = 16384; DisableThinking = $false; ReasoningEffort = 'medium'; RequestTimeoutSeconds = 300; MaxBatchCharacters = 16000 }
foreach ($name in $values.Keys) { $settings.AI | Add-Member -MemberType NoteProperty -Name $name -Value $values[$name] -Force }
$json = $settings | ConvertTo-Json -Depth 20
[IO.File]::WriteAllText([IO.Path]::GetFullPath($configPath), $json, (New-Object Text.UTF8Encoding($false)))
$json = $null
Write-Output 'Balanced audit profile saved: 16384 output tokens, thinking enabled, medium reasoning, 16000 source characters per batch, 300-second request deadline. Existing keys preserved. Restart the server.'

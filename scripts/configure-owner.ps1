param([string]$Email)
$ErrorActionPreference = 'Stop'
if (-not $Email) { $Email = Read-Host 'Email from the existing Anybyte profile to appoint as the first owner' }
$Email = $Email.Trim().ToLowerInvariant()
try { $parsedEmail = [System.Net.Mail.MailAddress]::new($Email) } catch { throw 'Enter a valid Anybyte account email.' }
if ($parsedEmail.Address -ne $Email) { throw 'Enter only the email address, without a display name.' }
$configPath = Join-Path $PSScriptRoot '../backend/Anybyte.Api/appsettings.Local.json'
$settings = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw -Encoding utf8 | ConvertFrom-Json } else { [pscustomobject]@{} }
$settings | Add-Member -NotePropertyName BootstrapOwner -NotePropertyValue ([pscustomobject]@{ Email = $Email }) -Force
$settings | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $configPath -Encoding utf8
Write-Output 'First-owner email saved in the ignored appsettings.Local.json. Restart the server to apply. Existing owners will not be changed.'

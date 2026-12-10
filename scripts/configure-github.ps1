param(
    [string]$ClientId,
    [string]$AppSlug,
    [string]$CallbackUrl = 'http://localhost:5080/api/github/callback',
    [string]$AppOrigin = 'http://localhost:5080'
)
$ErrorActionPreference = 'Stop'
if (-not $ClientId) { $ClientId = Read-Host 'GitHub App Client ID (not App ID)' }
if (-not $AppSlug) { $AppSlug = Read-Host 'GitHub App slug (e.g. anybyteloginapp) or GitHub App URL' }
$AppSlug = $AppSlug.Trim()
$slugUri = $null
if ([Uri]::TryCreate($AppSlug, [UriKind]::Absolute, [ref]$slugUri)) {
    if ($slugUri.Scheme -eq 'https' -and $slugUri.Host -eq 'github.com' -and [string]::IsNullOrEmpty($slugUri.UserInfo) -and
        $slugUri.AbsolutePath -match '^/(?:apps|settings/apps|organizations/[^/]+/settings/apps)/([a-zA-Z0-9-]+)/?$') {
        $AppSlug = $Matches[1]
    } else {
        throw 'Enter the app slug (e.g. anybyteloginapp) or its github.com/apps/... or github.com/settings/apps/... URL.'
    }
}
if ([string]::IsNullOrWhiteSpace($ClientId) -or $AppSlug -notmatch '^[a-zA-Z0-9-]+$') {
    throw 'Client ID and an app slug such as anybyteloginapp are required. Do not enter a repository URL.'
}
foreach ($address in @($CallbackUrl, $AppOrigin)) {
    $parsedAddress = [Uri]$address
    if (-not $parsedAddress.IsAbsoluteUri -or ($parsedAddress.Scheme -ne 'https' -and -not ($parsedAddress.Scheme -eq 'http' -and $parsedAddress.IsLoopback))) {
        throw 'Use HTTPS or HTTP on localhost.'
    }
}
$secret = Read-Host 'GitHub App Client Secret (hidden)' -AsSecureString
$secretPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $plainSecret = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($secretPointer)
    if ([string]::IsNullOrWhiteSpace($plainSecret) -or $plainSecret.Trim().Length -lt 16) {
        throw 'Client Secret is incomplete. Copy the entire Client Secret value from GitHub, paste it into this hidden prompt and press Enter. Configuration was not changed.'
    }
    $plainSecret = $plainSecret.Trim()
    $configPath = Join-Path $PSScriptRoot '../backend/Anybyte.Api/appsettings.Local.json'
    $settings = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw -Encoding utf8 | ConvertFrom-Json } else { [pscustomobject]@{} }
    $settings | Add-Member -NotePropertyName GitHub -NotePropertyValue ([pscustomobject]@{
        ClientId = $ClientId.Trim(); ClientSecret = $plainSecret; CallbackUrl = $CallbackUrl; AppSlug = $AppSlug.Trim()
    }) -Force
    if ($null -eq $settings.App) { $settings | Add-Member -NotePropertyName App -NotePropertyValue ([pscustomobject]@{}) -Force }
    $settings.App | Add-Member -NotePropertyName Origin -NotePropertyValue $AppOrigin.TrimEnd('/') -Force
    $settings | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $configPath -Encoding utf8
    Write-Output 'Saved backend/Anybyte.Api/appsettings.Local.json (ignored by Git). Restart the server.'
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($secretPointer)
    $plainSecret = $null
    $secret.Dispose()
}

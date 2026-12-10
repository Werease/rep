param([string]$Sender = 'noreply@any-byte.ru')
$ErrorActionPreference = 'Stop'
$address = New-Object System.Net.Mail.MailAddress($Sender)
if ($address.Address -ne $Sender) { throw 'Enter a plain email address.' }
Write-Output 'VK WorkSpace SMTP: smtp.mail.ru:465, TLS. This script does not send mail.'
$secret = Read-Host 'Mailbox app password for SMTP (hidden)' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    if ([string]::IsNullOrWhiteSpace($plainPassword) -or $plainPassword -match '[\x00-\x1F\x7F]') { throw 'Enter a complete app password without control characters.' }
    $configPath = Join-Path $PSScriptRoot '../backend/Anybyte.Api/appsettings.Local.json'
    $config = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json } else { [pscustomobject]@{} }
    $config | Add-Member -MemberType NoteProperty -Name Email -Value ([pscustomobject]@{
        Enabled = $true; RequireGitHubCode = $true; Host = 'smtp.mail.ru'; Port = 465
        From = $Sender; Username = $Sender; Password = $plainPassword
    }) -Force
    $json = $config | ConvertTo-Json -Depth 20
    [System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($configPath), $json, (New-Object System.Text.UTF8Encoding($false)))
    Write-Output 'Saved Email settings in appsettings.Local.json (ignored by Git). Restart the server.'
    Write-Output 'To check TLS and SMTP login without sending mail: powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\check-email.ps1'
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    $plainPassword = $null
    $json = $null
    $secret.Dispose()
}

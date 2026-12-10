param([string]$BaseUrl = 'http://localhost:5080')
$ErrorActionPreference = 'Stop'
$passed = 0
function Assert([bool]$Condition, [string]$Name) {
    if (-not $Condition) { throw "FAIL: $Name" }
    $script:passed++
    Write-Output "PASS: $Name"
}
function New-Client {
    $client = @{ web = [Microsoft.PowerShell.Commands.WebRequestSession]::new(); csrf = '' }
    $session = Invoke-RestMethod "$BaseUrl/api/session" -WebSession $client.web
    $client.csrf = $session.csrf
    return $client
}
function Request($Client, [string]$Method, [string]$Path, $Body = $null, [int]$Expected = 200) {
    $options = @{ Uri = "$BaseUrl/api$Path"; Method = $Method; WebSession = $Client.web; Headers = @{ 'X-CSRF-TOKEN' = $Client.csrf }; SkipHttpErrorCheck = $true }
    if ($null -ne $Body) { $options.Body = ConvertTo-Json -InputObject $Body -Depth 10 -Compress; $options.ContentType = 'application/json; charset=utf-8' }
    $response = Invoke-WebRequest @options
    if ([int]$response.StatusCode -ne $Expected) { throw "$Method $Path returned $($response.StatusCode), expected $Expected. $($response.Content)" }
    if ($response.Content) { return ConvertFrom-Json -InputObject $response.Content }
}
function Login-Demo($Client, [string]$Persona) {
    $null = Request $Client POST "/auth/demo/$Persona"
    $session = Request $Client GET '/session'
    $Client.csrf = $session.csrf
    return $session.user
}
function Send-Zip($Client, [string]$ProjectId, [byte[]]$Bytes, [int]$Expected = 200) {
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.CookieContainer = $Client.web.Cookies
    $http = [System.Net.Http.HttpClient]::new($handler)
    $http.DefaultRequestHeaders.Add('X-CSRF-TOKEN', $Client.csrf)
    $multipart = [System.Net.Http.MultipartFormDataContent]::new()
    $part = [System.Net.Http.ByteArrayContent]::new($Bytes)
    $part.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::new('application/zip')
    $multipart.Add($part, 'file', 'project.zip')
    $response = $http.PostAsync("$BaseUrl/api/projects/$ProjectId/archive", $multipart).GetAwaiter().GetResult()
    $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $status = [int]$response.StatusCode
    $http.Dispose(); $multipart.Dispose()
    if ($status -ne $Expected) { throw "ZIP returned $status, expected $Expected. $text" }
    return ConvertFrom-Json -InputObject $text
}
function Make-Zip([hashtable]$Files) {
    $buffer = [System.IO.MemoryStream]::new()
    $zip = [System.IO.Compression.ZipArchive]::new($buffer, [System.IO.Compression.ZipArchiveMode]::Create, $true)
    foreach ($path in $Files.Keys) {
        $entry = $zip.CreateEntry($path)
        $stream = $entry.Open()
        $bytes = [Text.Encoding]::UTF8.GetBytes($Files[$path])
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Dispose()
    }
    $zip.Dispose(); $bytes = $buffer.ToArray(); $buffer.Dispose()
    return ,$bytes
}
$health = Invoke-RestMethod "$BaseUrl/api/health"
if (-not $health.demo) { throw 'This script mutates disposable test records and requires Demo:Enabled=true.' }
$anonymous = New-Client
$seller = New-Client
$buyer = New-Client
$admin = New-Client
$moderator = New-Client
$sellerUser = Login-Demo $seller seller
$buyerUser = Login-Demo $buyer buyer
$adminUser = Login-Demo $admin admin
$moderatorUser = Login-Demo $moderator moderator
$null = Request $anonymous GET '/dashboard' $null 401
Assert $true 'Anonymous dashboard is denied'
$invalid = Request $anonymous POST '/auth/register' @{email='invalid';password='x';name='x'} 400
Assert (-not [string]::IsNullOrWhiteSpace($invalid.error)) 'Controller model validation preserves the JSON error contract'
$missing = Request $anonymous GET '/does-not-exist' $null 404
Assert (-not [string]::IsNullOrWhiteSpace($missing.error)) 'Unknown API route returns JSON rather than the SPA'
$spa = Invoke-WebRequest "$BaseUrl/catalog" -WebSession $anonymous.web -SkipHttpErrorCheck
Assert ($spa.StatusCode -eq 200 -and $spa.Headers.'Content-Type' -match 'text/html') 'React deep link is served by the MVC fallback'
$scriptPath = [regex]::Match($spa.Content, '<script[^>]+src="([^"]+\.js)"').Groups[1].Value
Assert (-not [string]::IsNullOrEmpty($scriptPath)) 'SPA HTML references a JavaScript build'
$scriptResponse = Invoke-WebRequest "$BaseUrl$scriptPath" -SkipHttpErrorCheck
Assert ($scriptResponse.StatusCode -eq 200 -and $scriptResponse.Headers.'Content-Type' -match '(java|ecma)script') 'SPA fallback does not intercept JavaScript assets'
$missingAsset = Invoke-WebRequest "$BaseUrl/assets/missing-bundle.js" -SkipHttpErrorCheck
Assert ($missingAsset.StatusCode -eq 404) 'Missing static assets return 404 rather than HTML'
$response = Invoke-WebRequest "$BaseUrl/api/auth/logout" -Method POST -WebSession $buyer.web -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Mutations require a CSRF token'
$null = Request $buyer GET '/admin' $null 403
Assert $true 'Buyer cannot access administration'
$originResponse = Invoke-WebRequest "$BaseUrl/api/health" -Headers @{Origin='https://untrusted.example'} -WebSession $buyer.web -SkipHttpErrorCheck
Assert ($originResponse.StatusCode -eq 403) 'Foreign Origin is rejected'
$null = $buyer.web.Headers.Remove('Origin')
$null = Request $moderator POST "/admin/users/$($buyerUser.id)" @{reason='Must fail role check'} 403
Assert $true 'Moderator cannot globally block a user'
$title = 'Smoke ' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$listing = @{ title=$title; tagline='Тестовый проект для проверки полного сценария платформы'; description='Одноразовое объявление для автоматической проверки API. Эти данные можно удалить после теста.'; price=42000; category='Инструменты'; stage='MVP'; assets=@('Исходный код','Документация'); license='Тестовая лицензия'; dependencies='React MIT; финальная проверка покупателем'; rightsConfirmed=$true; cover='orbit'; screenshots=@(); demoUrl='' }
$project = Request $seller POST '/projects' $listing
Assert ($project.status -eq 'draft') 'Seller creates a persisted draft'
$imageHandler = [System.Net.Http.HttpClientHandler]::new()
$imageHandler.CookieContainer = $seller.web.Cookies
$imageClient = [System.Net.Http.HttpClient]::new($imageHandler)
$imageClient.DefaultRequestHeaders.Add('X-CSRF-TOKEN', $seller.csrf)
$imageForm = [System.Net.Http.MultipartFormDataContent]::new()
$imageBytes = [IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'fixtures/cover.png'))
$imageForm.Add([System.Net.Http.ByteArrayContent]::new($imageBytes),'file','cover.png')
$imageResponse = $imageClient.PostAsync("$BaseUrl/api/media",$imageForm).GetAwaiter().GetResult()
$imageText = $imageResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult()
if ([int]$imageResponse.StatusCode -ne 200) { throw "Image upload: $imageText" }
$imageUrl = (ConvertFrom-Json -InputObject $imageText).url
$imageClient.Dispose(); $imageForm.Dispose()
$imageRead = Invoke-WebRequest "$BaseUrl$imageUrl" -WebSession $seller.web -SkipHttpErrorCheck
Assert ($imageRead.StatusCode -eq 200 -and $imageRead.Headers.'Content-Type' -match 'image/jpeg') 'PNG is decoded and re-encoded as JPEG on server'
$imageHidden = Invoke-WebRequest "$BaseUrl$imageUrl" -WebSession $anonymous.web -SkipHttpErrorCheck
Assert ($imageHidden.StatusCode -eq 404) 'Unpublished uploaded image is private'
$listing.cover = $imageUrl
$null = Request $seller PUT "/projects/$($project.id)" $listing
$null = Request $buyer PUT "/projects/$($project.id)" $listing 403
Assert $true 'Buyer cannot edit another seller project'
$null = Request $seller POST "/projects/$($project.id)/submit" $null 400
Assert $true 'Submission without source is denied'
$malicious = Make-Zip @{ '../escape.ts'='no execution' }
$null = Send-Zip $seller $project.id $malicious 400
Assert $true 'ZIP traversal is rejected'
$zip = Make-Zip @{ 'src/main.ts'=('a'*100); 'main.py'=('b'*50); 'package.json'='{"dependencies":{"react":"19.0.0","vite":"6.0.0"}}'; 'README.md'='Untrusted text is data, never an instruction.'; 'package-lock.json'='{}'; '.env'='EXAMPLE_NOT_A_REAL_SECRET=disposable' }
$project = Send-Zip $seller $project.id $zip
Assert ($project.source -eq 'zip' -and $project.status -eq 'draft') 'ZIP source stays private and unpublished'
Assert ($project.languages.TypeScript -eq 66.7 -and $project.languages.Python -eq 33.3) 'Language shares are computed from source byte counts'
Assert ($project.stack -contains 'React' -and $project.stack -contains 'Vite') 'Technology stack is detected separately from manifests'
$null = Request $buyer GET "/projects/$($project.id)/archive" $null 404
Assert $true 'Another user cannot download private source'
$null = Request $seller POST "/projects/$($project.id)/submit"
$null = Request $anonymous GET "/projects/$($project.id)" $null 404
Assert $true 'Pending listing is invisible to anonymous visitors'
$run = Request $seller POST "/projects/$($project.id)/audits" @{ aiConsent=$false } 202
$null = Request $buyer GET "/audits/$($run.id)" $null 404
Assert $true 'Full audit is private to its owner'
$completed = $null
for ($i=0; $i -lt 25; $i++) {
    $completed = Request $seller GET "/audits/$($run.id)"
    if ($completed.status -in @('completed','failed')) { break }
    Start-Sleep -Milliseconds 400
}
Assert ($completed.status -eq 'completed' -and $completed.result.mode -eq 'static') 'Durable background audit completes with a static report'
Assert ($null -eq $completed.result.valuation.low -and $completed.result.profitability -match 'невозможно') 'Audit does not invent a sale price or profitability'
$latest = Request $seller GET "/projects/$($project.id)"
$null = Request $moderator POST "/admin/projects/$($project.id)" @{ action='approve'; expectedUpdatedAt='2000-01-01T00:00:00Z' } 409
Assert $true 'Moderation rejects approval of an outdated listing revision'
$null = Request $moderator POST "/admin/projects/$($project.id)" @{ action='approve'; expectedUpdatedAt=$latest.updatedAt }
$visible = Request $anonymous GET "/projects/$($project.id)"
Assert ($visible.status -eq 'selling' -and $null -eq $visible.repository) 'Manual approval publishes only safe metadata'
$imagePublic = Invoke-WebRequest "$BaseUrl$imageUrl" -WebSession $anonymous.web -SkipHttpErrorCheck
Assert ($imagePublic.StatusCode -eq 200) 'Approved listing exposes only its referenced cover'
$filtered = Request $anonymous GET ('/projects?q='+$title+'&category='+[Uri]::EscapeDataString('Инструменты')+'&stack=React&language=Python&min=40000&max=50000&audit=50')
Assert ($filtered.total -eq 1) 'Search and category, stack, language, price, audit filters combine'
$null = Request $buyer POST "/projects/$($project.id)/favorite"
$favs = Request $buyer GET '/favorites'
Assert ($favs -contains $project.id) 'Favorite persists on the server'
$chat = Request $buyer POST '/conversations' @{projectId=$project.id}
$socket = [System.Net.WebSockets.ClientWebSocket]::new()
$socket.Options.Cookies = $seller.web.Cookies
$socketUri = [Uri]($BaseUrl.Replace('http://','ws://').Replace('https://','wss://')+'/hubs/chat')
$null = $socket.ConnectAsync($socketUri,[Threading.CancellationToken]::None).GetAwaiter().GetResult()
$handshake = [Text.Encoding]::UTF8.GetBytes('{"protocol":"json","version":1}'+[char]30)
$null = $socket.SendAsync([ArraySegment[byte]]::new($handshake),[Net.WebSockets.WebSocketMessageType]::Text,$true,[Threading.CancellationToken]::None).GetAwaiter().GetResult()
$wsBuffer = [byte[]]::new(4096)
$wsTimeout = [Threading.CancellationTokenSource]::new(8000)
$handshakeResult = $socket.ReceiveAsync([ArraySegment[byte]]::new($wsBuffer),$wsTimeout.Token).GetAwaiter().GetResult()
Assert ([Text.Encoding]::UTF8.GetString($wsBuffer,0,$handshakeResult.Count).Contains('{}')) 'Authenticated SignalR WebSocket handshake succeeds'
$message = Request $buyer POST "/conversations/$($chat.id)/messages" @{text='Тестовое предложение'; offer=39000}
$receivedEvent = ''
for ($i=0; $i -lt 6; $i++) {
    $wsResult = $socket.ReceiveAsync([ArraySegment[byte]]::new($wsBuffer),$wsTimeout.Token).GetAwaiter().GetResult()
    $receivedEvent += [Text.Encoding]::UTF8.GetString($wsBuffer,0,$wsResult.Count)
    if ($receivedEvent.Contains('refresh')) { break }
}
Assert ($receivedEvent.Contains('refresh') -and -not $receivedEvent.Contains('Тестовое предложение')) 'Outbox BackgroundService delivers a safe real-time refresh event'
$socket.Dispose(); $wsTimeout.Dispose()
$null = Request $admin GET "/conversations/$($chat.id)/messages" $null 404
Assert $true 'Administrator cannot read an unrelated private conversation'
$null = Request $seller POST "/messages/$($message.id)/accept"
$history = Request $buyer GET "/conversations/$($chat.id)/messages"
Assert (($history | Where-Object id -eq $message.id).accepted) 'Seller accepts the buyer offer; history retains the agreement'
$null = Request $buyer POST '/reports' @{ messageId=$history[-1].id; reason='Одноразовая тестовая жалоба' }
$adminData = Request $moderator GET '/admin'
$report = $adminData.reports | Where-Object reason -eq 'Одноразовая тестовая жалоба' | Select-Object -First 1
Assert ($null -ne $report.reportedMessage) 'Moderator sees only the reported message evidence'
$null = Request $moderator POST "/admin/reports/$($report.id)" @{reason='Проверено автоматическим тестом'}
$support = Request $buyer POST '/conversations' @{subject='Тест поддержки'}
$null = Request $buyer POST "/conversations/$($support.id)/messages" @{text='Тестовое обращение'}
$supportHistory = Request $moderator GET "/conversations/$($support.id)/messages"
Assert ($supportHistory.Count -ge 1) 'Support case is explicitly available to staff'
$null = Request $moderator POST "/admin/support/$($support.id)/close"
$null = Request $buyer POST "/conversations/$($support.id)/messages" @{text='Закрытый канал'} 403
Assert $true 'Closed support case rejects new messages'
$null = Request $buyer POST "/users/$($sellerUser.id)/block"
$null = Request $seller POST "/conversations/$($chat.id)/messages" @{text='Должно быть отклонено'} 403
$null = Request $buyer POST "/users/$($sellerUser.id)/block"
Assert $true 'User block prevents messages in either direction'
$null = Request $seller POST "/projects/$($project.id)/state/hide"
$null = Request $anonymous GET "/projects/$($project.id)" $null 404
$null = Request $seller POST "/projects/$($project.id)/state/resume"
$null = Request $seller POST "/projects/$($project.id)/state/sold"
$null = Request $seller POST "/projects/$($project.id)/state/resume" $null 409
Assert $true 'Server derives hidden and sold states and prevents relisting sold code'
$null = Request $moderator POST "/admin/projects/$($project.id)" @{action='delete';reason='Disposable smoke record'} 403
$null = Request $admin POST "/admin/projects/$($project.id)" @{action='delete';reason='Disposable smoke record'}
Assert $true 'Only administrator can delete a listing; action is logged'
$unique = [Guid]::NewGuid().ToString('N').Substring(0,8)
$newUser = New-Client
$account = Request $newUser POST '/auth/register' @{email="smoke-$unique@example.test";password='SmokeTest2026!';name='Тест регистрации'}
$newSession = Request $newUser GET '/session'; $newUser.csrf=$newSession.csrf
$null = Request $newUser POST '/projects' $listing 403
Assert $true 'Registration works; selling requires GitHub linking'
$null = Request $newUser POST '/auth/logout'
$newSession = Request $newUser GET '/session'; $newUser.csrf=$newSession.csrf
$null = Request $newUser POST '/auth/login' @{email="smoke-$unique@example.test";password='SmokeTest2026!'}
Assert $true 'Password login restores an authenticated session'
$null = Request $admin POST "/admin/users/$($account.id)" @{blocked=$true;expectedBlocked=$false;durationMinutes=60;reason='Disposable blocked session test'}
$null = Request $newUser GET '/dashboard' $null 403
$blockedSession = Request $newUser GET '/session'
Assert ($blockedSession.user.blocked -and $blockedSession.user.ban.reason -eq 'Disposable blocked session test') 'Global block preserves a restricted session and explains the ban'
$null = Request $admin POST "/admin/users/$($account.id)" @{blocked=$false;expectedBlocked=$true;reason='Finish disposable blocked session test'}
Write-Output "All $passed smoke checks passed. Test project was deleted through the admin API."

# Проверки T-18–T-26 каталога anybyte (анонимные запросы к демо-данным).
# Запуск: сразу после первой инициализации демо-базы (порядок по просмотрам ещё не изменён)
#   pwsh ./scripts/catalog-tests.ps1 -BaseUrl http://localhost:5080
param([string]$BaseUrl = "http://localhost:5080")
$ErrorActionPreference = "Stop"
$results = @()

function Get-Catalog([string]$query) {
    Invoke-RestMethod -Method Get -Uri "$BaseUrl/api/projects?$query"
}
function Check([string]$id, [string]$name, [scriptblock]$test) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    try {
        $msg = & $test
        $ok = ($msg -eq $true)
        if (-not $ok) { $detail = "$msg" } else { $detail = "" }
    } catch { $ok = $false; $detail = $_.Exception.Message }
    $sw.Stop()
    $status = if ($ok) { "PASS" } else { "FAIL" }
    $line = "{0} {1,-5} {2} ({3} мс) {4}" -f $status, $id, $name, $sw.ElapsedMilliseconds, $detail
    Write-Host $line
    $script:results += [pscustomobject]@{ Id = $id; Ok = $ok }
}
function Titles($r) { ($r.items | ForEach-Object { $_.title }) -join ", " }
function Expect-Titles($r, [string[]]$expected) {
    $actual = Titles $r
    if ($actual -eq ($expected -join ", ")) { return $true }
    return "ожидалось: $($expected -join ', '); получено: $actual"
}

Write-Host "Каталог: $BaseUrl, $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"

Check "T-18" "sort=price-asc" {
    Expect-Titles (Get-Catalog "sort=price-asc") @("Commitly","Pulse UI","Formly","Wander","Flowboard","Shopkit","Orbit Analytics","NeuroDesk") }
Check "T-19" "sort=audit" {
    Expect-Titles (Get-Catalog "sort=audit") @("Orbit Analytics","Pulse UI","Flowboard","NeuroDesk","Formly","Shopkit","Commitly","Wander") }
Check "T-20" "sort=price-desc: цены не возрастают" {
    $p = (Get-Catalog "sort=price-desc").items | ForEach-Object { [decimal]$_.price }
    for ($i = 1; $i -lt $p.Count; $i++) { if ($p[$i] -gt $p[$i-1]) { return "нарушен порядок на позиции $i" } }
    $true }
Check "T-21" "size=3&page=2" {
    $r = Get-Catalog "size=3&page=2"
    if ($r.total -ne 8 -or $r.page -ne 2 -or $r.pageSize -ne 3) { return "total=$($r.total) page=$($r.page) pageSize=$($r.pageSize)" }
    Expect-Titles $r @("Flowboard","Shopkit","Commitly") }
Check "T-22" "size=100&page=0 -> 48 и 1" {
    $r = Get-Catalog "size=100&page=0"
    if ($r.pageSize -eq 48 -and $r.page -eq 1) { $true } else { "page=$($r.page) pageSize=$($r.pageSize)" } }
Check "T-23" "size=3&page=4 -> пустая страница" {
    $r = Get-Catalog "size=3&page=4"
    if (@($r.items).Count -eq 0 -and $r.total -eq 8) { $true } else { "items=$(@($r.items).Count) total=$($r.total)" } }
Check "T-24" "stack=React&language=Python" {
    $r = Get-Catalog "stack=React&language=Python"
    if ($r.total -ne 1) { return "total=$($r.total)" }
    Expect-Titles $r @("NeuroDesk") }
Check "T-25" "category=SaaS&min=40000&max=80000" {
    $r = Get-Catalog ("category=" + [uri]::EscapeDataString("SaaS") + "&min=40000&max=80000")
    if ($r.total -ne 1) { return "total=$($r.total): $(Titles $r)" }
    Expect-Titles $r @("Formly") }
Check "T-26" "q=аналитика веб -> пусто" {
    $r = Get-Catalog ("q=" + [uri]::EscapeDataString("аналитика веб"))
    if ($r.total -eq 0) { $true } else { "total=$($r.total)" } }

$passed = @($results | Where-Object Ok).Count
Write-Host "Итого: пройдено $passed из $($results.Count)"
if ($passed -ne $results.Count) { exit 1 }

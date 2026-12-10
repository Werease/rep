# Нагрузочное испытание каталога anybyte (NFR-07, п. 3.3 записки).
# Перед запуском наполнить каталог (seed-catalog.sql) до нужного N и запустить сервер в конфигурации Release.
#   pwsh ./scripts/perf-catalog.ps1 -BaseUrl http://localhost:5080 -N 1000 -ServerProcess Anybyte.Api
param(
    [string]$BaseUrl = "http://localhost:5080",
    [int]$N = 100,
    [string]$ServerProcess = "Anybyte.Api",
    [int]$Warmup = 20,
    [int]$Runs = 200,
    [int]$Clients = 10,
    [int]$PerClient = 50
)
$ErrorActionPreference = "Stop"
$client = [System.Net.Http.HttpClient]::new()

function Measure-Query([string]$q, [int]$count) {
    $times = New-Object System.Collections.Generic.List[double]
    for ($i = 0; $i -lt $count; $i++) {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $resp = $client.GetAsync("$BaseUrl/api/projects?$q").GetAwaiter().GetResult()
        $null = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $sw.Stop()
        if (-not $resp.IsSuccessStatusCode) { throw "HTTP $([int]$resp.StatusCode) на $q" }
        $times.Add($sw.Elapsed.TotalMilliseconds)
    }
    return $times
}
function Percentile($values, [double]$p) {
    $s = $values | Sort-Object
    $idx = [math]::Ceiling($p / 100 * $s.Count) - 1
    return [math]::Round($s[[math]::Max(0, $idx)], 1)
}

$total = (Invoke-RestMethod "$BaseUrl/api/projects?size=1").total
if ($total -ne $N) { Write-Warning "В каталоге $total публичных объявлений, а не $N" }
$lastPage = [math]::Max(1, [math]::Ceiling($total / 48))
$queries = [ordered]@{
    Q1 = ""
    Q2 = "q=Analytics"
    Q3 = "stack=React&language=Python"
    Q4 = "category=SaaS&min=40000&max=200000&audit=80&sort=price-asc"
    Q5 = "size=48&page=$lastPage"
}

$row = [ordered]@{ N = $total }
foreach ($k in $queries.Keys) {
    $null = Measure-Query $queries[$k] $Warmup
    $t = Measure-Query $queries[$k] $Runs
    if ($k -eq "Q1") { $row["Q1_median_ms"] = Percentile $t 50 }
    $row["${k}_p95_ms"] = Percentile $t 95
}

$proc = Get-Process -Name $ServerProcess -ErrorAction SilentlyContinue | Select-Object -First 1
$row["WorkingSet_MB"] = if ($proc) { [math]::Round($proc.WorkingSet64 / 1MB) } else { "процесс не найден" }

# параллельная нагрузка: 10 клиентов по 50 запросов Q4
$q4 = "$BaseUrl/api/projects?$($queries.Q4)"
$jobs = 1..$Clients | ForEach-Object -ThrottleLimit $Clients -Parallel {
    $c = [System.Net.Http.HttpClient]::new(); $errors = 0
    for ($i = 0; $i -lt $using:PerClient; $i++) {
        $r = $c.GetAsync($using:q4).GetAwaiter().GetResult()
        if ([int]$r.StatusCode -ge 500) { $errors++ }
    }
    $errors
}
$row["Errors_5xx"] = ($jobs | Measure-Object -Sum).Sum
$proc = Get-Process -Name $ServerProcess -ErrorAction SilentlyContinue | Select-Object -First 1
if ($proc) { $row["WorkingSet_after_parallel_MB"] = [math]::Round($proc.WorkingSet64 / 1MB) }

[pscustomobject]$row | Format-List
[pscustomobject]$row | Export-Csv -Append -NoTypeInformation -Path "perf-results.csv"
Write-Host "Строка добавлена в perf-results.csv — значения переносятся в таблицу 3.6 записки."

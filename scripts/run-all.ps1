# Сбор результатов для записки anybyte (пп. 3.2.1–3.2.3, 3.3.2, приложение В).
# Запуск из корня репозитория, PowerShell 7:
#   pwsh ./scripts/run-all.ps1 -Author "ваше имя или e-mail в git" -Pg "postgresql://user:pass@localhost:5432/anybyte_test"
# Перед запуском:
#   1) сервер запущен в Release на ТЕСТОВОЙ базе PostgreSQL со свежими демо-данными
#      (seed-catalog.sql дописывает объявления в базу — не запускать на рабочей);
#   2) psql доступен в PATH; smoke-test.ps1 сверен с текущим API.
# Результат: папка results-<дата>, её целиком нужно прислать для переноса в записку.
param(
    [Parameter(Mandatory)] [string]$Author,
    [Parameter(Mandatory)] [string]$Pg,
    [string]$BaseUrl = "http://localhost:5080",
    [string]$ServerProcess = "Anybyte.Api",
    [string]$Db = "PostgreSQL",
    [switch]$SkipPerf
)
$ErrorActionPreference = "Continue"
$out = Join-Path (Get-Location) ("results-" + (Get-Date -Format "yyyy-MM-dd_HH-mm"))
New-Item -ItemType Directory -Force $out | Out-Null
$here = $PSScriptRoot

# 1. Стенд
$stand = @(
    "Дата: $(Get-Date -Format 'dd.MM.yyyy HH:mm')"
    "ОС: $([System.Runtime.InteropServices.RuntimeInformation]::OSDescription)"
    "Процессор: $((Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1).Name)"
    "ОЗУ, ГБ: $([math]::Round((Get-CimInstance Win32_ComputerSystem -ErrorAction SilentlyContinue).TotalPhysicalMemory / 1GB, 1))"
    ".NET: $(dotnet --version 2>&1)"
    "PostgreSQL: $(psql $Pg -tAc 'select version()' 2>&1)"
    "Коммит сборки: $(git rev-parse --short HEAD 2>&1) $(git log -1 --format=%cd --date=short 2>&1)"
    "Репозиторий: $(git remote get-url origin 2>&1)"
)
$stand | Set-Content "$out/stand.txt" -Encoding utf8

# 2. Коммиты автора (таблица 3.6)
git log --author="$Author" --date=short --pretty=format:"%h|%ad|%s" | Set-Content "$out/commits.txt" -Encoding utf8
git log --author="$Author" --shortstat --pretty=format:"%h" | Set-Content "$out/commits-stat.txt" -Encoding utf8

# 3. Функциональные проверки (сначала каталог: ему нужен нетронутый порядок демо-данных)
& "$here/catalog-tests.ps1" -BaseUrl $BaseUrl *>&1 | Tee-Object "$out/catalog-tests-$Db.txt"
if (Test-Path "$here/smoke-test.ps1") {
    & "$here/smoke-test.ps1" *>&1 | Tee-Object "$out/smoke-test-$Db.txt"
} else { "smoke-test.ps1 не найден рядом с run-all.ps1" | Set-Content "$out/smoke-test-$Db.txt" }
if (Test-Path "$here/e2e-core.ps1") {
    & "$here/e2e-core.ps1" *>&1 | Tee-Object "$out/e2e-core-$Db.txt"
}

# 4. Производительность (таблица 3.2): 100, 1 000, 10 000 объявлений
if (-not $SkipPerf) {
    Push-Location $out
    foreach ($n in 100, 1000, 10000) {
        psql $Pg -v target=$n -f "$here/seed-catalog.sql" *>&1 | Tee-Object "seed-$n.txt"
        & "$here/perf-catalog.ps1" -BaseUrl $BaseUrl -N $n -ServerProcess $ServerProcess *>&1 | Tee-Object "perf-$n.txt"
    }
    Pop-Location
}
Write-Host "Готово: $out"

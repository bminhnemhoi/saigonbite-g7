# Runs the Playwright end-to-end suite (Tier 4 c, NFR7) against a fresh database.
#   powershell -ExecutionPolicy Bypass -File tests\run-e2e.ps1
# Output: tests\e2e-results\ (e2e.trx, e2e.html, traces\*.zip, screens\*.png, app.log)
param(
    [string]$Url = "http://localhost:5090",
    [string]$Database = "SaigonBite_E2E",
    [string]$Server = "localhost"
)
$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent
$results = Join-Path $PSScriptRoot "e2e-results"
if (Test-Path $results) { Remove-Item $results -Recurse -Force }
New-Item -ItemType Directory -Force $results | Out-Null

Write-Host "1/4 Reset database $Database"
sqlcmd -S $Server -E -C -Q "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END" | Out-Null

Write-Host "2/4 Build and start the app on $Url (Vietnam time starts at 15:00 today)"
dotnet build "$repo\SaigonBite.sln" -c Release -v q -nologo | Out-Null
$env:ConnectionStrings__SaigonBite = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:Clock__StartVietnamTime = (Get-Date).ToUniversalTime().AddHours(7).ToString("yyyy-MM-dd") + "T15:00:00"
$env:Seed__HistoryDays = "14"
$env:Grading__Enabled = 'true'
$env:Grading__Code = [Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N')
$env:Grading__EndsUtc = [DateTimeOffset]::UtcNow.AddHours(1).ToString('o')
$env:ASPNETCORE_ENVIRONMENT = "Production"
$web = Join-Path $repo "src\SaigonBite.Web"
$app = Start-Process -FilePath "dotnet" -ArgumentList "run --project `"$web`" -c Release --no-build --no-launch-profile --urls $Url" `
    -RedirectStandardOutput "$results\app.log" -RedirectStandardError "$results\app.err.log" -PassThru -WindowStyle Hidden
try {
    $ready = $false
    for ($i = 0; $i -lt 120 -and -not $ready; $i++) {
        try { $ready = (Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200 } catch { Start-Sleep -Seconds 1 }
    }
    if (-not $ready) { throw "The app did not start. See $results\app.log" }

    Write-Host "3/4 Run the Playwright tests (Microsoft Edge, headless)"
    $env:SAIGONBITE_URL = $Url
    $env:E2E_ARTIFACTS = $results
    dotnet test "$repo\tests\SaigonBite.E2E" -c Release --no-build --results-directory $results `
        --logger "trx;LogFileName=e2e.trx" --logger "html;LogFileName=e2e.html" --logger "console;verbosity=normal"
    $code = $LASTEXITCODE
}
finally {
    Write-Host "4/4 Stop the app"
    Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object { $_.CommandLine -like "*$Url*" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Get-NetTCPConnection -LocalPort ([Uri]$Url).Port -State Listen -ErrorAction SilentlyContinue |
        ForEach-Object { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue }
}
Write-Host "Results: $results"
exit $code

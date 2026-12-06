param([string]$Url = "http://localhost:5095", [string]$Database = "SaigonBite_Video")
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path
sqlcmd -S localhost -E -C -Q "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END" | Out-Null
dotnet build "$repo\SaigonBite.sln" -c Release -v q -nologo | Out-Null
$env:ConnectionStrings__SaigonBite = "Server=localhost;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:Clock__StartVietnamTime = (Get-Date).ToUniversalTime().AddHours(7).ToString("yyyy-MM-dd") + "T15:00:00"
$env:Seed__HistoryDays = "14"
$env:Grading__Enabled = 'true'
$env:Grading__PublicRoles = 'true'
$env:Grading__EndsUtc = [DateTimeOffset]::UtcNow.AddHours(8).ToString('o')
$env:ASPNETCORE_ENVIRONMENT = "Production"
$log = if ($env:SB_VIDEO_OUT) { $env:SB_VIDEO_OUT } else { Join-Path $repo "tools\video\out" }
Start-Process -FilePath "dotnet" -ArgumentList "run --project `"$repo\src\SaigonBite.Web`" -c Release --no-build --no-launch-profile --urls $Url" -RedirectStandardOutput "$log\app.log" -RedirectStandardError "$log\app.err.log" -WindowStyle Hidden
for ($i = 0; $i -lt 120; $i++) { try { if ((Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { "ready"; break } } catch { Start-Sleep 1 } }

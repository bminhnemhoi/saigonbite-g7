# Produces the Part 3 submission from a clean clone of main: runs every test, renders the evidence, then builds the
# report (PDF with bookmarks), slides, Contribution Statement, Appendix, Team Workbook and the source zip.
#
#   powershell -ExecutionPolicy Bypass -File tools\report\finalize_part3.ps1 -Out "<submission folder>" -Part2Docx "<Part 2 .docx>"
#        -Template "<SE report template .docx>" -Workbook "<Part 2 workbook .xlsx>" [-Clone D:\saigonbite-g7] [-Tag v1.0.0] [-PayPal simulated|sandbox]
#
# Needs: .NET 8 SDK, SQL Server on localhost (Windows authentication), Microsoft Edge, Python 3 with python-docx, openpyxl,
# playwright, pymupdf; Node.js; Microsoft Word, PowerPoint and Excel (PDF export and formula recalculation); git and gh.
param(
  [Parameter(Mandatory = $true)][string]$Out,
  [Parameter(Mandatory = $true)][string]$Part2Docx,
  [Parameter(Mandatory = $true)][string]$Template,
  [Parameter(Mandatory = $true)][string]$Workbook,
  [string]$Clone = "D:\saigonbite-g7",
  [string]$Ref = "origin/main",
  [string]$Tag = "",
  [string]$Deploy = "https://saigonbite-g7.azurewebsites.net/",
  [ValidateSet("simulated", "sandbox")][string]$PayPal = "simulated",
  [string]$PptxSkill = "$env:USERPROFILE\.claude\skills\synced\8970aa71-7356-41c7-8ab9-a47bd6676d1b_95e5a8cc-809a-4ef6-be97-2ea8dc6b6f10\pptx"
)
$ErrorActionPreference = "Stop"
function Step($t) { Write-Host ""; Write-Host "== $t" -ForegroundColor Cyan }
New-Item -ItemType Directory -Force $Out | Out-Null

Step "1/8 Clean clone of $Ref at $Clone"
if (-not (Test-Path "$Clone\.git")) { git clone -q https://github.com/bminhnemhoi/saigonbite-g7.git $Clone }
git -C $Clone fetch -q --tags origin
git -C $Clone checkout -q -f --detach $(if ($Tag) { $Tag } else { $Ref })
git -C $Clone clean -q -fdx -e "node_modules"
Set-Location $Clone
$sha = (git rev-parse --short HEAD).Trim(); Write-Host "commit $sha"
$ev = "$Clone\docs\part3\evidence"
if (Test-Path $ev) { Remove-Item "$ev\*" -Recurse -Force }
New-Item -ItemType Directory -Force $ev, "$ev\manual", "$ev\e2e" | Out-Null

Step "2/8 Unit tests"
dotnet build SaigonBite.sln -c Release -nologo -v q | Out-Null
dotnet test tests\SaigonBite.Tests -c Release --no-build -nologo --logger "console;verbosity=normal" `
  --logger "trx;LogFileName=$ev\unit.trx" --logger "html;LogFileName=$ev\unit.html" 2>&1 | Out-File -Encoding utf8 "$ev\unit-console.txt"
Get-Content "$ev\unit-console.txt" -Tail 5

Step "3/8 Playwright end-to-end tests"
powershell -ExecutionPolicy Bypass -File tests\run-e2e.ps1 2>&1 | Out-File -Encoding utf8 "$ev\e2e-console.txt"
Get-Content "$ev\e2e-console.txt" -Tail 8
Copy-Item tests\e2e-results\e2e.trx, tests\e2e-results\e2e.html "$ev\e2e\"
Copy-Item tests\e2e-results\screens "$ev\e2e\screens" -Recurse -Force

Step "4/8 Browser checks M-01..M-04 on a fresh database"
$db = "SaigonBite_Checks"
sqlcmd -S localhost -E -C -Q "IF DB_ID('$db') IS NOT NULL BEGIN ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$db]; END" | Out-Null
$env:ConnectionStrings__SaigonBite = "Server=localhost;Database=$db;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:Clock__StartVietnamTime = (Get-Date).ToUniversalTime().AddHours(7).ToString("yyyy-MM-dd") + "T15:00:00"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$app = Start-Process dotnet -PassThru -WindowStyle Hidden -WorkingDirectory "$Clone\src\SaigonBite.Web" `
  -ArgumentList "bin\Release\net8.0\SaigonBite.Web.dll --urls http://localhost:5085"
try {
  for ($i = 0; $i -lt 90; $i++) { try { if ((Invoke-WebRequest http://localhost:5085/ -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { break } } catch { Start-Sleep 1 } }
  python tools\report\manual_checks.py http://localhost:5085 "$ev\manual"
} finally {
  Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
  Remove-Item Env:ConnectionStrings__SaigonBite, Env:Clock__StartVietnamTime -ErrorAction SilentlyContinue
}

Step "4b/8 App screenshots for the report and slides (fresh database, demo clock 15:00, PayPal simulated)"
$db = "SaigonBite_Shots"
sqlcmd -S localhost -E -C -Q "IF DB_ID('$db') IS NOT NULL BEGIN ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$db]; END" | Out-Null
$env:ConnectionStrings__SaigonBite = "Server=localhost;Database=$db;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:Clock__StartVietnamTime = (Get-Date).ToUniversalTime().AddHours(7).ToString("yyyy-MM-dd") + "T15:00:00"
$env:ASPNETCORE_ENVIRONMENT = "Production"     # no user secrets, so the run never depends on PayPal keys
$app = Start-Process dotnet -PassThru -WindowStyle Hidden -WorkingDirectory "$Clone\src\SaigonBite.Web" `
  -ArgumentList "bin\Release\net8.0\SaigonBite.Web.dll --urls http://localhost:5086"
try {
  for ($i = 0; $i -lt 90; $i++) { try { if ((Invoke-WebRequest http://localhost:5086/ -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { break } } catch { Start-Sleep 1 } }
  python tools\report\app_shots.py "$Clone\design\part3\screens" http://localhost:5086
  if ($LASTEXITCODE -ne 0) { throw "app_shots.py failed" }
  Copy-Item "$ev\e2e\screens\E2E-05-rejected.png" "$Clone\design\part3\screens\" -Force
} finally {
  Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
  Remove-Item Env:ConnectionStrings__SaigonBite, Env:Clock__StartVietnamTime -ErrorAction SilentlyContinue
}

Step "5/8 Evidence images and GitHub history"
python tools\report\evidence_shots.py $ev
python tools\report\github_shot.py "$ev\github-commits.png" HEAD 40

Step "6/8 Report"
# the newest finished, successful CI run of main (a run of the last push may still be in progress)
$ci = @(gh run list -R bminhnemhoi/saigonbite-g7 --branch main --status success --limit 1 --json url | ConvertFrom-Json)
$ciArgs = if ($ci.Count -gt 0 -and $ci[0].url) { @("--ci-run", $ci[0].url) } else { @() }
$docx = "$Out\_source\TeamG7_Part3_Report.docx"; New-Item -ItemType Directory -Force "$Out\_source" | Out-Null
python tools\report\build_part3.py . $Part2Docx $Template $docx --evidence $ev --e2e "$ev\e2e" --shots design\part3\screens `
  --deploy $Deploy --paypal $PayPal --git-shot "$ev\github-commits.png" --facts "$Out\_source\facts.json" @ciArgs
if ($LASTEXITCODE -ne 0) { throw "build_part3.py failed" }
cscript //nologo tools\report\docx2pdf.vbs $docx "$Out\TeamG7_Part3_Report.pdf"

Step "7/8 Slides, Contribution Statement, Appendix, Team Workbook"
$env:SKILL_DIR = $PptxSkill; $env:NODE_PATH = "$Clone\tools\slides\node_modules"
Push-Location tools\slides; if (-not (Test-Path node_modules)) { npm ci --silent }
node build_slides_p3.js "$Out\TeamG7_Part3_Presentation.pptx" "$Out\_source\facts.json"; Pop-Location
python tools\report\build_extras.py $Template "$Out\_source"
foreach ($n in "TeamG7_Part3_Contribution_Statement", "TeamG7_Part3_Appendix") { cscript //nologo tools\report\docx2pdf.vbs "$Out\_source\$n.docx" "$Out\$n.pdf" }
python tools\report\update_workbook.py . $Workbook "$Out\G7_SE_Sem01_2627_Team_Workbook.xlsx" --evidence $ev --e2e "$ev\e2e" --paypal $PayPal
cscript //nologo tools\report\recalc.vbs "$Out\G7_SE_Sem01_2627_Team_Workbook.xlsx"

Step "8/8 Source zip"
$name = if ($Tag) { $Tag } else { $sha }
# application source only (the design assets of Parts 1 and 2 stay on GitHub); the tag is the official copy
git archive --format=zip --prefix="saigonbite-g7-$name/" -o "$Out\G7_PART3_SOURCE_$name.zip" HEAD SaigonBite.sln src tests .github README.md .gitignore .gitattributes docs/part3 tools
Write-Host ""; Write-Host "Done: $Out (commit $sha)" -ForegroundColor Green
Get-ChildItem $Out | Select-Object Name, Length | Format-Table -AutoSize

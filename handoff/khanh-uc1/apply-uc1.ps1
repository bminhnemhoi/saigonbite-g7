# Applies the UC1 commit series (owner 524H0055) one patch at a time and commits each one
# with YOUR git identity (git config user.name / user.email).
#
#   powershell -ExecutionPolicy Bypass -File handoff\khanh-uc1\apply-uc1.ps1 -Review
#
#   -Review     stop before every commit so you can read the change (git diff --cached, or VS Code Source Control)
#   -SkipTests  do not build and run the unit tests at the end
#   -Push       push to origin main when everything passed
param([switch]$Review, [switch]$SkipTests, [switch]$Push)
$ErrorActionPreference = "Stop"
$repo = (git rev-parse --show-toplevel).Trim()
Set-Location $repo

$name = (git config user.name); $email = (git config user.email)
Write-Host "Commits will be authored by: $name <$email>" -ForegroundColor Cyan
if (-not $name -or -not $email) { throw "Set your identity first: git config user.name ""Your Name""; git config user.email ""you@example.com""" }
if (git status --porcelain --untracked-files=no) { throw "The working tree has uncommitted changes. Commit or stash them first." }

$utf8 = New-Object System.Text.UTF8Encoding($false)
$patches = Get-ChildItem (Join-Path $PSScriptRoot "*.patch") | Sort-Object Name
foreach ($p in $patches) {
    $lines = [System.IO.File]::ReadAllLines($p.FullName, $utf8)
    $s = [Array]::FindIndex($lines, [Predicate[string]] { param($l) $l.StartsWith("Subject: ") })
    $subject = $lines[$s] -replace '^Subject: (\[PATCH[^\]]*\] )?', ''
    $i = $s + 1
    while ($i -lt $lines.Length -and $lines[$i].StartsWith(" ")) { $subject += $lines[$i]; $i++ }
    $body = New-Object System.Collections.Generic.List[string]
    $i++
    while ($i -lt $lines.Length -and $lines[$i] -ne "---") { $body.Add($lines[$i]); $i++ }

    Write-Host ""
    Write-Host "== $($p.Name)" -ForegroundColor Yellow
    Write-Host "   $subject"
    git apply --cached --whitespace=nowarn $p.FullName
    if ($LASTEXITCODE -ne 0) { throw "Could not apply $($p.Name). Nothing was committed for this patch." }
    git diff --cached --stat
    if ($Review) {
        Write-Host "Read the change now: 'git diff --cached' or VS Code > Source Control > Staged Changes."
        Write-Host "Press Enter to commit it, or Ctrl+C to stop here (git reset to unstage)."
        [void](Read-Host)
    }
    $msg = [System.IO.Path]::GetTempFileName()
    [System.IO.File]::WriteAllText($msg, ($subject + "`n`n" + ($body -join "`n")).Trim() + "`n", $utf8)
    git commit -q -F $msg
    Remove-Item $msg
}

# The patches were applied to the index; bring the working tree to the committed state.
git checkout -f HEAD -- .
Write-Host ""
Write-Host "Applied $($patches.Count) commits." -ForegroundColor Green
git log --oneline -n $patches.Count

if (-not $SkipTests) {
    dotnet build SaigonBite.sln -v q -nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    dotnet test tests\SaigonBite.Tests -v q --nologo
    if ($LASTEXITCODE -ne 0) { throw "Unit tests failed. Do not push; tell Minh." }
}
if ($Push) { git push origin HEAD:main }

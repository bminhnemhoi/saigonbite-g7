# Builds a deployable package of SaigonBite for Windows/IIS hosting (MonsterASP.NET, Somee, Azure App Service ...).
#
#   powershell -ExecutionPolicy Bypass -File tools\deploy\publish.ps1 `
#       -ConnectionString "Server=...;Database=...;User Id=...;Password=...;TrustServerCertificate=True;MultipleActiveResultSets=True" `
#       -PayPalClientId "..." -PayPalSecret "..."
#
# Output: publish\app\ (upload its content to the site's wwwroot) and publish\SaigonBite-publish.zip.
# The connection string and PayPal keys are written only into publish\app\web.config, never into Git.
param(
    [Parameter(Mandatory = $true)][string]$ConnectionString,
    [string]$PayPalClientId = "",
    [string]$PayPalSecret = ""
)
$ErrorActionPreference = "Stop"
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$out = Join-Path $repo "publish"
$app = Join-Path $out "app"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }

dotnet publish (Join-Path $repo "src\SaigonBite.Web") -c Release -o $app -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# ASP.NET Core Module reads environment variables from web.config.
$configPath = Join-Path $app "web.config"
[xml]$config = Get-Content $configPath
$aspNetCore = $config.SelectSingleNode("//aspNetCore")
$vars = $config.CreateElement("environmentVariables")
$settings = [ordered]@{
    "ASPNETCORE_ENVIRONMENT"       = "Production"
    "ConnectionStrings__SaigonBite" = $ConnectionString
    "PayPal__ClientId"             = $PayPalClientId
    "PayPal__Secret"               = $PayPalSecret
}
foreach ($key in $settings.Keys) {
    if ([string]::IsNullOrEmpty($settings[$key])) { continue }
    $v = $config.CreateElement("environmentVariable")
    $v.SetAttribute("name", $key)
    $v.SetAttribute("value", $settings[$key])
    [void]$vars.AppendChild($v)
}
[void]$aspNetCore.AppendChild($vars)
$config.Save($configPath)

Compress-Archive -Path (Join-Path $app "*") -DestinationPath (Join-Path $out "SaigonBite-publish.zip")
Write-Host "Package ready:"
Write-Host "  folder: $app"
Write-Host "  zip:    $(Join-Path $out 'SaigonBite-publish.zip')"
Write-Host "Upload the content of the folder (or the zip, then extract) to the site's wwwroot."
Write-Host "On first start the app creates the tables and loads the demo data (30-60 seconds)."

#Requires -Version 7.0
param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5047,
    [ValidatePattern('\A(?:localhost(?:\\[A-Za-z][A-Za-z0-9_]{0,15})?|\(localdb\)\\[A-Za-z][A-Za-z0-9_]{0,63})\z')]
    [string]$SqlServer = 'localhost',
    [switch]$PrepareOnly
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$project = Join-Path $PSScriptRoot 'src/MedicalJournal.Web'
$artifacts = Join-Path $PSScriptRoot '.cli/presentation-build'
$settings = @{
    ConnectionStrings__Journal = "Server=$SqlServer;Database=MedicalJournal_Presentation;Integrated Security=True;TrustServerCertificate=True"
    ASPNETCORE_ENVIRONMENT = 'Development'
    LocalPort = "$Port"
    NUGET_PACKAGES = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $PSScriptRoot '.cli/packages' }
    PreviewMode = 'true'
    Setup__Author__User = 'presentation-author'
    Setup__Editor__User = 'presentation-editor'
    Setup__Author__Password = $env:Setup__Author__Password
    Setup__Editor__Password = $env:Setup__Editor__Password
}

if ([string]::IsNullOrWhiteSpace($settings.Setup__Author__Password)) {
    $settings.Setup__Author__Password = Read-Host 'رمز نویسنده نمونه' -MaskInput
}
if ([string]::IsNullOrWhiteSpace($settings.Setup__Editor__Password)) {
    $settings.Setup__Editor__Password = Read-Host 'رمز سردبیر نمونه' -MaskInput
}

$previous = @{}
foreach ($key in $settings.Keys) {
    $previous[$key] = [Environment]::GetEnvironmentVariable($key)
    [Environment]::SetEnvironmentVariable($key, $settings[$key])
}

try {
    dotnet run --project $project --artifacts-path $artifacts --no-launch-profile -- --seed-presentation
    foreach ($key in 'Setup__Author__Password', 'Setup__Editor__Password') {
        [Environment]::SetEnvironmentVariable($key, $null)
        $settings.Remove($key)
    }

    if (!$PrepareOnly) {
        Write-Host "http://localhost:$Port"
        dotnet run --project $project --artifacts-path $artifacts --no-build --no-launch-profile
    }
} finally {
    foreach ($key in $previous.Keys) {
        [Environment]::SetEnvironmentVariable($key, $previous[$key])
    }
}

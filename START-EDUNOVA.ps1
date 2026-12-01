$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$secret = Read-Host 'Choose a local EduNova admin password' -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $env:EDUNOVA_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    if ([string]::IsNullOrWhiteSpace($env:EDUNOVA_PASSWORD)) { throw 'Password cannot be empty.' }
    Push-Location .\EduNova.Api
    try { dotnet run --project .\EduNova.Api.csproj --no-launch-profile --urls http://127.0.0.1:5501 } finally { Pop-Location }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    Remove-Item Env:EDUNOVA_PASSWORD -ErrorAction SilentlyContinue
}

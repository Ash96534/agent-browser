[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$root = Split-Path $PSScriptRoot -Parent
$output = Join-Path $root 'out/AgentBrowser.Api'

function Assert-LastExitCode([string]$step) {
    if ($LASTEXITCODE -ne 0) {
        Write-Error "$step failed with exit code $LASTEXITCODE"
        exit $LASTEXITCODE
    }
}

dotnet clean (Join-Path $root 'AgentBrowser.sln') -c $Configuration | Write-Verbose
Assert-LastExitCode 'dotnet clean'
dotnet restore (Join-Path $root 'src/AgentBrowser.Api/AgentBrowser.Api.csproj') --runtime linux-x64
Assert-LastExitCode 'dotnet restore'
dotnet publish (Join-Path $root 'src/AgentBrowser.Api/AgentBrowser.Api.csproj') `
    --configuration $Configuration `
    --runtime linux-x64 `
    --self-contained false `
    --output $output
Assert-LastExitCode 'dotnet publish'

Write-Output "Published to $output"

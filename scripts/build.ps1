param(
    [ValidateSet('Debug','Release')]
    [string]$Configuration = 'Release',
    [switch]$Restore,
    [switch]$Clean,
    [switch]$VerboseLog
)

$ErrorActionPreference = 'Stop'

function Invoke-Cmd([string]$cmd, [string[]]$argv) {
    if ($VerboseLog) {
        Write-Host "==> $cmd $($argv -join ' ')" -ForegroundColor Cyan
    }
    & $cmd @argv
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        throw "Command failed ($cmd): exit code $code"
    }
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
Set-Location $repoRoot

# 选择解决方案
$sln = Join-Path $repoRoot 'AutoSwitchKeyboard.sln'
if (!(Test-Path $sln)) {
    $slnCandidates = Get-ChildItem -Path $repoRoot -Filter *.sln | Select-Object -First 1
    if ($slnCandidates) { $sln = $slnCandidates.FullName }
}
if (!(Test-Path $sln)) { throw "未找到解决方案文件 (*.sln)" }

Write-Host "构建配置: $Configuration" -ForegroundColor Green
Write-Host "解决方案: $sln" -ForegroundColor Green

if ($Clean) { Invoke-Cmd 'dotnet' @('clean', $sln, '-c', $Configuration) }
if ($Restore) { Invoke-Cmd 'dotnet' @('restore', $sln) }

Invoke-Cmd 'dotnet' @('build', $sln, '-c', $Configuration, '-v', 'minimal')

Write-Host "构建完成: $Configuration" -ForegroundColor Green
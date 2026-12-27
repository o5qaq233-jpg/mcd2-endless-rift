param(
  [int]$Port = 4177,
  [string]$Scenario = "boss-last-hit",
  [switch]$NoBrowser
)
$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "[RiftLab] 启动独立试玩与三维积木编辑服务（不依赖二代游戏或存档）..."
Write-Host "[RiftLab] 入口地址: http://127.0.0.1:$Port/?scenario=$Scenario"
if (-not $NoBrowser) {
  Start-Process "http://127.0.0.1:$Port/?scenario=$Scenario"
}
node (Join-Path $dir "server.mjs") --port $Port

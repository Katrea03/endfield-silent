# 终末地静默启动器 · 安装脚本
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $root 'EndfieldSilent.exe'
if (-not (Test-Path $exe)) { Write-Host '错误：EndfieldSilent.exe 不在当前目录' -ForegroundColor Red; Read-Host '按回车退出'; exit 1 }

Write-Host '=== 1. 查找鹰角启动器 ===' -ForegroundColor Cyan
$roots = @()
$keys = @(
  'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
  'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
  'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'
)
foreach ($k in $keys) {
  Get-ItemProperty $k -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -match '鹰角|Hypergryph|Endfield|终末地' } | ForEach-Object {
    if ($_.InstallLocation -and (Test-Path $_.InstallLocation)) { $roots += $_.InstallLocation }
  }
}
$roots += @('C:\Program Files\Hypergryph','C:\Program Files (x86)\Hypergryph','D:\Hypergryph','E:\Hypergryph','F:\Hypergryph','G:\Hypergryph')
$roots = $roots | Select-Object -Unique | Where-Object { Test-Path $_ }

$game = $null
$games = $null
Write-Host '=== 2. 查找 Endfield.exe 和 Games.exe ===' -ForegroundColor Cyan
foreach ($r in $roots) {
  Write-Host ("扫描: " + $r)
  $g = Get-ChildItem -LiteralPath $r -Filter 'Endfield.exe' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($g) { $game = $g.FullName; break }
}
if ($game) {
  $launcherRoot = Split-Path (Split-Path (Split-Path $game) -Parent) -Parent
  $games = Get-ChildItem -LiteralPath $launcherRoot -Filter 'Games.exe' -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.Directory.Name -match '^\d+(\.\d+)+$' } | Sort-Object { [version]$_.Directory.Name } -Descending | Select-Object -First 1
  if (-not $games) { $games = Get-ChildItem -LiteralPath $launcherRoot -Filter 'Games.exe' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1 }
}
if (-not $game) {
  Write-Host '没自动找到游戏，请手动输入 Endfield.exe 的完整路径：' -ForegroundColor Yellow
  $game = Read-Host 'Endfield.exe 路径'
  if (-not (Test-Path $game)) { Write-Host '路径不存在，退出' -ForegroundColor Red; Read-Host '按回车退出'; exit 1 }
}
if (-not $games) {
  Write-Host '没自动找到官方启动器 Games.exe，请手动输入（一般在 Hypergryph Launcher 下的版本目录里）：' -ForegroundColor Yellow
  $games = Read-Host 'Games.exe 路径'
  if (-not (Test-Path $games)) { Write-Host '路径不存在，退出' -ForegroundColor Red; Read-Host '按回车退出'; exit 1 }
}
Write-Host ("游戏: " + $game)
Write-Host ("父进程: " + $games)

Write-Host '=== 3. 创建桌面快捷方式 ===' -ForegroundColor Cyan
$desktop = [Environment]::GetFolderPath('Desktop')
$lnk = Join-Path $desktop '终末地（静默启动）.lnk'
$args = '--game "' + $game + '" --parent "' + $games + '"'
$sh = New-Object -ComObject WScript.Shell
$s = $sh.CreateShortcut($lnk)
$s.TargetPath = $exe
$s.Arguments = $args
$s.WorkingDirectory = $root
$s.Description = '静默启动终末地（不显示官方启动器）'
$s.IconLocation = $exe + ',0'
$s.Save()
Write-Host ("已创建: " + $lnk) -ForegroundColor Green

Write-Host ''
Write-Host '=== 完成 ===' -ForegroundColor Green
Write-Host '双击桌面「终末地（静默启动）」→ UAC 点「是」→ 游戏直接进。'
Write-Host '如果弹出「Windows 已保护你的电脑」：右键「关SmartScreen检查.bat」以管理员身份运行一次。'
Read-Host '按回车退出'

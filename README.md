# 终末地静默启动器 · EndfieldSilent

> 不打开鹰角启动器，直接进入《明日方舟：终末地》。

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

**作者**：Katrea03（[@Katrea03](https://github.com/Katrea03)）& 汐音（Siyin）

---

## 这是什么

《终末地》启动时会检查「拉起它的父进程是不是官方启动器」，不是就拒绝启动。
这个工具的做法是：

1. 在后台以 **挂起 + 隐藏窗口** 的方式拉起一个官方签名的启动器进程（`Games.exe`）作为父进程
2. 用 `PROC_THREAD_ATTRIBUTE_PARENT_PROCESS` 让游戏以它为父进程启动
3. 游戏检查通过 → 直接进入登录界面，官方启动器界面全程不出现
4. 游戏退出后自动 `TerminateProcess` 清理挂起的父进程

它**不修改游戏文件、不注入 DLL、不联网、不收集任何数据**，只做上面这一件事。

## 功能

- ✅ 双击直接进游戏，跳过鹰角启动器界面
- ✅ 自动清理后台父进程，不留残留
- ✅ 单文件 exe，约 200KB，无安装程序
- ✅ 附带一键关闭 SmartScreen 检查的脚本（Win11 对管理员程序的拦截）
- ✅ 支持一键切换游戏路径（重新运行安装脚本即可）

## 系统要求

- Windows 10 / 11 x64
- 已安装 **鹰角启动器版** 的《终末地》（Steam 版未验证）
- 需要管理员权限（游戏反作弊要求，每次启动会弹 UAC）

## 快速开始

1. 去 [Releases](https://github.com/Katrea03/endfield-silent/releases) 下载最新的 `endfield-silent-v1.0.0.zip`
2. 解压到固定目录（比如 `D:\Tools\EndfieldSilent`）
3. 在解压出的文件夹里双击 `安装.bat`，脚本会自动查找游戏和启动器路径
4. 桌面出现「终末地（静默启动）」快捷方式，双击使用

详细说明见 [使用说明.md](docs/使用说明.md)。

## 自行构建

需要 Windows 自带的 .NET Framework 4.x（`csc.exe`），无需安装 SDK：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ ^
  /out:EndfieldSilent.exe /win32icon:assets\Endfield.ico ^
  /win32manifest:src\EndfieldSilent.manifest /codepage:65001 src\EndfieldSilent.cs
```

> 注意：重新编译后签名会失效，如需继续展示签名需要重新签名（证书见 assets/Siyin-Endfield.cer）。

## SmartScreen 说明

Windows 11 会对「要求管理员权限 + 无微软信誉」的程序弹「已保护你的电脑」。
自签名证书**不能**解除这个拦截（只能改变「发行者」显示），必须关闭本机的
「SmartScreen 应用检查」（见 `scripts/关SmartScreen检查.bat`），或每次点「仍要运行」。

## 免责声明

- 本项目为**非官方**工具，与鹰角网络及其关联公司、《明日方舟：终末地》官方无关
- 使用本工具可能被游戏反作弊系统识别，**在线账号存在被限制的风险**，请自行承担
- 游戏更新可能导致工具失效，请等待适配或使用官方启动器

## 开发与维护

- 源码：`src/EndfieldSilent.cs`（约 9KB）
- 日志：运行后生成 `run.log`，记录每一步
- 签名：使用自签名证书 `CN=Siyin Endfield Launcher`，证书在 `assets/Siyin-Endfield.cer`
- 维护约定：游戏/启动器大版本更新后重新运行安装脚本；重新编译 exe 后需要重新签名

## License

[MIT](LICENSE)
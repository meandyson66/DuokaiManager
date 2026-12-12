# 多开管理器

Windows 10/11 x64 中文多账号管理器（原 TelegramManager）。支持 **Telegram Desktop** 与 **微信 / Weixin** 多开：每个分组独立跟踪实例，可批量启动、定位窗口、正常关闭，并在重启后识别仍在运行的进程。

## 功能

- **Telegram**：共用已验证签名的官方客户端，使用 `-many -workdir` 独立工作目录。
- **微信多开**：自动识别 `WeChat.exe` / `Weixin.exe`（3.x / 4.x），通过拒绝访问单实例互斥体实现多开；登录仍在官方客户端内完成。
- 添加分组时可选择平台；高级设置中可分别绑定 Telegram 与微信路径。

## 安装

从 [GitHub Releases](https://github.com/meandyson66/TelegramManager/releases/latest) 下载：

- **安装包** `DuoKai-Setup-1.2.0-x64.exe`
- **便携包** `DuoKai-1.2.0-Portable-x64.exe`（免安装，直接运行）

安装包与便携包均已内嵌多开图标。管理器会自动检测已安装的官方 Telegram Desktop 与微信。若未找到 Telegram，点击「一键下载 Telegram」；微信请先安装官方客户端，或在「高级设置」中手动选择。Windows x64 安装包包含 .NET 运行时，尚未签名。

## 本地数据

配置和分组目录位于当前用户的 `%LOCALAPPDATA%\TelegramManager`。登录在官方客户端内完成。移除分组和卸载管理器均保留原始账号目录。Telegram 的官方客户端下载到独立的 `client` 目录。微信账号数据仍由官方客户端写入其默认目录（如文档下的 WeChat Files）。更新 Telegram 前会提示确认并正常退出运行中的受管 Telegram 实例。

![管理器运行截图](docs/P1-window.png)

## 构建

在 Windows 上安装 .NET 8 SDK，从仓库根目录运行：

```powershell
dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/publish
ISCC.exe installer/TelegramManager.iss
```

第二条命令使用 Inno Setup，将安装包输出到 `dist/installer`。测试项目使用实际 Telegram 客户端和临时分组目录。可选传入官方便携 ZIP 验证下载与更新逻辑，也可以使用 `--live` 测试官方在线下载。

## 微信多开说明

管理器在启动微信实例前，会预创建微信单实例互斥体并设置拒绝 Everyone 访问的 ACL（兼容 `_WeChat_App_Instance_Identity_Mutex_Name` 与 `XWeChat_App_Instance_Identity_Mutex_Name`）。不修改微信安装文件。互斥体句柄由管理器进程持有，请保持管理器运行以便继续新增多开实例。

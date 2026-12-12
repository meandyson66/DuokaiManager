# 多开管理器  支持无限多开，取决于你的电脑配置

Windows 10/11 x64 **Telegram Desktop + 微信** 多账号管理器。

一个界面同时管理 **TG** 与 **WX** 分组：批量启动、定位窗口、正常关闭，重启后仍可识别运行中的实例。

![管理器运行截图]<img width="717" height="458" alt="屏幕截图 2026-12-13 001454" src="https://github.com/user-attachments/assets/9967deae-f0ae-480c-be99-eafca1dd69c1" />


## 支持平台

| 平台 | 客户端 | 多开方式 |
| --- | --- | --- |
| **Telegram** | 官方 `Telegram.exe`（可自动下载） | `-many -workdir` 独立工作目录 |
| **微信** | 官方 `WeChat.exe` / `Weixin.exe`（3.x / 4.x） | 单实例互斥体 ACL，不修改安装文件 |

## 功能亮点

- **微信多开**：自动检测本机微信 / Weixin，添加分组时选择「微信」即可启动多实例；登录仍在官方客户端内完成
- **Telegram 多开**：共用已验证签名的官方客户端，每组独立数据目录
- **统一操作**：全部启动 / 全部关闭、单实例定位窗口、高级设置分别绑定 TG / 微信路径
- **列表标识**：TG 蓝色徽章、WX 绿色徽章，状态实时刷新

## 安装

从 [GitHub Releases](https://github.com/meandyson66/TelegramManager/releases/latest) 下载：

- **安装包** `DuoKai-Setup-1.2.0-x64.exe`
- **便携包** `DuoKai-1.2.0-Portable-x64.exe`（免安装，直接运行）

安装包与便携包均已内嵌多开图标，含 .NET 运行时，尚未签名。

管理器会自动检测已安装的 Telegram Desktop 与微信。若未找到 Telegram，可点「一键下载 Telegram」；微信请先安装官方客户端，或在「高级设置」中手动选择 `WeChat.exe` / `Weixin.exe`。

## 微信多开用法

1. 完全退出已打开的微信（含托盘）
2. 打开多开管理器，确认已识别微信客户端
3. 「添加账号」→ 平台选 **微信** → 保存
4. 点击「启动」；可继续添加多个微信分组实现多开
5. **保持管理器运行**（互斥体由管理器进程持有）

原理：启动前预创建 `_WeChat_App_Instance_Identity_Mutex_Name` / `XWeChat_App_Instance_Identity_Mutex_Name`，并设置拒绝 Everyone 访问的 ACL。不修改微信安装文件。微信账号数据仍写入官方默认目录（如文档下的 WeChat Files）。

## 本地数据

配置和分组目录位于 `%LOCALAPPDATA%\TelegramManager`。移除分组和卸载管理器均保留原始账号目录。Telegram 官方客户端下载到独立的 `client` 目录。更新 Telegram 前会提示确认并正常退出运行中的受管 Telegram 实例。

## 构建

在 Windows 上安装 .NET 8 SDK 与 [Inno Setup 6](https://jrsoftware.org/isinfo.php)，从仓库根目录运行：

```powershell
dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/publish
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer/TelegramManager.iss
```

安装包输出到 `dist/installer`，便携版可直接使用 `dist/publish/TelegramManager.exe`。

# 多开管理器

跨平台多账号工具：**Windows** 管理 Telegram Desktop + 微信多开，**Android** 提供微信系统双开（低封号路线）。

一个入口下载电脑版与手机版。

<img width="717" height="458" alt="多开管理器" src="https://github.com/user-attachments/assets/9967deae-f0ae-480c-be99-eafca1dd69c1" />

## 下载（推荐）

👉 **[Releases 最新版](https://github.com/meandyson66/TelegramManager/releases/latest)**

| 平台 | 文件 | 说明 |
| --- | --- | --- |
| **Windows** | `DuoKai-Setup-*-x64.exe` | 安装包（含 .NET 运行时） |
| **Windows** | `DuoKai-*-Portable-x64.exe` | 便携版，免安装 |
| **Android** | `DuoKai-*-debug.apk` | 可直接安装的安卓包 |

## 功能一览

### Windows（本仓库 `src/`）

- **Telegram**：官方客户端 + `-many -workdir` 独立目录，可批量启动/关闭/定位窗口
- **微信 / Weixin**：官方客户端多开（互斥体 ACL，不改安装文件）
- 分组列表区分 TG（蓝）/ WX（绿）

### Android（本仓库 `android/`）

- 系统 **工作资料** 分身 + 厂商双开引导（小米/华为/OPPO/vivo/三星等）
- 跑 **官方微信**，可商店更新；相对虚拟引擎分身更稳、封号风险更低
- 通常为「主微信 + 1 个分身」

安卓单独仓库仍保留备份：[DuoKai-Android](https://github.com/meandyson66/DuoKai-Android)（请以本仓库 Releases 为准下载）。

## Windows 用法摘要

1. 安装或运行便携版  
2. 自动检测 Telegram / 微信；必要时高级设置里手动选择  
3. 「添加账号」选平台 → 启动  
4. 微信多开前请先完全退出已打开的微信（含托盘），并保持管理器运行  

配置目录：`%LOCALAPPDATA%\TelegramManager`

## Android 用法摘要

1. 安装 APK  
2. 创建分身空间（工作资料），或按页面引导打开厂商「应用分身 / 双开」  
3. 在分身中使用官方微信登录第二账号  

详情见 [android/README.md](android/README.md)。

## 构建

### Windows

需 .NET 8 SDK 与 Inno Setup 6：

```powershell
dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/publish
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer/TelegramManager.iss
```

### Android

需 JDK 17 与 Android SDK，在 `android/` 目录：

```powershell
cd android
.\gradlew.bat assembleDebug
```

## 说明

- 安装包 / APK 尚未签名  
- 请使用官方客户端，勿改包；无法承诺永不封号  
- Windows 微信多开能力取决于本机配置；Android 系统双开通常为双开而非无限多开  

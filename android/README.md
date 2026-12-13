# 安卓版 · 微信系统双开

源码位于本目录。安装包请到主仓库 [Releases](https://github.com/meandyson66/TelegramManager/releases/latest) 下载 `DuoKai-*-debug.apk`。

## 路线

系统工作资料 / 厂商双开，官方微信，可更新；不做虚拟引擎分身。多数机型为「主微信 + 1 个分身」。

## 构建

```powershell
$env:JAVA_HOME = "C:\Program Files\Microsoft\jdk-17.0.21.103-hotspot"
$env:ANDROID_HOME = "C:\Users\meand\Android\Sdk"
.\gradlew.bat assembleDebug
```

[Setup]
AppId=TelegramManager.Desktop
AppName=多开管理器
AppVersion=1.2.0
AppVerName=多开管理器 1.2.0
DefaultDirName={localappdata}\Programs\TelegramManager
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
WizardStyle=modern
OutputDir=..\dist\installer
OutputBaseFilename=DuoKai-Setup-1.2.0-x64
SetupIconFile=..\src\Assets\TelegramManager.ico
UninstallDisplayIcon={app}\TelegramManager.exe
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=no
RestartApplications=no
SetupMutex=DuoKaiManagerSetup

[Languages]
Name: "zhcn"; MessagesFile: "Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; Flags: checkedonce

[Files]
Source: "..\dist\publish\TelegramManager.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\多开管理器"; Filename: "{app}\TelegramManager.exe"
Name: "{userdesktop}\多开管理器"; Filename: "{app}\TelegramManager.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TelegramManager.exe"; Description: "启动多开管理器"; Flags: postinstall nowait skipifsilent

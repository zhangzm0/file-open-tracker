#define MyAppName "文件打开记录"
#define MyAppVersion "1.0.1"
#define MyAppExe "文件打开记录.exe"

[Setup]
AppId={{6F1C2A54-33B7-4D2E-9A11-5C8E7D0F2B31}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=zhangzm0
DefaultDirName={sd}\工具\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=dist
OutputBaseFilename=文件打开记录_安装程序_v{#MyAppVersion}
SetupIconFile=app.ico
UninstallDisplayIcon={app}\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=no
AllowNoIcons=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
SetupAppTitle=安装程序
SetupWindowTitle=安装 - %1
WelcomeLabel1=欢迎使用 [name] 安装向导
WelcomeLabel2=现在将在这台电脑上安装 [name/ver]。%n%n安装后程序会在托盘常驻，自动记录文件访问与 U 盘接入。
WizardSelectDir=选择安装位置
SelectDirDesc=要安装 [name] 到哪里？
SelectDirLabel3=安装程序将把 [name] 安装到以下文件夹。
WizardSelectTasks=选择附加任务
SelectTasksDesc=还需要执行哪些附加任务？
SelectTasksLabel2=安装 [name] 时，请选择要执行的附加任务，然后单击“下一步”。
WizardReady=准备安装
ReadyLabel1=安装程序已准备好，即将开始安装 [name]。
ReadyLabel2a=单击“安装”开始安装，或单击“上一步”检查并更改设置。
WizardInstalling=正在安装
InstallingLabel=正在安装 [name]，请稍候……
WizardFinished=正在完成 [name] 安装
FinishedHeadingLabel=正在完成 [name] 安装
FinishedLabel=安装完成。程序已加入开机启动，会在托盘静默运行。
ButtonBack=< 上一步(&B)
ButtonNext=下一步(&N) >
ButtonInstall=安装(&I)
ButtonCancel=取消
ButtonFinish=完成(&F)
ButtonBrowse=浏览(&R)…
ExitSetupTitle=退出安装
ExitSetupMessage=安装尚未完成，现在退出将不会安装 [name]。%n%n确定要退出吗？
ConfirmUninstall=确定要完全删除 %1 及其全部组件吗？
UninstalledAll=%1 已成功卸载。

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务："

[Files]
Source: "{#MyAppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "使用说明.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "app.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\文件打开记录"; Filename: "{app}\{#MyAppExe}"; IconFilename: "{app}\app.ico"
Name: "{userprograms}\文件打开记录（只读查看）"; Filename: "{app}\{#MyAppExe}"; Parameters: "--viewer"; IconFilename: "{app}\app.ico"
Name: "{userdesktop}\文件打开记录"; Filename: "{app}\{#MyAppExe}"; IconFilename: "{app}\app.ico"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "FileOpenTracker"; ValueData: """{app}\{#MyAppExe}"" --tray"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#MyAppExe}"; Parameters: "--install"; Description: "立即启动（托盘静默记录）"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM ""{#MyAppExe}"""; Flags: runhidden skipifdoesntexist

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\FileOpenTracker"

[Code]
var
  KillResult: Integer;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM "{#MyAppExe}"', '', SW_HIDE, ewWaitUntilTerminated, KillResult);
end;

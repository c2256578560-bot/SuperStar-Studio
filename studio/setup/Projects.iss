[Setup]
AppId=SuperStarStudioCommunity
AppName=SuperStar Studio
AppVersion=1.4.2
AppVerName=SuperStar Studio 社区版
DefaultDirName={localappdata}\Programs\SuperStar Studio Community
DefaultGroupName=SuperStar Studio 社区版
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableWelcomePage=yes
DisableFinishedPage=yes
DisableReadyMemo=yes
PrivilegesRequired=lowest
MinVersion=10.0.19041
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\release
OutputBaseFilename=SuperStar-Studio-1.4.2-win-x64
Compression=lzma2/fast
WizardStyle=modern
SetupIconFile=..\..\orbit.ico
UninstallDisplayIcon={app}\SuperStar Studio.exe
UninstallDisplayName=SuperStar Studio 社区版
CloseApplications=yes
RestartApplications=no
ExtraDiskSpaceRequired=240000000
[Messages]
SetupWindowTitle=%1 安装程序
ButtonInstall=一键安装(&I)
ButtonCancel=取消
ButtonFinish=完成
ButtonYes=是
ButtonNo=否
ButtonOK=确定
WizardReady=安装 SuperStar Studio 社区版
ReadyLabel1=学习通  ·  WE Learn  ·  智慧树%n%n首次使用本地 AI 填答时将自动下载约 1.12 GB 模型，可取消并续传。已有缓存可直接复用。%n%n缺少 WebView2 时会联网安装微软运行时。内含未签名的第三方 Auto_WeLearn.exe，仅在手动启动该插件时运行。
ReadyLabel2a=点击「一键安装」继续。
ReadyLabel2b=点击「一键安装」继续。
PreparingDesc=正在检查运行环境…
WizardPreparing=检查运行环境
WizardInstalling=正在安装
InstallingLabel=正在安装 [name]，请稍候。
StatusCreateDirs=正在创建目录…
StatusExtractFiles=正在安装主程序和插件…
StatusCreateIcons=正在创建快捷方式…
StatusCreateRegistryEntries=正在写入安装记录…
StatusSavingUninstall=正在保存卸载信息…
StatusRunProgram=正在启动应用…
UninstallAppFullTitle=卸载 %1
ConfirmUninstall=确定卸载 %1 吗？%n本地登录状态、插件数据和模型缓存会保留。
UninstalledAll=%1 已卸载。
[Files]
Source: "WeLearn.Helper.exe"; DestDir: "{app}\plugins\Auto_WeLearn"; Flags: ignoreversion
Source: "..\..\notices\*"; DestDir: "{app}\notices"; Flags: ignoreversion recursesubdirs
Source: "..\projects\SuperStar Studio.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\projects\ModelStore.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\projects\ProjectHost.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\projects\studio_console.py"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\projects\studio_desk.py"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\projects\studio-java.args"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\projects\studio-schema.sql"; DestDir: "{app}"; Flags: ignoreversion
Source: "MicrosoftEdgeWebview2Setup.exe"; Flags: dontcopy
[Icons]
Name: "{userdesktop}\SuperStar Studio 社区版"; Filename: "{app}\SuperStar Studio.exe"; WorkingDir: "{app}"
Name: "{group}\SuperStar Studio"; Filename: "{app}\SuperStar Studio.exe"; WorkingDir: "{app}"
[Run]
Filename: "{app}\SuperStar Studio.exe"; WorkingDir: "{app}"; Flags: nowait skipifsilent
[Code]
function HasRuntime: Boolean;
var v: String;
begin
 Result := (RegQueryStringValue(HKLM32, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', v) or
 RegQueryStringValue(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', v)) and (v <> '') and (v <> '0.0.0.0');
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
var code: Integer;
begin
 Result := '';
 if not HasRuntime then begin
  ExtractTemporaryFile('MicrosoftEdgeWebview2Setup.exe');
  if not Exec(ExpandConstant('{tmp}\MicrosoftEdgeWebview2Setup.exe'), '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, code) or not HasRuntime then
   Result := '未能安装 Microsoft Edge WebView2。请联网后重试。';
 end;
end;

; Built by package.ps1. Installs for the current user, without administrator rights. .NET is inside.
; LockBlock.exe, its line in Run and its data folder keep the old name: version 1 is replaced by them.
[Setup]
AppId={{B7D9F0A4-52C6-4E1B-8C35-2F64A91D7E08}
AppName={cm:Name}
AppVersion={#Version}
AppVerName={cm:Name} {#Version}
AppPublisher=IavnFGV
VersionInfoDescription=Busy Physalis – keeps the screen on
DefaultDirName={localappdata}\Programs\BusyPhysalis
DisableDirPage=no
DisableProgramGroupPage=yes
DefaultGroupName={cm:Name}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputBaseFilename=BusyPhysalis-{#Version}-win-x64-setup
#ifdef Trial
Compression=lzma2/fast
#else
Compression=lzma2/max
#endif
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\LockBlock\app.ico
UninstallDisplayIcon={app}\app\LockBlock.exe
UninstallDisplayName={cm:Title}
SetupLogging=yes
; Windows' own "close the applications" would also offer to close an editor or a browser.
CloseApplications=no
RestartApplications=no

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
; The name together with what it does: the same words as Title.
ru.SetupWindowTitle=Физалис – не даёт экрану погаснуть
en.SetupWindowTitle=Busy Physalis – keeps the screen on

[CustomMessages]
ru.Name=Физалис
en.Name=Busy Physalis
ru.Title=Физалис – не даёт экрану погаснуть
en.Title=Busy Physalis – keeps the screen on
ru.Autostart=Запускать Физалис вместе с Windows
en.Autostart=Start Busy Physalis with Windows
ru.Show=Открыть Физалис
en.Show=Open Busy Physalis
ru.CannotTell=Не удалось проверить, запущен ли Физалис. Закройте его и повторите.
en.CannotTell=Could not find out whether Busy Physalis is running. Close it and try again.
ru.StillRuns=Физалис ещё работает. Закройте его и повторите. Файлы не изменены.
en.StillRuns=Busy Physalis is still running. Close it and try again. No files were changed.
ru.RunsNow=Сейчас работает:
en.RunsNow=Running now:
ru.CloseIt=Закрыть и продолжить?
en.CloseIt=Close and continue?
ru.Source=В этой папке лежит исходный код. Выберите другую.
en.Source=This folder holds the source code. Choose another one.

[Tasks]
; An old LockBlock that starts with Windows is taken over by the program itself.
; Asked once. Later it is changed in the settings of the program, and an update must not undo that.
Name: "autostart"; Description: "{cm:Autostart}"; Check: FirstTime and not OldCopy

[InstallDelete]
; Files that the new version no longer has, such as the key for feedback, must not stay.
Type: filesandordirs; Name: "{app}\app"

[Files]
Source: "processes.ps1"; Flags: dontcopy
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{cm:Name}"; Filename: "{app}\app\LockBlock.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "LockBlock"; ValueData: """{app}\app\LockBlock.exe"""; Tasks: autostart

[Run]
Filename: "{app}\app\LockBlock.exe"; Description: "{cm:Show}"; Flags: postinstall nowait skipifsilent
Filename: "{app}\app\LockBlock.exe"; Parameters: "{code:RelaunchArguments}"; Flags: nowait runascurrentuser; Check: Relaunch

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

function FirstTime: Boolean;
begin
  Result := not RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B7D9F0A4-52C6-4E1B-8C35-2F64A91D7E08}_is1');
end;

function OldCopy: Boolean;
begin
  Result := RegValueExists(HKCU, RunKey, 'LockBlock');
end;

function Relaunch: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:RELAUNCH|0}') = '1');
end;

function RelaunchArguments(Param: String): String;
begin
  Result := '--updated';
  if ExpandConstant('{param:DEMO|0}') = '1' then Result := Result + ' --demo';
end;

{ ---------------------------------------------------------------- the running program }
function Processes(Script, Arguments: String; var Code: Integer): Boolean;
begin
  Result := Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + Script + '" -Root "' + ExpandConstant('{app}') +
    '" -Snapshot "' + ExpandConstant('{tmp}\running.txt') + '"' + Arguments, '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

{ Empty when nothing from the folder is running any more, otherwise the reason to stop. }
function Free(Script: String; Silent: Boolean): String;
var
  Code: Integer;
  Names: AnsiString;
begin
  Result := '';
  if not DirExists(ExpandConstant('{app}')) then exit;
  Result := CustomMessage('CannotTell');
  if not Processes(Script, '', Code) then exit;
  if Code = 0 then begin
    Result := '';
    exit;
  end;
  if Code <> 64 then exit;
  Result := CustomMessage('StillRuns');
  LoadStringFromFile(ExpandConstant('{tmp}\running.txt.names'), Names);
  Log('Running: ' + String(Names));
  if Silent then exit; { Nobody was asked, so nothing may be stopped. }
  if MsgBox(CustomMessage('RunsNow') + #13#10#13#10 + String(Names) + #13#10 + CustomMessage('CloseIt'),
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then exit;
  if Processes(Script, ' -Stop', Code) and (Code = 0) then Result := '';
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if DirExists(ExpandConstant('{app}\.git')) then begin
    Result := CustomMessage('Source');
    exit;
  end;
  { The new script, also when an older version is being replaced. }
  ExtractTemporaryFile('processes.ps1');
  Result := Free(ExpandConstant('{tmp}\processes.ps1'), WizardSilent);
end;

function InitializeUninstall(): Boolean;
var
  Reason: String;
begin
  Reason := Free(ExpandConstant('{app}\installer\processes.ps1'), UninstallSilent);
  Result := Reason = '';
  if not Result and not UninstallSilent then MsgBox(Reason, mbError, MB_OK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Command: String;
begin
  if Step <> usUninstall then exit;
  { Another copy of the program may have its own line there. }
  if RegQueryStringValue(HKCU, RunKey, 'LockBlock', Command) and
    (CompareText(Command, '"' + ExpandConstant('{app}\app\LockBlock.exe') + '"') = 0) then
    RegDeleteValue(HKCU, RunKey, 'LockBlock');
end;

#include "..\busy-garden\installer\progress.iss"

; Inno Setup script for the Audora installer. Build it with scripts/package.sh.
#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts"
#endif
; Windows file properties want four numbers
#define VersionInfoNumber AppVersion + ".0"

[Setup]
AppId={{8E3C1D5A-6B1F-4C7E-9F0A-2D6A5C1B7E41}
AppName=Audora
AppVersion={#AppVersion}
AppVerName=Audora {#AppVersion}
AppPublisher=Audora
AppPublisherURL=https://github.com/abinaze/Audora
AppSupportURL=https://github.com/abinaze/Audora/issues
AppUpdatesURL=https://github.com/abinaze/Audora/releases
VersionInfoVersion={#VersionInfoNumber}
VersionInfoCompany=Audora
VersionInfoDescription=Audora setup
VersionInfoProductName=Audora
VersionInfoCopyright=Copyright (c) 2026 abinaze
MinVersion=10.0.17763
DefaultDirName={autopf}\Audora
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=Audora-Setup
SetupIconFile=..\assets\icons\audora.ico
UninstallDisplayIcon={app}\Audora.exe
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
; Audora keeps running in the tray when its window is closed, so Setup asks it to quit itself (see [Code]).
CloseApplications=no
RestartApplications=no
#if Ver >= EncodeVer(6,6,0)
WizardStyle=modern dynamic
#else
WizardStyle=modern
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel2=This installs [name/ver] on your computer.%n%nAudora starts off. It changes nothing in Windows audio until you switch it on.

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startup"; Description: "Start Audora with Windows (opens quietly in the tray)"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Audora"; Filename: "{app}\Audora.exe"
Name: "{autodesktop}\Audora"; Filename: "{app}\Audora.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Audora"; ValueData: """{app}\Audora.exe"" --minimized"; Tasks: startup

[Run]
Filename: "{app}\Audora.exe"; Description: "Open Audora"; Flags: nowait postinstall skipifsilent
Filename: "{app}\THIRD-PARTY-NOTICES.txt"; Description: "Read the third-party software notices"; Flags: shellexec postinstall skipifsilent unchecked

[Code]
function OpenEventW(DesiredAccess: LongWord; InheritHandle: Integer; Name: String): LongWord;
  external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(hEvent: LongWord): Integer;
  external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(hObject: LongWord): Integer;
  external 'CloseHandle@kernel32.dll stdcall';

function AudoraIsRunning(): Boolean;
begin
  Result := CheckForMutexes('Local\Audora.SingleInstance');
end;

// Asks the running Audora to quit the normal way, which gives back the Windows mute and the microphone.
procedure AskAudoraToQuit();
var
  Handle: LongWord;
begin
  Handle := OpenEventW($0002, 0, 'Local\Audora.Quit');
  if Handle <> 0 then
  begin
    SetEvent(Handle);
    CloseHandle(Handle);
  end;
end;

procedure StopRunningAudora();
var
  ResultCode, Waited: Integer;
begin
  if AudoraIsRunning() then
  begin
    AskAudoraToQuit();
    Waited := 0;
    while AudoraIsRunning() and (Waited < 8000) do
    begin
      Sleep(250);
      Waited := Waited + 250;
    end;
  end;

  // Only what is still running now (an older version, or a stuck copy) is ended by force, and the helper with it.
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/im Audora.exe /f', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/im AudoraGuard.exe /f', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopRunningAudora();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  StopRunningAudora();
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Audora');
    if not UninstallSilent then
    begin
      if MsgBox('Also delete your Audora settings, saved devices and log file?' + #13#10#13#10 + 'Choose No to keep them if you install Audora again.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(ExpandConstant('{localappdata}\Audora'), True, True, True);
    end;
  end;
end;

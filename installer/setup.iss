; Windows11-Soundbar Changer -- Installer
;
; Bewusst kurz gehalten: keine Willkommensseite, kein Ordner-Dialog, keine
; Startmenue-Frage. Wer den Installer startet, sieht genau eine Seite mit
; Haekchen (Autostart, Verknuepfung), klickt auf Installieren und ist fertig.
;
; Installiert wird ins Benutzerprofil -- deshalb ist keine
; Administrator-Anmeldung noetig. Fehlt die .NET-Laufzeit, holt der
; Installer sie selbst nach.

#define AppName        "Windows11-Soundbar Changer"
#define AppShortName   "Windows11SoundbarChanger"
#define AppVersion     "1.0.0"
#define AppPublisher   "glappa.de"
#define AppUrl         "https://github.com/glappa/Windows11-Soundbar-Changer"
#define AppExe         "Windows11SoundbarChanger.exe"

[Setup]
AppId={{8F3C6A21-9D4E-4B77-9C0E-6A2E5D71B4A9}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}
AppUpdatesURL={#AppUrl}/releases
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\dist
OutputBaseFilename=Windows11-Soundbar-Changer-Setup
SetupIconFile=..\icon.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableWelcomePage=yes
DisableDirPage=yes
DisableProgramGroupPage=yes
ShowLanguageDialog=no
DisableReadyPage=no
AllowNoIcons=yes

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
de.AutostartTask=Mit Windows starten (empfohlen)
de.DesktopTask=Verkn&upfung auf dem Desktop anlegen
de.RuntimeTitle=.NET wird nachgeholt
de.RuntimeText=Die noetige .NET-Laufzeit fehlt und wird jetzt von Microsoft geladen. Das dauert einen Moment.
de.RuntimeFailed=Die .NET-8-Laufzeit liess sich nicht einrichten. Bitte einmal von Hand installieren (aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe) oder die tragbare Fassung aus den Releases verwenden.
de.LaunchAfter=%1 jetzt starten
en.AutostartTask=Start with Windows (recommended)
en.DesktopTask=Create a &desktop shortcut
en.RuntimeTitle=Getting .NET
en.RuntimeText=The required .NET runtime is missing and is being downloaded from Microsoft. This takes a moment.
en.RuntimeFailed=The .NET 8 runtime could not be set up. Please install it manually (aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe) or use the portable build from the releases page.
en.LaunchAfter=Start %1 now

[Tasks]
Name: "autostart"; Description: "{cm:AutostartTask}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "desktopicon"; Description: "{cm:DesktopTask}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\dist\app\{#AppExe}";      DestDir: "{app}";        Flags: ignoreversion
Source: "..\dist\app\themes\*.json";  DestDir: "{app}\themes"; Flags: ignoreversion
Source: "..\dist\app\lang\*.json";    DestDir: "{app}\lang";   Flags: ignoreversion
Source: "..\dist\app\settings.json";  DestDir: "{app}";        Flags: onlyifdoesntexist
Source: "..\icon.ico";                DestDir: "{app}";        Flags: ignoreversion
Source: "..\README.md";               DestDir: "{app}";        Flags: ignoreversion
Source: "..\THEMES.md";               DestDir: "{app}";        Flags: ignoreversion
Source: "..\LANGUAGES.md";            DestDir: "{app}";        Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}";       Filename: "{app}\{#AppExe}"; IconFilename: "{app}\icon.ico"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\icon.ico"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; \
    ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"""; \
    Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Parameters: "--themes"; \
    Description: "{cm:LaunchAfter,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
const
  RuntimeUrl = 'https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe';

{ Laeuft eine Fassung von .NET Desktop, die alt genug ist? Das Programm ist
  fuer .NET 8 gebaut und darf auch auf neuere Hauptversionen weiterrollen. }
function RuntimeOk(): Boolean;
var
  FindRec: TFindRec;
  Base, Name: String;
  Dot, Major: Integer;
begin
  Result := False;
  Base := ExpandConstant('{commonpf64}') + '\dotnet\shared\Microsoft.WindowsDesktop.App';
  if not DirExists(Base) then
    Exit;
  if FindFirst(Base + '\*', FindRec) then
  try
    repeat
      Name := FindRec.Name;
      if (Name <> '.') and (Name <> '..') then
      begin
        Dot := Pos('.', Name);
        if Dot > 1 then
        begin
          Major := StrToIntDef(Copy(Name, 1, Dot - 1), 0);
          if Major >= 8 then
            Result := True;
        end;
      end;
    until Result or not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

{ Eine laufende Fassung haelt die EXE fest -- vor dem Kopieren beenden. }
procedure StopApp();
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/im {#AppExe} /f', '',
       SW_HIDE, ewWaitUntilTerminated, Code);
end;

function OnDownloadProgress(const Url, FileName: String; const Progress, ProgressMax: Int64): Boolean;
begin
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := '';
  StopApp();
  if RuntimeOk() then
    Exit;

  WizardForm.PreparingLabel.Caption := CustomMessage('RuntimeText');
  try
    DownloadTemporaryFile(RuntimeUrl, 'windowsdesktop-runtime.exe', '', @OnDownloadProgress);
  except
    Result := CustomMessage('RuntimeFailed');
    Exit;
  end;

  if not Exec(ExpandConstant('{tmp}\windowsdesktop-runtime.exe'),
              '/install /quiet /norestart', '', SW_SHOWNORMAL, ewWaitUntilTerminated, Code) then
  begin
    Result := CustomMessage('RuntimeFailed');
    Exit;
  end;

  if Code = 3010 then
    NeedsRestart := True
  else if (Code <> 0) and (Code <> 1638) then
    Result := CustomMessage('RuntimeFailed');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  { Wer das Haekchen beim erneuten Installieren wegnimmt, will keinen
    Autostart mehr -- der alte Eintrag muss dann weg. }
  if (CurStep = ssPostInstall) and not WizardIsTaskSelected('autostart') then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
end;

function InitializeUninstall(): Boolean;
begin
  StopApp();
  Result := True;
end;

#define MyAppName "Bunny!"
#define MyAppVersion "2025.1.1.0"
#define MyAppPublisher "Chloe"
#define MyAppURL "https://cutebunny.io/"
#define MyAppExeName "Bunny.exe"
#define MyAppIcon "bunny-icon.ico"

[Setup]
AppId={{0092D568-1871-49FA-B404-1AC922983EE7}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
VersionInfoVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
UsePreviousAppDir=no
DefaultDirName=C:\ProgramData\Bunny
DisableDirPage=no
DisableProgramGroupPage=yes
OutputBaseFilename=Setup Bunny {#MyAppVersion}
SetupIconFile={#MyAppIcon}
Compression=lzma
SolidCompression=yes
UninstallDisplayIcon={app}\{#MyAppExeName}

[Registry]
; Context menu entry for files (excluding directories)
Root: HKCR; Subkey: "*\shell\Upload to Bunny (Public)"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletekey
Root: HKCR; Subkey: "*\shell\Upload to Bunny (Public)\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" ""--upload-public"" ""%1"""; Flags: uninsdeletekey

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "bin\Release\net8.0-windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; NOTE: Don't use "Flags: ignoreversion" on any shared system files

[Icons]
Name: "{commonprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
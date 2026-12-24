#ifndef AppVersion
  #define AppVersion "2.0.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\publish\win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

[Setup]
AppId={{7E8C3B94-4C62-4F5B-9A2E-1B581D742001}
AppName=KeyTranslate
AppVersion={#AppVersion}
AppVerName=KeyTranslate {#AppVersion}
AppPublisher=Lir581
AppPublisherURL=https://github.com/Lir581/KeyTranslate
AppSupportURL=https://github.com/Lir581/KeyTranslate/issues
AppUpdatesURL=https://github.com/Lir581/KeyTranslate/releases
AppMutex=Local\KeyTranslate.SingleInstance.v2
DefaultDirName={autopf}\KeyTranslate
DefaultGroupName=KeyTranslate
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE.md
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=KeyTranslate-Setup-win-x64
SetupIconFile=..\src\KeyTranslate.App\Assets\KeyTranslate.ico
UninstallDisplayIcon={app}\KeyTranslate.exe
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=force

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\KeyTranslate"; Filename: "{app}\KeyTranslate.exe"
Name: "{autodesktop}\KeyTranslate"; Filename: "{app}\KeyTranslate.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\KeyTranslate.exe"; Description: "{cm:LaunchProgram,KeyTranslate}"; Flags: nowait postinstall skipifsilent

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "KeyTranslate"; Flags: uninsdeletevalue

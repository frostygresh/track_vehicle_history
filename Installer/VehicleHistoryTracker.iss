; Inno Setup 6 script for Vehicle History Tracker
; Displays the GNU General Public License v3.0 and requires explicit user acceptance before installing.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\Track Vehicle History\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\publish"
#endif

#ifndef PlatformArch
  #define PlatformArch "x64"
#endif

#if PlatformArch == "arm64"
  #define ArchSetting "arm64"
#elif PlatformArch == "x86"
  #define ArchSetting "x86compatible"
#else
  #define ArchSetting "x64compatible"
#endif

#define AppName "Vehicle History Tracker"
#define AppPublisher "Brian Frost"
#define AppURL "https://github.com/frostygresh/track_vehicle_history"
#define AppExeName "Track Vehicle History.exe"

[Setup]
AppId={{AD7CA629-4328-43C9-825C-724800A8BFD0}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
AppUpdatesURL={#AppURL}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
AllowNoIcons=yes
; Mandatory GNU GPL v3.0 license agreement step — Next stays disabled until "I accept the agreement" is selected.
LicenseFile=..\LICENSE
OutputDir=Output
OutputBaseFilename=VehicleHistoryTracker-Setup-{#AppVersion}-{#PlatformArch}
SetupIconFile=..\Track Vehicle History\Assets\AppIcon.ico
UninstallDisplayIcon={app}\{#AppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed={#ArchSetting}
#if PlatformArch != "x86"
ArchitecturesInstallIn64BitMode={#ArchSetting}
#endif
MinVersion=10.0.17763

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\GNU GPL v3.0 License"; Filename: "{app}\LICENSE.txt"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[InstallDelete]
; Clean up legacy misspelled binaries if upgrading over v1.0.0 / v1.0.1
Type: files; Name: "{app}\Track Vechicle History.*"

[UninstallDelete]
Type: files; Name: "{app}\license-accepted.txt"

[Code]
// Record that the user accepted the GNU GPL v3.0 license during Setup so the app
// does not prompt a second time on first launch.
procedure CurStepChanged(CurStep: TSetupStep);
var
  MarkerPath: string;
begin
  if CurStep = ssPostInstall then
  begin
    MarkerPath := ExpandConstant('{app}\license-accepted.txt');
    SaveStringToFile(
      MarkerPath,
      'GNU General Public License v3.0 accepted during Vehicle History Tracker installation.' + #13#10,
      False);
  end;
end;


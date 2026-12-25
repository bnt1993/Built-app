[Setup]
AppId={{E764860A-B1D3-4DC5-8058-A40B8B8C8FB6}
AppName=KhoScan
AppVersion=1.0.0
AppPublisher=KhoScan
DefaultDirName={localappdata}\Programs\KhoScan
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\KhoScan.exe
SetupIconFile=KhoScan.ico
WizardStyle=modern
OutputDir=dist
OutputBaseFilename=KhoScan-Setup
Compression=lzma2
SolidCompression=yes
DisableProgramGroupPage=yes
MinVersion=10.0
VersionInfoVersion=1.0.0.0
CloseApplications=no

[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "KhoScan.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "KhoScan.html"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\KhoScan"; Filename: "{app}\KhoScan.exe"
Name: "{userdesktop}\KhoScan"; Filename: "{app}\KhoScan.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\KhoScan.exe"; Description: "{cm:LaunchProgram,KhoScan}"; Flags: nowait postinstall skipifsilent

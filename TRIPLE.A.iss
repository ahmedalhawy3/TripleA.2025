[Setup]
AppName=TRIPLE.A
AppVersion=1.0.0
AppPublisher=TRIPLE.A
DefaultDirName={autopf}\TRIPLE.A
DefaultGroupName=TRIPLE.A
OutputBaseFilename=TRIPLE.A_Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog
WizardStyle=modern
UninstallDisplayIcon={app}\TRIPLE.A.exe
DisableDirPage=no
DisableProgramGroupPage=no
DisableFinishedPage=no
CreateAppDir=yes
UsePreviousAppDir=yes
OutputDir=installer
AllowNoIcons=yes
LicenseFile=
InfoBeforeFile=
InfoAfterFile=

[Languages]
Name: "Arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop icon"; GroupDescription: "Additional icons:"; Flags: unchecked

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.db,*.key"

[Icons]
Name: "{group}\TRIPLE.A"; Filename: "{app}\TRIPLE.A.exe"; WorkingDir: "{app}"; IconFilename: "{app}\TRIPLE.A.exe"
Name: "{autodesktop}\TRIPLE.A"; Filename: "{app}\TRIPLE.A.exe"; WorkingDir: "{app}"; Tasks: desktopicon; IconFilename: "{app}\TRIPLE.A.exe"

[Run]
Filename: "{app}\TRIPLE.A.exe"; Description: "Launch TRIPLE.A"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
end;

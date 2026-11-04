[Setup]
AppName=TRIPLE.A
AppVersion=2.6.0
DefaultDirName={pf}\TRIPLE.A
DefaultGroupName=TRIPLE.A
OutputBaseFilename=TRIPLE.A_Setup_V2.6
Compression=lzma
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\TRIPLE.A.exe

[Files]
Source: "publish_v2.6\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userdesktop}\TRIPLE.A"; Filename: "{app}\TRIPLE.A.exe"
Name: "{group}\TRIPLE.A"; Filename: "{app}\TRIPLE.A.exe"

[Run]
Filename: "{app}\TRIPLE.A.exe"; Description: "تشغيل TRIPLE.A"; Flags: nowait postinstall skipifsilent

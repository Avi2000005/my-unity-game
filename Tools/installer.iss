[Setup]
AppName=Echoes of the Forgotten Painter
AppVersion=1.0
AppPublisher=Echoes Studio
DefaultDirName={autopf}\Echoes of the Forgotten Painter
DefaultGroupName=Echoes of the Forgotten Painter
OutputDir=C:\Users\chate\Documents
OutputBaseFilename=Echoes_of_Forgotten_Painter_Setup
Compression=lzma2/fast
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
DisableDirPage=no
WizardStyle=modern

[Files]
Source: "C:\Users\chate\Documents\Echoes_of_forgotten_player_deploy_3\*"; DestDir: "{app}"; Excludes: "*BackUpThisFolder*,*.pdb"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\Echoes of the Forgotten Painter"; Filename: "{app}\Echos_of_Forgotten_Painter.exe"
Name: "{group}\Uninstall Echoes of the Forgotten Painter"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Echoes of the Forgotten Painter"; Filename: "{app}\Echos_of_Forgotten_Painter.exe"

[Run]
Filename: "{app}\Echos_of_Forgotten_Painter.exe"; Description: "Launch Echoes of the Forgotten Painter"; Flags: nowait postinstall skipifsilent

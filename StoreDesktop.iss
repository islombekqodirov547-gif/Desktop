; ============================================================
;  JESKO Desktop (admin / kassir / buxgalter) — Inno Setup skripti
;
;  Foydalanish:
;    1) installer\publish.bat ni ishga tushiring
;    2) Inno Setup'da shu faylni oching va Compile (F9) bosing
;    3) installer\Output\JESKO-Desktop-Setup.exe hosil bo'ladi
;  Shu setupni admin/kassir/buxgalter kompyuterlariga o'rnatasiz.
; ============================================================

#define AppName "JESKO Desktop"
#define AppExe "StoreSystem.Desktop.exe"
#define AppVer "1.0.0"

[Setup]
AppName={#AppName}
AppVersion={#AppVer}
AppPublisher=JESKO
DefaultDirName={autopf}\JESKO Desktop
DefaultGroupName=JESKO Desktop
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=JESKO-Desktop-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; O'rnatuvchi (setup) oynasi ikonkasi — loyiha ildizidagi store.ico
SetupIconFile=..\store.ico
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "uz"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Ish stoliga yorliq qo'shish"; GroupDescription: "Qo'shimcha:"

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\JESKO Desktop"; Filename: "{app}\{#AppExe}"
Name: "{group}\JESKO Desktop'ni o'chirish"; Filename: "{uninstallexe}"
Name: "{autodesktop}\JESKO Desktop"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "JESKO Desktop'ni hozir ochish"; Flags: nowait postinstall skipifsilent

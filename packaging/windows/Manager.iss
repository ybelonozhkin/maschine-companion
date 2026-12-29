[Setup]
AppName=Deluxe Mikro Manager
AppPublisher=Accelerator Deluxe
AppPublisherURL=https://acceleratordeluxe.com/mikro-manager/
AppSupportURL=https://acceleratordeluxe.com/mikro-manager/support/
AppVersion={#ProductVersion}
VersionInfoVersion={#ProductVersion}.0
AppId=AcceleratorDeluxe.DeluxeMikroManager.Desktop
DefaultDirName={localappdata}\Programs\Deluxe Mikro Manager
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.26200
SetupIconFile=Assets\App.ico
UninstallDisplayIcon={app}\bin\MaschineCompanion.exe
OutputBaseFilename=DeluxeMikroManager-{#ProductVersion}-Windows-x64-Setup
WizardStyle=modern
Compression=lzma2/fast
SolidCompression=yes
LicenseFile={#Stage}\Terms.txt
CloseApplications=no
RestartApplications=no
AppMutex=Local\MaschineCompanionLauncher
UsePreviousLanguage=no

[Messages]
WizardLicense=Microsoft components
LicenseLabel=Review the terms for the Microsoft components included with this app.
LicenseLabel3=Settings uses Microsoft Windows App SDK. Accept the terms below to install these components.

[Files]
Source: "{#Stage}\payload\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\Deluxe Mikro Manager"; Filename: "{app}\bin\MaschineCompanion.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\bin\MaschineCompanion.exe"; Description: "Open Deluxe Mikro Manager"; Flags: postinstall nowait skipifsilent

[Code]
function InitializeSetup(): Boolean;
var
  Major, Minor, Installed: Cardinal;
  Key: String;
begin
  Result := False;
  if WizardSilent then begin
    Log('Interactive review of Microsoft component terms is required.');
    exit;
  end;
  Key := 'SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64';
  if not (RegQueryDWordValue(HKLM64, Key, 'Installed', Installed) and (Installed = 1)
      and RegQueryDWordValue(HKLM64, Key, 'Major', Major)
      and RegQueryDWordValue(HKLM64, Key, 'Minor', Minor)
      and ((Major > 14) or ((Major = 14) and (Minor >= {#VcMinor})))) then begin
    MsgBox('Install the Microsoft Visual C++ v14 x64 runtime, then run Setup again.' + #13#10 +
           'https://aka.ms/vs/17/release/vc_redist.x64.exe', mbInformation, MB_OK);
    exit;
  end;
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  InstalledVersion: Int64;
begin
  Result := '';
  if not WizardForm.LicenseAcceptedRadio.Checked then
    Result := 'Review and accept the Microsoft component terms to continue.'
  else if GetPackedVersion(ExpandConstant('{app}\bin\MaschineCompanion.exe'), InstalledVersion) then
    if ComparePackedVersion(InstalledVersion, PackVersionComponents({#VersionParts},0)) > 0 then
      Result := 'A newer version is installed. Download the latest installer.';
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Key, Command, Target: String;
begin
  if Step <> usUninstall then exit;
  Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
  Target := '"' + ExpandConstant('{app}\bin\MaschineCompanion.exe') + '"';
  if RegQueryStringValue(HKCU, Key, 'MaschineCompanion', Command) then
    if (CompareText(Command, Target) = 0) or (CompareText(Command, Target + ' --background') = 0) then
      RegDeleteValue(HKCU, Key, 'MaschineCompanion');
end;

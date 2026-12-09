[Setup]
AppId=GermanBartoli.GermanPulso
AppName=Germán Pulso
AppVersion={#VersionApp}
CreateAppDir=no
Uninstallable=no
PrivilegesRequired=admin
MinVersion=10.0.22000
OutputBaseFilename=GermanPulso-Setup
SetupIconFile=Paquete\Imagenes\Pulso.ico
AppPublisher=German Bartoli
WizardStyle=modern
DisableWelcomePage=no
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
ShowLanguageDialog=no
[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "{#ScriptInstalar}"; DestDir: "{tmp}"; Flags: dontcopy

[Code]
function PowerShell: String;
begin
  Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

procedure CurPageChanged(CurPageID: Integer);
var
  Codigo: Integer;
begin
  if CurPageID = wpReady then
    if Exec(PowerShell, '-NoProfile -NonInteractive -Command "$env:PSModulePath = Join-Path $PSHOME ''Modules''; if (!(Get-AppxPackage GermanBartoli.GermanPulso)) { exit 1 }"',
      ExpandConstant('{sys}'), SW_HIDE, ewWaitUntilTerminated, Codigo) and (Codigo = 0) then
    begin
      WizardForm.ReadyLabel.Caption := 'Germán Pulso ya está instalado. Al elegir Actualizar, Windows cerrará los componentes de Pulso que estén en uso y conservará tu configuración.';
      WizardForm.NextButton.Caption := '&Actualizar';
    end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Codigo, I: Integer;
  Salida: TExecOutput;
  Parametros: String;
begin
  Result := '';
  ExtractTemporaryFile('Instalar.ps1');
  Parametros := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + ExpandConstant('{tmp}\Instalar.ps1') +
    '" -Paquete "' + ExpandConstant('{src}\Paquete\GermanPulso.msix') + '"';
  if not ExecAndCaptureOutput(PowerShell, Parametros, ExpandConstant('{sys}'), SW_HIDE, ewWaitUntilTerminated, Codigo, Salida)
    or (Codigo <> 0) then
  begin
    Result := 'Windows no pudo instalar Germán Pulso. Revisá el detalle de Windows antes de reintentar.';
    for I := 0 to GetArrayLength(Salida.StdErr) - 1 do
      Result := Result + #13#10 + Salida.StdErr[I];
  end;
end;

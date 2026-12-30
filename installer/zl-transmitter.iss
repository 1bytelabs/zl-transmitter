; Instalador do ZL Transmitter, feito a partir do modelo do Padrão de instalador ZL.
; Compile com o Inno Setup 6 (ISCC.exe) a partir desta pasta.
#define Nome     "ZL Transmitter"
#define Versao   "0.6.0"
#define Exe      "ZL Transmitter.exe"
#define Publish  "build\publish"           ; pasta com o programa pronto
#define Icone    "icon.ico"                ; gerado a partir da logo do programa
#define Tamanho  "30 MB"

[Setup]
AppName={#Nome}
AppVersion={#Versao}
; Programa já distribuído (1Byte Labs Transmitter): mantém o AppId antigo, para atualizar por cima.
AppId=1ByteLabs.Transmitter
AppPublisher=1Byte Labs
DefaultDirName={autopf}\{#Nome}
DefaultGroupName={#Nome}
OutputDir=output
OutputBaseFilename={#StringChange(Nome, " ", "")}-Setup-{#Versao}
SetupIconFile={#Icone}
UninstallDisplayIcon={app}\{#Exe}
Compression=lzma2/max
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
WizardStyle=modern dark
DisableWelcomePage=yes
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
ShowLanguageDialog=yes
LanguageDetectionMethod=uilanguage

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
en.DesktopIcon=Create a desktop shortcut
pt.DesktopIcon=Criar atalho na Área de Trabalho
es.DesktopIcon=Crear un acceso directo en el escritorio
en.VirtualDisplay=Install the virtual display driver (optional)
pt.VirtualDisplay=Instalar o driver de tela virtual (opcional)
es.VirtualDisplay=Instalar el controlador de pantalla virtual (opcional)
en.RunApp=Open {#Nome}
pt.RunApp=Abrir o {#Nome}
es.RunApp=Abrir {#Nome}

en.StartTitle=Let's install
pt.StartTitle=Vamos instalar
es.StartTitle=Vamos a instalar
en.StartSub=Free. It takes less than a minute.
pt.StartSub=Gratuito. Leva menos de um minuto.
es.StartSub=Gratuito. Tarda menos de un minuto.
en.InstallIn=Install in
pt.InstallIn=Instalar em
es.InstallIn=Instalar en
en.Space=Takes about {#Tamanho}
pt.Space=Ocupa cerca de {#Tamanho}
es.Space=Ocupa unos {#Tamanho}
en.Installing=Installing…
pt.Installing=Instalando…
es.Installing=Instalando…
en.DoneTitle={#Nome} installed
pt.DoneTitle={#Nome} instalado
es.DoneTitle={#Nome} instalado
en.DoneBoth=It is in the Start Menu and on the Desktop.
pt.DoneBoth=Já está no Menu Iniciar e na Área de Trabalho.
es.DoneBoth=Ya está en el Menú Inicio y en el Escritorio.
en.DoneStart=It is in the Start Menu.
pt.DoneStart=Já está no Menu Iniciar.
es.DoneStart=Ya está en el Menú Inicio.
en.VDFailed=Windows did not install the virtual display (code %1). You can try again later in Configure virtual display inside the program.
pt.VDFailed=O Windows não instalou a tela virtual (código %1). Você pode tentar de novo depois em Configurar tela virtual, dentro do programa.
es.VDFailed=Windows no instaló la pantalla virtual (código %1). Puede intentarlo más tarde en Configurar pantalla virtual, dentro del programa.
en.VDDenied=The virtual display installation was not authorized. You can install it later inside the program.
pt.VDDenied=A instalação da tela virtual não foi autorizada. Você pode instalá-la depois, dentro do programa.
es.VDDenied=La instalación de la pantalla virtual no fue autorizada. Puede instalarla más tarde dentro del programa.
en.VDReboot=Restart Windows to finish the virtual display installation.
pt.VDReboot=Reinicie o Windows para concluir a instalação da tela virtual.
es.VDReboot=Reinicie Windows para terminar la instalación de la pantalla virtual.

[Files]
Source: "{#Publish}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; BeforeInstall: MostraArquivo
; lateral gerada pelo gerar.py (mesma imagem para os três idiomas por enquanto)
Source: "side_pt.bmp"; DestDir: "{tmp}"; DestName: "side_pt.bmp"; Flags: dontcopy
Source: "side_pt.bmp"; DestDir: "{tmp}"; DestName: "side_en.bmp"; Flags: dontcopy
Source: "side_pt.bmp"; DestDir: "{tmp}"; DestName: "side_es.bmp"; Flags: dontcopy

[InstallDelete]
Type: files; Name: "{app}\virtual-display\VDD Control.exe"
Type: files; Name: "{app}\Processing.NDI.Lib.x64.dll"

[Icons]
Name: "{group}\{#Nome}"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#Nome}"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"; Check: WantDesktop

[Code]
// ---------- instalador em três telas: início, instalando (barra de progresso) e pronto ----------
var
  StartPage: TWizardPage;
  DirBox: TNewEdit;
  CkDesktop, CkVirtual: TNewCheckBox;
  Side: TBitmapImage;
  FileList: TNewMemo;
  PctLabel, DoneText: TNewStaticText;
  OpenBtn: TNewButton;

function WantDesktop: Boolean;
begin
  Result := CkDesktop.Checked;
end;

// lista dos arquivos que vão sendo copiados (só os 500 mais recentes ficam na tela)
procedure MostraArquivo;
var
  f, base: String;
begin
  f := ExpandConstant(CurrentFileName);
  base := AddBackslash(ExpandConstant('{app}'));
  if Pos(Lowercase(base), Lowercase(f)) = 1 then Delete(f, 1, Length(base));
  if FileList.Lines.Count > 500 then FileList.Lines.Delete(0);
  FileList.Lines.Add(f);
  FileList.SelStart := Length(FileList.Text);
  SendMessage(FileList.Handle, $00B7, 0, 0);
end;

function NewText(AParent: TWinControl; const Caption: String; X, Y, W, H, Size: Integer; Bold: Boolean): TNewStaticText;
begin
  Result := TNewStaticText.Create(WizardForm);
  Result.Parent := AParent;
  Result.AutoSize := False;
  Result.WordWrap := True;
  Result.Left := X;
  Result.Top := Y;
  Result.Width := W;
  Result.Height := H;
  if Size > 0 then Result.Font.Size := Size;
  if Bold then Result.Font.Style := [fsBold];
  Result.Caption := Caption;
end;

procedure BrowseClick(Sender: TObject);
var
  d: String;
begin
  d := DirBox.Text;
  if BrowseForFolder('', d, True) then
  begin
    if CompareText(ExtractFileName(d), '{#Nome}') <> 0 then d := AddBackslash(d) + '{#Nome}';
    DirBox.Text := d;
  end;
end;

procedure OpenClick(Sender: TObject);
var
  code: Integer;
begin
  ExecAsOriginalUser(ExpandConstant('{app}\{#Exe}'), '', '', SW_SHOWNORMAL, ewNoWait, code);
  WizardForm.NextButton.OnClick(WizardForm.NextButton);
end;

procedure InitializeWizard;
var
  art, w, h, x: Integer;
  P: TNewNotebookPage;
  Browse: TNewButton;
  lang: String;
begin
  art := ScaleX(220);
  WizardForm.ClientWidth := ScaleX(680);
  WizardForm.ClientHeight := ScaleY(430);
  WizardForm.MainPanel.Visible := False;
  WizardForm.Bevel1.Visible := False;
  WizardForm.Bevel.Visible := False;
  WizardForm.OuterNotebook.SetBounds(art, 0, WizardForm.ClientWidth - art, WizardForm.ClientHeight - ScaleY(48));
  x := ScaleX(26);
  w := WizardForm.OuterNotebook.Width - 2 * x;
  h := WizardForm.OuterNotebook.Height - ScaleY(30);
  WizardForm.InnerNotebook.SetBounds(x, ScaleY(24), w, h);

  lang := ActiveLanguage;
  ExtractTemporaryFile('side_' + lang + '.bmp');
  Side := TBitmapImage.Create(WizardForm);
  Side.Parent := WizardForm;
  Side.SetBounds(0, 0, art, WizardForm.ClientHeight);
  Side.Stretch := True;
  Side.Bitmap.LoadFromFile(ExpandConstant('{tmp}\side_' + lang + '.bmp'));
  Side.BringToFront;

  // 1 · início
  StartPage := CreateCustomPage(wpWelcome, CustomMessage('StartTitle'), '');
  NewText(StartPage.Surface, CustomMessage('StartTitle'), 0, 0, w, ScaleY(32), 16, True);
  NewText(StartPage.Surface, CustomMessage('StartSub'), 0, ScaleY(36), w, ScaleY(20), 0, False);
  NewText(StartPage.Surface, CustomMessage('InstallIn'), 0, ScaleY(78), w, ScaleY(18), 0, False);
  DirBox := TNewEdit.Create(WizardForm);
  DirBox.Parent := StartPage.Surface;
  DirBox.SetBounds(0, ScaleY(98), w - ScaleX(104), ScaleY(23));
  DirBox.Text := WizardForm.DirEdit.Text;
  Browse := TNewButton.Create(WizardForm);
  Browse.Parent := StartPage.Surface;
  Browse.SetBounds(w - ScaleX(96), ScaleY(96), ScaleX(96), ScaleY(27));
  Browse.Caption := SetupMessage(msgButtonWizardBrowse);
  Browse.OnClick := @BrowseClick;
  CkDesktop := TNewCheckBox.Create(WizardForm);
  CkDesktop.Parent := StartPage.Surface;
  CkDesktop.SetBounds(0, ScaleY(142), w, ScaleY(21));
  CkDesktop.Caption := CustomMessage('DesktopIcon');
  CkDesktop.Checked := True;
  CkVirtual := TNewCheckBox.Create(WizardForm);
  CkVirtual.Parent := StartPage.Surface;
  CkVirtual.SetBounds(0, ScaleY(170), w, ScaleY(21));
  CkVirtual.Caption := CustomMessage('VirtualDisplay');
  CkVirtual.Checked := False;
  NewText(StartPage.Surface, CustomMessage('Space'), 0, StartPage.SurfaceHeight - ScaleY(22), w, ScaleY(18), 0, False);

  // 2 · instalando
  P := WizardForm.InstallingPage;
  WizardForm.StatusLabel.Visible := False;
  WizardForm.FilenameLabel.Visible := False;
  NewText(P, CustomMessage('Installing'), 0, 0, w, ScaleY(32), 16, True);
  PctLabel := NewText(P, '0%', 0, ScaleY(36), w, ScaleY(18), 0, False);
  WizardForm.ProgressGauge.SetBounds(0, ScaleY(62), w, ScaleY(10));
  FileList := TNewMemo.Create(WizardForm);
  FileList.Parent := P;
  FileList.SetBounds(0, ScaleY(88), w, WizardForm.InnerNotebook.Height - ScaleY(88));
  FileList.ReadOnly := True;
  FileList.TabStop := False;
  FileList.WordWrap := False;
  FileList.ScrollBars := ssNone;
  FileList.Font.Name := 'Consolas';
  FileList.Font.Size := 8;

  // 3 · pronto
  WizardForm.WizardBitmapImage2.Visible := False;
  WizardForm.FinishedHeadingLabel.SetBounds(x, ScaleY(110), w, ScaleY(36));
  WizardForm.FinishedHeadingLabel.Caption := CustomMessage('DoneTitle');
  WizardForm.FinishedLabel.Visible := False;
  WizardForm.RunList.Visible := False;
  DoneText := NewText(WizardForm.FinishedPage, '', x, ScaleY(152), w, ScaleY(40), 0, False);
  OpenBtn := TNewButton.Create(WizardForm);
  OpenBtn.Parent := WizardForm.FinishedPage;
  OpenBtn.SetBounds(x, ScaleY(212), w, ScaleY(40));
  OpenBtn.Caption := CustomMessage('RunApp');
  OpenBtn.Font.Style := [fsBold];
  OpenBtn.OnClick := @OpenClick;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  Side.BringToFront;
  if CurPageID = StartPage.ID then
  begin
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall);
    WizardForm.BackButton.Visible := False;
  end;
  if CurPageID = wpFinished then
  begin
    if WantDesktop then DoneText.Caption := CustomMessage('DoneBoth') else DoneText.Caption := CustomMessage('DoneStart');
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = StartPage.ID then WizardForm.DirEdit.Text := DirBox.Text;
end;

procedure CurInstallProgressChanged(CurProgress, MaxProgress: Integer);
begin
  if MaxProgress > 0 then PctLabel.Caption := IntToStr((CurProgress div 100) * 100 div ((MaxProgress div 100) + 1)) + '%';
end;

// driver de tela virtual: roda o próprio programa com --install-virtual-driver (pede permissão de administrador)
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep <> ssPostInstall) or WizardSilent or not CkVirtual.Checked then
    Exit;
  if not ShellExec('runas', ExpandConstant('{app}\{#Exe}'), '--install-virtual-driver',
    ExpandConstant('{app}'), SW_SHOWNORMAL, ewWaitUntilTerminated, ResultCode) then
    MsgBox(CustomMessage('VDDenied'), mbInformation, MB_OK)
  else if ResultCode = 3010 then
    MsgBox(CustomMessage('VDReboot'), mbInformation, MB_OK)
  else if ResultCode <> 0 then
    MsgBox(FmtMessage(CustomMessage('VDFailed'), [IntToStr(ResultCode)]), mbInformation, MB_OK);
end;

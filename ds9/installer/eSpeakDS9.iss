; eSpeak DS9 installer (Inno Setup 6), from Skladiste\installer\predlozak.iss.
; Components (author, 2026-12-29): SAPI 5 voice; under it the settings program and the JAWS
; symbol file; NVDA add-on; under it the NVDA settings. A child needs its parent.
;   powershell -File ds9\installer\gradi.ps1     (puts the files together, then runs ISCC)
; The steps and the reasons are in Skladiste\protokoli\instalacija.md.

#define AppName      "eSpeak DS9"
#define AppVersion   "2.0.0"
#define AppVersionNo "2.0.0.0"
#define AppChannel   ""
#define AppInstall   AppName + AppChannel
#define AppPublisher "Nemoguća vizija"
#define AppUrl       "https://github.com/gradic76/Espeak-DS9"
#define AppExe       "eSpeakDS9Settings.exe"
#define AppGuid      "CFD4D752-7081-4E3E-BC13-3644952A5092"
#define SourceDir    "..\..\out\installer-src"
; Output name without the version: the link releases/latest/download/eSpeakDS9-Setup.exe keeps working
#define OutputName   "eSpeakDS9-Setup"
#define LicensePath  "..\..\License.txt"
#define IconPath     "..\settings\eSpeakDS9.ico"
#define AddonFile    "eSpeakDS9-" + AppVersion + ".nvda-addon"

[Setup]
AppId={{{#AppGuid}}
AppName={#AppInstall}
AppVersion={#AppVersion}
AppVerName={#AppInstall}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#AppVersionNo}
VersionInfoProductName={#AppInstall}
; The voice is registered for all users (HKLM, where JAWS and NVDA look for SAPI voices).
PrivilegesRequired=admin
DefaultDirName={autopf}\{#AppInstall}
DefaultGroupName={#AppInstall}
DisableProgramGroupPage=yes
LicenseFile={#LicensePath}
SetupIconFile={#IconPath}
OutputDir=izlaz
OutputBaseFilename={#OutputName}
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppInstall}
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
WizardStyle=modern
; Not the template's CloseApplications=yes: a screen reader keeps the voice loaded, and the setup
; would close JAWS or NVDA in the middle of the installation. A voice file in use is replaced at
; the next start of Windows instead (restartreplace).
CloseApplications=no
RestartApplications=no
ShowLanguageDialog=auto

[Languages]
Name: "english";    MessagesFile: "compiler:Default.isl"
Name: "croatian";   MessagesFile: "jezici\Croatian.isl"
Name: "serbian";    MessagesFile: "jezici\SerbianLatin.isl"
Name: "serbiancyr"; MessagesFile: "jezici\SerbianCyrillic.isl"
Name: "slovenian";  MessagesFile: "compiler:Languages\Slovenian.isl"
Name: "german";     MessagesFile: "compiler:Languages\German.isl"
Name: "italian";    MessagesFile: "compiler:Languages\Italian.isl"
Name: "spanish";    MessagesFile: "compiler:Languages\Spanish.isl"
Name: "french";     MessagesFile: "compiler:Languages\French.isl"
Name: "portuguese"; MessagesFile: "compiler:Languages\Portuguese.isl"
Name: "swedish";    MessagesFile: "compiler:Languages\Swedish.isl"
Name: "norwegian";  MessagesFile: "compiler:Languages\Norwegian.isl"
Name: "finnish";    MessagesFile: "compiler:Languages\Finnish.isl"
Name: "danish";     MessagesFile: "compiler:Languages\Danish.isl"

[CustomMessages]
; Without a language prefix: English, for every language not listed below.
TypeFull=Full installation
TypeCustom=Custom installation
CompSapi=SAPI 5
CompSettings=DS9 settings
CompJaws=JAWS symbol file
CompNvda=NVDA add-on
CompNvdaSettings=NVDA DS9 dictionary
DescLabel=Description:
DescSapi=eSpeak DS9 as a SAPI 5 voice for 64-bit and 32-bit programs, with the voice for the language of this setup. Further languages and variants are added in DS9 settings.
DescSettings=The settings program: languages and variants of the voice, base rate, pitch and volume, the variant editor and the text to speech converter. Needs SAPI 5.
DescJaws=Croatian and Serbian sections in JAWS's symbol file for SAPI voices, so that JAWS hands symbols such as &, # and km/h to the voice instead of English words. Written into your JAWS settings for every JAWS version found, removed on uninstall. Needs SAPI 5.
DescNvda=The add-on for NVDA 2024.4 and later, independent of SAPI 5. At the end of the setup NVDA's own dialog for installing the add-on opens, and NVDA then restarts.
DescNvdaSettings=In NVDA's speech settings: switches on the eSpeak DS9 symbol dictionary and switches off the CLDR dictionary and Unicode normalization, so that the voice gets symbols as they are written. Applied when NVDA installs the add-on. Needs the NVDA add-on.
NvdaNotOpened=The NVDA add-on could not be opened. If NVDA is installed, open the add-on file from the program folder: %1
CreateDesktopIcon=Create a desktop shortcut
HelpName=eSpeak DS9 help

croatian.TypeFull=Potpuna instalacija
croatian.TypeCustom=Prilagođena instalacija
croatian.CompSapi=SAPI 5
croatian.CompSettings=DS9 postavke
croatian.CompJaws=JAWS sbl datoteka
croatian.CompNvda=NVDA dodatak
croatian.CompNvdaSettings=NVDA DS9 rječnik
croatian.DescLabel=Opis:
croatian.DescSapi=eSpeak DS9 kao SAPI 5 glas za 64-bitne i 32-bitne programe, s glasom za jezik ove instalacije. Ostale jezike i varijante dodajete u DS9 postavkama.
croatian.DescSettings=Program za postavke: jezici i varijante glasa, osnovna brzina, visina i glasnoća, uređivač varijanti i pretvarač teksta u zvuk. Traži SAPI 5.
croatian.DescJaws=Hrvatski i srpski odjeljak JAWS-ove datoteke znakova za SAPI glasove, da JAWS znakove poput &, # i km/h šalje glasu umjesto engleskih riječi. Upisuje se u vaše JAWS postavke za sve pronađene inačice JAWS-a i uklanja se pri deinstalaciji. Traži SAPI 5.
croatian.DescNvda=Dodatak za NVDA 2024.4 i noviji, neovisan o SAPI 5. Na kraju instalacije otvara se NVDA-ov dijalog za instalaciju dodatka, a NVDA se zatim ponovo pokreće.
croatian.DescNvdaSettings=U NVDA-ovim postavkama govora uključuje rječnik znakova eSpeak DS9, a isključuje rječnik CLDR i Unicode normalizaciju, da glas dobiva znakove onako kako su napisani. Primjenjuje se kad NVDA instalira dodatak. Traži NVDA dodatak.
croatian.NvdaNotOpened=Dodatak za NVDA nije se mogao otvoriti. Ako je NVDA instaliran, otvorite datoteku dodatka iz mape programa: %1
croatian.CreateDesktopIcon=Stvori prečac na radnoj površini
croatian.HelpName=eSpeak DS9 pomoć

serbian.TypeFull=Potpuna instalacija
serbian.TypeCustom=Prilagođena instalacija
serbian.CompSapi=SAPI 5
serbian.CompSettings=DS9 podešavanja
serbian.CompJaws=JAWS sbl datoteka
serbian.CompNvda=NVDA dodatak
serbian.CompNvdaSettings=NVDA DS9 rečnik
serbian.DescLabel=Opis:
serbian.DescSapi=eSpeak DS9 kao SAPI 5 glas za 64-bitne i 32-bitne programe, sa glasom za jezik ove instalacije. Ostale jezike i varijante dodajete u DS9 podešavanjima.
serbian.DescSettings=Program za podešavanja: jezici i varijante glasa, osnovna brzina, visina i jačina zvuka, uređivač varijanti i konvertor teksta u zvuk. Zahteva SAPI 5.
serbian.DescJaws=Srpski i hrvatski odeljak JAWS-ove datoteke znakova za SAPI glasove, da JAWS znakove poput &, # i km/h šalje glasu umesto engleskih reči. Upisuje se u vaša JAWS podešavanja za sve pronađene verzije JAWS-a i uklanja se pri deinstalaciji. Zahteva SAPI 5.
serbian.DescNvda=Dodatak za NVDA 2024.4 i novije, nezavisan od SAPI 5. Na kraju instalacije otvara se NVDA-ov dijalog za instalaciju dodatka, a NVDA se zatim ponovo pokreće.
serbian.DescNvdaSettings=U NVDA-ovim podešavanjima govora uključuje rečnik znakova eSpeak DS9, a isključuje rečnik CLDR i Unicode normalizaciju, da glas dobija znakove onako kako su napisani. Primenjuje se kad NVDA instalira dodatak. Zahteva NVDA dodatak.
serbian.NvdaNotOpened=Dodatak za NVDA nije mogao da se otvori. Ako je NVDA instaliran, otvorite datoteku dodatka iz fascikle programa: %1
serbian.CreateDesktopIcon=Napravi prečicu na radnoj površini
serbian.HelpName=eSpeak DS9 pomoć

serbiancyr.TypeFull=Потпуна инсталација
serbiancyr.TypeCustom=Прилагођена инсталација
serbiancyr.CompSapi=SAPI 5
serbiancyr.CompSettings=DS9 подешавања
serbiancyr.CompJaws=JAWS sbl датотека
serbiancyr.CompNvda=NVDA додатак
serbiancyr.CompNvdaSettings=NVDA DS9 речник
serbiancyr.DescLabel=Опис:
serbiancyr.DescSapi=eSpeak DS9 као SAPI 5 глас за 64-битне и 32-битне програме, са гласом за језик ове инсталације. Остале језике и варијанте додајете у DS9 подешавањима.
serbiancyr.DescSettings=Програм за подешавања: језици и варијанте гласа, основна брзина, висина и јачина звука, уређивач варијанти и конвертор текста у звук. Захтева SAPI 5.
serbiancyr.DescJaws=Српски и хрватски одељак JAWS-ове датотеке знакова за SAPI гласове, да JAWS знакове попут &, # и km/h шаље гласу уместо енглеских речи. Уписује се у ваша JAWS подешавања за све пронађене верзије JAWS-а и уклања се при деинсталацији. Захтева SAPI 5.
serbiancyr.DescNvda=Додатак за NVDA 2024.4 и новије, независан од SAPI 5. На крају инсталације отвара се NVDA-ов дијалог за инсталацију додатка, а NVDA се затим поново покреће.
serbiancyr.DescNvdaSettings=У NVDA-овим подешавањима говора укључује речник знакова eSpeak DS9, а искључује речник CLDR и Unicode нормализацију, да глас добија знакове онако како су написани. Примењује се кад NVDA инсталира додатак. Захтева NVDA додатак.
serbiancyr.NvdaNotOpened=Додатак за NVDA није могао да се отвори. Ако је NVDA инсталиран, отворите датотеку додатка из фасцикле програма: %1
serbiancyr.CreateDesktopIcon=Направи пречицу на радној површини
serbiancyr.HelpName=eSpeak DS9 помоћ

slovenian.CreateDesktopIcon=Ustvari ikono na namizju
german.CreateDesktopIcon=Desktop-Symbol erstellen
italian.CreateDesktopIcon=Crea un'icona sul desktop
spanish.CreateDesktopIcon=Crear un acceso directo en el escritorio
french.CreateDesktopIcon=Créer une icône sur le Bureau
portuguese.CreateDesktopIcon=Criar atalho no Ambiente de Trabalho
swedish.CreateDesktopIcon=Skapa en genväg på skrivbordet
norwegian.CreateDesktopIcon=Lag ikon på skrivebordet
finnish.CreateDesktopIcon=Luo kuvake työpöydälle
danish.CreateDesktopIcon=Opret ikon på skrivebordet

[Types]
Name: "full"; Description: "{cm:TypeFull}"
Name: "custom"; Description: "{cm:TypeCustom}"; Flags: iscustom

[Components]
; The order matters for the description box below the list (ComponentDescription).
Name: "sapi"; Description: "{cm:CompSapi}"; Types: full
Name: "sapi\settings"; Description: "{cm:CompSettings}"; Types: full
; The JAWS section and the NVDA symbol dictionary exist only for Croatian (NVDA also Serbian), so
; these two are offered only in a setup in those languages (author, 2026-12-29).
Name: "sapi\jaws"; Description: "{cm:CompJaws}"; Types: full; Languages: croatian serbian serbiancyr
Name: "nvda"; Description: "{cm:CompNvda}"; Types: full
Name: "nvda\settings"; Description: "{cm:CompNvdaSettings}"; Types: full; Languages: croatian serbian serbiancyr

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Components: sapi\settings; Flags: unchecked

[Files]
; The voice: a DLL in use by a screen reader is replaced at the next start of Windows.
Source: "{#SourceDir}\espeak_sapi.dll"; DestDir: "{app}"; Components: sapi; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "{#SourceDir}\x86\espeak_sapi.dll"; DestDir: "{app}\x86"; Components: sapi; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "{#SourceDir}\espeak-data\*"; DestDir: "{app}\espeak-data"; Components: sapi; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#SourceDir}\License.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\ThirdPartyNotices.txt"; DestDir: "{app}"; Flags: ignoreversion
; Help and What's New in every interface language (also for a setup with the NVDA add-on only)
Source: "{#SourceDir}\help\*"; DestDir: "{app}\help"; Flags: ignoreversion
; The settings program and its engine library
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Components: sapi\settings; Flags: ignoreversion
Source: "{#SourceDir}\espeak_ds9.dll"; DestDir: "{app}"; Components: sapi\settings; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "{#SourceDir}\jezici\*"; DestDir: "{app}\jezici"; Components: sapi\settings; Flags: ignoreversion
Source: "{#SourceDir}\nvdaControllerClient.dll"; DestDir: "{app}"; Components: sapi\settings; Flags: ignoreversion
Source: "{#SourceDir}\nvdaControllerClient-license.txt"; DestDir: "{app}"; Components: sapi\settings; Flags: ignoreversion
; JAWS: the section, appended to the user's symbol files by the code below
Source: "{#SourceDir}\jaws\*"; DestDir: "{app}\jaws"; Components: sapi\jaws; Flags: ignoreversion
; NVDA: the add-on, opened by NVDA at the end
Source: "{#SourceDir}\nvda\{#AddonFile}"; DestDir: "{app}\nvda"; Components: nvda; Flags: ignoreversion

[Registry]
; The SAPI 5 engine for 64-bit and for 32-bit programs (the same CLSID in both views)
Root: HKLM64; Subkey: "SOFTWARE\Classes\CLSID\{{FF1D7416-98A7-4599-888D-C7CEAF768993}"; ValueType: string; ValueName: ""; ValueData: "eSpeak DS9 TTS Engine"; Components: sapi; Flags: uninsdeletekey
Root: HKLM64; Subkey: "SOFTWARE\Classes\CLSID\{{FF1D7416-98A7-4599-888D-C7CEAF768993}\InprocServer32"; ValueType: string; ValueName: ""; ValueData: "{app}\espeak_sapi.dll"; Components: sapi
Root: HKLM64; Subkey: "SOFTWARE\Classes\CLSID\{{FF1D7416-98A7-4599-888D-C7CEAF768993}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Components: sapi
Root: HKLM32; Subkey: "SOFTWARE\Classes\CLSID\{{FF1D7416-98A7-4599-888D-C7CEAF768993}"; ValueType: string; ValueName: ""; ValueData: "eSpeak DS9 TTS Engine"; Components: sapi; Flags: uninsdeletekey
Root: HKLM32; Subkey: "SOFTWARE\Classes\CLSID\{{FF1D7416-98A7-4599-888D-C7CEAF768993}\InprocServer32"; ValueType: string; ValueName: ""; ValueData: "{app}\x86\espeak_sapi.dll"; Components: sapi
Root: HKLM32; Subkey: "SOFTWARE\Classes\CLSID\{{FF1D7416-98A7-4599-888D-C7CEAF768993}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Components: sapi
; The mark for the add-on's install task (NVDA DS9 dictionary); the add-on removes it
Root: HKCU; Subkey: "Software\Nemoviz\eSpeak DS9"; ValueType: dword; ValueName: "NvdaApplySettings"; ValueData: "1"; Components: nvda\settings

[Icons]
; AppUserModelID: Windows shows the new version notification only for an ID a Start menu shortcut carries (Update.cs)
Name: "{group}\{#AppInstall}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; AppUserModelID: "Nemoviz.eSpeakDS9"; Components: sapi\settings
Name: "{group}\{cm:HelpName}"; Filename: "{app}\help\help-{code:HelpTag}.html"
Name: "{group}\{cm:UninstallProgram,{#AppInstall}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppInstall}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppInstall}}"; Components: sapi\settings; \
    Flags: nowait postinstall skipifsilent runasoriginaluser unchecked

[Code]
const
  Clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}';
  TokensKey = 'SOFTWARE\Microsoft\Speech\Voices\Tokens';
  SbBegin = '; eSpeak DS9 begin';
  SbEnd = '; eSpeak DS9 end';

var
  DescLabel: TNewStaticText;
  DescMemo: TNewMemo;

{ ---------- the voice for the language of the setup ---------- }

function VoiceCode: String;
var L: String;
begin
  L := ActiveLanguage;
  Result := 'en';
  if L = 'croatian' then Result := 'hr'
  else if (L = 'serbian') or (L = 'serbiancyr') then Result := 'sr'
  else if L = 'slovenian' then Result := 'sl'
  else if L = 'german' then Result := 'de'
  else if L = 'italian' then Result := 'it'
  else if L = 'spanish' then Result := 'es'
  else if L = 'french' then Result := 'fr'
  else if L = 'portuguese' then Result := 'pt-pt'
  else if L = 'swedish' then Result := 'sv'
  else if L = 'norwegian' then Result := 'no'
  else if L = 'finnish' then Result := 'fi'
  else if L = 'danish' then Result := 'da';
end;

{ The help file for the language of this setup (help\help-<tag>.html, tags as the interface languages) }
function HelpTag(Param: String): String;
var L: String;
begin
  L := ActiveLanguage;
  if L = 'serbian' then Result := 'sr-Latn'
  else if L = 'serbiancyr' then Result := 'sr-Cyrl'
  else if L = 'portuguese' then Result := 'pt-PT'
  else if L = 'norwegian' then Result := 'nb'
  else Result := VoiceCode;
end;

function VoiceLcid(Code: String): String;
begin
  Result := '409';
  if Code = 'hr' then Result := '41a'
  else if Code = 'sr' then Result := '81a'   { JAWS keeps Serbian Latin in a profile only with 0x81a }
  else if Code = 'sl' then Result := '424'
  else if Code = 'de' then Result := '407'
  else if Code = 'it' then Result := '410'
  else if Code = 'es' then Result := 'c0a'
  else if Code = 'fr' then Result := '40c'
  else if Code = 'pt-pt' then Result := '816'
  else if Code = 'sv' then Result := '41d'
  else if Code = 'no' then Result := '414'
  else if Code = 'fi' then Result := '40b'
  else if Code = 'da' then Result := '406';
end;

{ As the settings program writes it (Voices.cs): token eSpeakDS9_<code>, Path = the program folder }
procedure WriteToken(RootKey: Integer; Code: String);
var K, Name: String;
begin
  K := TokensKey + '\eSpeakDS9_' + Code;
  Name := 'eSpeak DS9 ' + Code;
  RegWriteStringValue(RootKey, K, '', Name);
  RegWriteStringValue(RootKey, K, 'CLSID', Clsid);
  RegWriteStringValue(RootKey, K, 'Path', ExpandConstant('{app}'));
  RegWriteStringValue(RootKey, K, 'VoiceName', Code);
  RegWriteStringValue(RootKey, K + '\Attributes', 'Name', Name);
  RegWriteStringValue(RootKey, K + '\Attributes', 'Gender', 'Male');
  RegWriteStringValue(RootKey, K + '\Attributes', 'Age', 'Adult');
  RegWriteStringValue(RootKey, K + '\Attributes', 'Language', VoiceLcid(Code));
  RegWriteStringValue(RootKey, K + '\Attributes', 'Vendor', 'eSpeak DS9');
end;

{ Every eSpeak DS9 voice, also those added in the settings program }
procedure RemoveTokens(RootKey: Integer);
var Names: TArrayOfString; I: Integer;
begin
  if RegGetSubkeyNames(RootKey, TokensKey, Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
      if Pos('eSpeakDS9_', Names[I]) = 1 then
        RegDeleteKeyIncludingSubkeys(RootKey, TokensKey + '\' + Names[I]);
end;

{ ---------- JAWS: our section in the user's SAPI 5 symbol files ---------- }

{ Bytes are kept as they are (UTF-8). A file the user already has gets the section at its end
  between our two marks; a file that is not there is made from the version with a BOM.
  A Croatian section the user wrote himself is left alone. }
{ Removes our marked block from S; true when there was one }
function RemoveBlock(var S: AnsiString): Boolean;
var B, E: Integer;
begin
  Result := False;
  B := Pos(SbBegin, S);
  E := Pos(SbEnd, S);
  if (B = 0) or (E < B) then Exit;
  Delete(S, B, E - B + Length(SbEnd) + 2);
  if (B > 2) and (Copy(S, B - 2, 2) = #13#10) then Delete(S, B - 2, 2);
  Result := True;
end;

{ Install: our block (Croatian, Serbian and Bosnian sections) is appended, replacing the block of an
  earlier setup; a file with the user's own section for one of these languages is left alone. }
procedure SymbolFile(F: String; Install: Boolean; Section, NewFile: String);
var S, SecText: AnsiString;
begin
  if Install then
  begin
    if FileExists(F) then
    begin
      if not LoadStringFromFile(F, S) then Exit;
      RemoveBlock(S);
      if (Pos('[0x41a]', S) > 0) or (Pos('[0x81a]', S) > 0) or (Pos('[0x241a]', S) > 0) or (Pos('[0x141a]', S) > 0) then Exit;
      if not LoadStringFromFile(Section, SecText) then Exit;
      S := S + #13#10 + SbBegin + #13#10 + SecText + #13#10 + SbEnd + #13#10;
      SaveStringToFile(F, S, False);
    end
    else
      FileCopy(NewFile, F, False);
  end
  else
  begin
    if not FileExists(F) then Exit;
    if not LoadStringFromFile(F, S) then Exit;
    if not RemoveBlock(S) then Exit;
    if Length(S) <= 5 then DeleteFile(F) else SaveStringToFile(F, S, False);
  end;
end;

procedure JawsSymbols(Install: Boolean);
var FR: TFindRec; Base, Dir, Section, NewFile: String;
begin
  Base := ExpandConstant('{userappdata}\Freedom Scientific\JAWS\');
  Section := ExpandConstant('{app}\jaws\sapi5x-hr.sbl');
  NewFile := ExpandConstant('{app}\jaws\sapi5x-hr-new.sbl');
  if FindFirst(Base + '*', FR) then
  try
    repeat
      if ((FR.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and (FR.Name <> '.') and (FR.Name <> '..') then
      begin
        Dir := Base + FR.Name + '\Settings';
        if DirExists(Dir) then
        begin
          SymbolFile(Dir + '\SAPI 5X.SBL', Install, Section, NewFile);
          SymbolFile(Dir + '\SAPI 5x 64.sbl', Install, Section, NewFile);
        end;
      end;
    until not FindNext(FR);
  finally
    FindClose(FR);
  end;
end;

{ ---------- the description box below the list of components ---------- }

{ By the item's caption: some items are only in some languages, so the positions differ }
procedure ShowDescription(Sender: TObject);
var I: Integer; C: String;
begin
  I := WizardForm.ComponentsList.ItemIndex;
  C := '';
  if I >= 0 then C := WizardForm.ComponentsList.ItemCaption[I];
  if C = CustomMessage('CompSapi') then DescMemo.Text := CustomMessage('DescSapi')
  else if C = CustomMessage('CompSettings') then DescMemo.Text := CustomMessage('DescSettings')
  else if C = CustomMessage('CompJaws') then DescMemo.Text := CustomMessage('DescJaws')
  else if C = CustomMessage('CompNvda') then DescMemo.Text := CustomMessage('DescNvda')
  else if C = CustomMessage('CompNvdaSettings') then DescMemo.Text := CustomMessage('DescNvdaSettings')
  else DescMemo.Text := '';
end;

{ A child item (SAPI 5 settings, JAWS file, NVDA dictionary) can only be chosen
  while its parent is checked; otherwise it is greyed out and cannot be checked by hand. }
procedure UpdateEnabled;
var L: TNewCheckListBox; I, Parent: Integer;
begin
  L := WizardForm.ComponentsList;
  Parent := -1;
  for I := 0 to L.Items.Count - 1 do
    if L.ItemLevel[I] = 0 then Parent := I
    else if Parent >= 0 then L.ItemEnabled[I] := L.Checked[Parent];
end;

var PrevClickCheck: TNotifyEvent;

procedure ComponentsClickCheck(Sender: TObject);
var L: TNewCheckListBox; I: Integer;
begin
  L := WizardForm.ComponentsList;
  { A parent that was just checked again still has greyed, unchecked children
    (a disabled item ignores its parent's check): give them back their checks. }
  for I := 0 to L.Items.Count - 2 do
    if (L.ItemLevel[I] = 0) and L.Checked[I] and (L.ItemLevel[I + 1] > 0) and not L.ItemEnabled[I + 1] then
    begin
      UpdateEnabled;
      L.CheckItem(I, coCheckWithChildren);
    end;
  UpdateEnabled;
  { Inno's own handler (always set) updates the disk space line }
  PrevClickCheck(Sender);
end;

procedure InitializeWizard;
var L: TNewCheckListBox;
begin
  L := WizardForm.ComponentsList;
  L.Height := L.Height - ScaleY(84);
  DescLabel := TNewStaticText.Create(WizardForm);
  DescLabel.Parent := WizardForm.SelectComponentsPage;
  DescLabel.Caption := CustomMessage('DescLabel');
  DescLabel.Left := L.Left;
  DescLabel.Top := L.Top + L.Height + ScaleY(6);
  DescMemo := TNewMemo.Create(WizardForm);
  DescMemo.Parent := WizardForm.SelectComponentsPage;
  DescMemo.ReadOnly := True;
  DescMemo.WordWrap := True;
  DescMemo.ScrollBars := ssVertical;
  DescMemo.SetBounds(L.Left, DescLabel.Top + DescLabel.Height + ScaleY(2), L.Width, ScaleY(60));
  L.OnClick := @ShowDescription;
  PrevClickCheck := L.OnClickCheck;
  L.OnClickCheck := @ComponentsClickCheck;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpSelectComponents then
  begin
    if WizardForm.ComponentsList.ItemIndex < 0 then WizardForm.ComponentsList.ItemIndex := 0;
    UpdateEnabled;
    ShowDescription(nil);
  end;
end;

{ ---------- after the files ---------- }

procedure CurStepChanged(CurStep: TSetupStep);
var Err: Integer; Addon: String;
begin
  if CurStep <> ssPostInstall then Exit;
  if WizardIsComponentSelected('sapi') then
  begin
    WriteToken(HKLM64, VoiceCode);
    WriteToken(HKLM32, VoiceCode);
  end;
  if WizardIsComponentSelected('sapi\jaws') then JawsSymbols(True);
  if WizardIsComponentSelected('nvda') and not WizardSilent then
  begin
    Addon := ExpandConstant('{app}\nvda\{#AddonFile}');
    if not ShellExecAsOriginalUser('open', Addon, '', '', SW_SHOWNORMAL, ewNoWait, Err) then
      MsgBox(FmtMessage(CustomMessage('NvdaNotOpened'), [Addon]), mbInformation, MB_OK);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usUninstall then Exit;
  RemoveTokens(HKLM64);
  RemoveTokens(HKLM32);
  JawsSymbols(False);
end;

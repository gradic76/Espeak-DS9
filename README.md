# eSpeak DS9

## Hrvatski

eSpeak DS9 je nova inačica klasičnog govornog sintetizatora eSpeak 1.48.04 Jonathana Duddingtona: ispravljene greške, hrvatski i srpski izgovor brojeva, mjernih jedinica i znakova, nazivi emotikona na 61 jeziku i SAPI 5 glas za Windows, 64-bitni i 32-bitni. Uz glas dolaze program za postavke, uređivač varijanti glasa, pretvarač teksta u zvuk i dodatak za NVDA. Ime: nakon TOS-a (eSpeak) došao je TNG (eSpeak NG), a nakon njega DS9.

### Što donosi

- Ispravljen izgovor eksponenata, razlomaka, matematičkih znakova i stupnjeva; gornji i donji indeksi čitaju se kao "eksponent" i "indeks".
- Brojevi s razdjelnikom tisućica čitaju se kao jedan broj, a rimski brojevi se slovkaju.
- Mjerne jedinice s posebnim znakom (°C, km/h, m², ‰, valute) čitaju se punim nazivom i sklanjaju prema broju.
- Emotikoni i ostali Unicode simboli izgovaraju se svojim nazivom na 61 jeziku (Unicode CLDR), a niz istih emotikona se broji.
- Preko 100 varijanti glasa.
- Program za postavke: jezici i varijante kao SAPI 5 glasovi, osnovna brzina, visina i glasnoća, uređivač varijanti s pregledom uživo i pretvarač teksta (txt, docx, odt, rtf, html, epub) u wav ili mp3.
- Dodatak za NVDA 2024.4 i novije, neovisan o SAPI 5.
- Sučelje, pomoć i popis novosti na 62 jezika (prijevodi osim hrvatskog, engleskog i srpskog su strojni i nisu pregledani).

### Zahtjevi

- Windows 10 ili 11, 64-bitni
- JAWS for Windows (provjereno s inačicom 2025) ili NVDA 2024.4 i noviji
- oko 20 MB prostora i administratorska prava za instalaciju

### Instalacija

Installer preuzmite sa stranice Releases ovog repozitorija i pokrenite ga. Installer nije digitalno potpisan, pa Windows SmartScreen pri pokretanju može javiti nepoznatog izdavača: odaberite Više informacija, pa Ipak pokreni.

U koraku s komponentama birate SAPI 5 glas, program za postavke, JAWS datoteku znakova (hrvatska i srpska instalacija), NVDA dodatak i NVDA postavke za DS9 (hrvatska i srpska instalacija). Opis odabrane stavke je u polju ispod popisa.

Ako nadograđujete postojeću instalaciju, prije pokretanja installera u čitaču ekrana prebacite se na neki drugi glas, inače će instalacija tražiti ponovno pokretanje računala.

Uklanja se kroz Windowsove postavke, Aplikacije, ili prečacem u izborniku Start. Deinstalacija uklanja glasove, registraciju i JAWS odjeljak.

Samo NVDA dodatak (bez installera) je također na stranici Releases.

### JAWS i NVDA

- JAWS: u glasovnom profilu izaberite novi glas (na primjer "eSpeak DS9 hr + Michael") i provjerite razinu interpunkcije za svaki kontekst. Preporučujemo 32-bitni glas (sintetizator SAPI 5X), jer JAWS s 64-bitnim SAPI glasovima ne poštuje izbor zvučne kartice. JAWS nema bosanski jezik, pa Bosanci koriste hrvatski ili srpski glas.
- NVDA: za puni izgovor znakova u postavkama govora uključite rječnik znakova eSpeak DS9, a isključite rječnik CLDR i Unicode normalizaciju. Installer to radi sam ako je odabrana stavka NVDA DS9 rječnik.

Pomoć je u programu (F1) i u izborniku Start.

### Gradnja iz izvornog koda

Motor (C++) gradi GitHub Actions (.github/workflows/build.yml, MSVC, x64 i x86) skriptom ds9\build.cmd. Program za postavke je C# na .NET Frameworku 4.8. Installer slaže ds9\installer\gradi.ps1 iz artefakata gradnje (Inno Setup 6). Sve izmjene izvornog eSpeaka označene su u kodu s "DS9:" i vide se kao git diff od commita "Import original eSpeak 1.48.04 source (unmodified)", koji je bajt po bajt izvorni eSpeak 1.48.04.

### Licenca i autorstvo

GNU General Public License, inačica 3 (License.txt), kao izvorni eSpeak. Komponente trećih strana i njihove licence su u ThirdPartyNotices.txt: eSpeak 1.48.04 (Jonathan Duddington), varijante iz eSpeaka NG 1.52.0, upravljač iz NVDA-a, nvdaControllerClient (LGPL 2.1) i nazivi iz Unicode CLDR-a (Unicode License V3).

Dizajn i projekt: Nemoguća vizija. Kodiranje: Claude (Anthropic).

## English

eSpeak DS9 is a new version of the classic eSpeak 1.48.04 speech synthesizer by Jonathan Duddington: bug fixes, Croatian and Serbian reading of numbers, units and symbols, names of emoji in 61 languages, and a SAPI 5 voice for Windows, 64-bit and 32-bit. It comes with a settings program, a voice variant editor, a text to speech converter and an NVDA add-on. The name: after TOS (eSpeak) came TNG (eSpeak NG), and after it DS9.

### What it brings

- Correct reading of superscripts, fractions, mathematical signs and degrees.
- Numbers with a thousands separator are read as one number.
- In the Croatian voice (also Serbian and Bosnian): units with a special sign (°C, km/h, m², ‰, currencies) read in full with the grammatical form for the number; Roman numerals spelled out.
- Emoji and other Unicode symbols are spoken by their names in 61 languages (Unicode CLDR); a run of the same emoji is counted.
- Over 100 voice variants.
- A settings program: languages and variants as SAPI 5 voices, default rate, pitch and volume, a variant editor with live preview, and a converter from text (txt, docx, odt, rtf, html, epub) to wav or mp3.
- An add-on for NVDA 2024.4 and later, independent of SAPI 5.
- Interface, help and What's New in 62 languages (translations other than Croatian, English and Serbian are machine translations, not reviewed).

### Requirements

- Windows 10 or 11, 64-bit
- JAWS for Windows (tested with version 2025) or NVDA 2024.4 or later
- about 20 MB of disk space and administrator rights for the installation

### Installation

Download the setup from the Releases page of this repository and run it. The setup is not digitally signed, so Windows SmartScreen may report an unknown publisher when you start it: choose More info, then Run anyway.

In the components step you choose the SAPI 5 voice, the settings program, the NVDA add-on and, in a Croatian or Serbian setup, the JAWS symbol file and the NVDA settings for DS9. The selected item is described in the box below the list.

If you are upgrading an existing installation, switch your screen reader to another voice before you start the setup; otherwise the setup will ask you to restart the computer.

Uninstall it from Windows Settings, Apps, or with the shortcut in the Start menu. Uninstalling removes the voices, the registration and the JAWS section.

The NVDA add-on alone (without the setup) is also on the Releases page.

### JAWS and NVDA

- JAWS: choose the new voice in your voice profile (for example "eSpeak DS9 en + Michael") and check the punctuation level for each context. We recommend the 32-bit voice (synthesizer SAPI 5X), because with 64-bit SAPI voices JAWS does not respect the choice of sound card.
- NVDA: turn off the CLDR dictionary and Unicode normalization in the speech settings, so that the voice gets symbols as they are written.

Help is in the program (F1) and in the Start menu.

### Building from source

The engine (C++) is built by GitHub Actions (.github/workflows/build.yml, MSVC, x64 and x86) with ds9\build.cmd. The settings program is C# on .NET Framework 4.8. The setup is put together by ds9\installer\gradi.ps1 from the build artifacts (Inno Setup 6). Every change to the original eSpeak is marked "DS9:" in the code and shows as a git diff from the commit "Import original eSpeak 1.48.04 source (unmodified)", which is byte for byte the original eSpeak 1.48.04.

### Licence and credits

GNU General Public License version 3 (License.txt), as the original eSpeak. Third-party components and their licences are listed in ThirdPartyNotices.txt: eSpeak 1.48.04 (Jonathan Duddington), variants from eSpeak NG 1.52.0, NVDA's driver code, nvdaControllerClient (LGPL 2.1) and names from Unicode CLDR (Unicode License V3).

Design and project: Nemoguća vizija. Coding: Claude (Anthropic).

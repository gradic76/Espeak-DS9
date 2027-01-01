# Sljedeće izdanje (u pripremi)

Popis promjena od 2.0.0. Pri izdanju: broj inačice (installer, program, NVDA dodatak), Što je novo (hr, en, sr-Latn pa prijevodi i sr-Cyrl), bilješke izdanja (## Hrvatski / ## English).

## Hrvatski

Novo:
- Pri biranju varijante na kartici Postavke i u Pretvaraču čuje se probna rečenica tom varijantom.
- Parametri u uređivaču varijanti imaju razumljivije nazive (Raspon melodije, Samoglasnici, Boja glasa, Jasnoća, Šapat...), a pomoć ukratko objašnjava svaki.
- Provjera nove inačice. Glas jednom dnevno provjerava GitHub i javlja novu inačicu Windowsovom obaviješću (ne pomiče fokus); isključuje se kvačicom Provjeravaj nove inačice u programu za postavke, a ručno u izborniku Pomoć. NVDA dodatak jednom dnevno pri pokretanju NVDA-a nudi instalaciju nove inačice; isključuje se u postavkama NVDA-ove trgovine dodataka (automatske nadogradnje isključene).

Ispravci:
- Znak & više ne zvuči sa stranim naglaskom: izgovara se "end" s hrvatskim e, i pri tipkanju i u tekstu.
- Krupna točka (•) i srodni znakovi za nabrajanje zovu se "krupna točka" (srpski "krupna tačka"), u JAWS-u i u NVDA-u. NVDA ih je prije zvao "predznak", a JAWS "točka za nabrajanje".
- NVDA dodatak: znak & šalje se glasu ispravno zapisan (inače bi se tekst poput "&lt;" krivo izgovorio).

## English

New:
- Choosing a variant on the Settings tab and in the Converter plays a sample sentence with it.
- The parameters in the variant editor have clearer names (Melody range, Vowels, Voice colour, Clarity, Whisper...), and the help explains each in one line.
- New version check. Once a day the voice checks GitHub and announces a new version with a Windows notification (it does not move the focus); turned off with the check box Check for new versions in the settings program, run on request from the Help menu. The NVDA add-on offers to install a new version once a day when NVDA starts; turned off in NVDA's Add-on Store settings (automatic updates disabled).

Corrections:
- The & sign no longer sounds with a foreign accent in the Croatian voice ("end" with the Croatian e), both when typed and in text.
- Bullets (•) and related list signs are called "krupna točka" (Serbian "krupna tačka") in JAWS and NVDA.
- NVDA add-on: the & sign reaches the voice correctly escaped (otherwise text such as "&lt;" was spoken wrongly).

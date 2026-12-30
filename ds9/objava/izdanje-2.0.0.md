## Hrvatski

Prva inačica eSpeaka DS9.

Preuzimanje: eSpeakDS9-Setup.exe je installer (SAPI 5 glas za 64-bitne i 32-bitne programe, program za postavke, JAWS datoteka znakova, NVDA dodatak). eSpeakDS9.nvda-addon je samo NVDA dodatak. Installer nije digitalno potpisan, pa SmartScreen može javiti nepoznatog izdavača: Više informacija, pa Ipak pokreni.

Ispravci:
- Ispravljen izgovor stiliziranih eksponenata, razlomaka, matematičkih znakova, stupnjeva i sličnih stvari.
- Gornji i donji indeksi čitaju se kao "eksponent" i "indeks": "x²" je "iks eksponent dva", "H₂O" je "ha indeks dva o".
- Rimski brojevi se više ne pretvaraju u brojeve i ne najavljuju, nego se slovkaju.
- Brojevi s razdjelnikom tisućica (150.000,23 ili 1 234 567) čitaju se kao jedan broj.
- Kod kombiniranih izraza za brojeve pravilno sklanjamo određene stvari; 21 tisuću je sad 21 tisuća.
- Simboli i valute imaju hrvatske nazive: & je "end", @ "pri", # "ljestve", ™ "žig", ® "registrirano", · "srednja točka". Valute £, ¥, ¢, ₹, ₽, ₺, ₩, ₿, ₴ i ₣ čitaju se svojim nazivima.
- Mjerne jedinice s posebnim znakom (°, ′, ″, ², ³, km/h, ‰ i valute) čitaju se punim nazivom i sklanjaju prema broju kad stoje uz broj. "$5" je "pet dolara". Jedinice samo od slova (kg, km, V) čitaju se kako pišu.
- Tekst na drugom pismu najavljuje se na hrvatskom (kinesko, hebrejsko, arapsko...). Ćirilica (srpska, makedonska, bugarska) čita se bez najave, istim glasom.
- Uz izgovor interpunkcije zagrade i navodnici više ne zvuče kao "ikona".
- Ispravljene su izvorne greške koje su kvarile rječnik kod dugih unosa i dugih redaka.

Novo:
- Emotikoni i ostali Unicode simboli izgovaraju se svojim nazivom na 61 jeziku, uključujući boje kože, zastave i složene emotikone. Niz istih emotikona se broji: "tri lice sa suzama radosnicama".
- Ukrasna slova (matematička, pune širine, zaokružena) čitaju se kao obična slova. Znakovi iz privatnog područja Unicodea čitaju se kao "ikona".
- Espeak DS9 sada dolazi s preko 100 ugrađenih varijanti.
- Glas radi u 32-bitnim i 64-bitnim programima. Ima vlastiti naziv, pa može stajati uz stari eSpeak.
- Osmišljeno je i ugrađeno grafičko sučelje za postavke (samo SAPI 5).
- Postavljanje osnovne brzine, visine i glasnoće te podešavanje automatske promjene jezika.
- Osmišljen je i dodan uređivač varijanti. Sad možete raditi svoje vlastite varijante koristeći 45 parametara i pregled uživo (samo SAPI 5).
- Ugrađen je osnovni pretvarač iz teksta u zvuk. Datoteke u txt, docx, odt, rtf, html i epub obliku možete pretvoriti u wav ili mp3. Izlaz je jedna datoteka, a dostupne su kontrole za glas, brzinu, visinu i glasnoću (samo SAPI 5).
- I posljednje, ali ne manje bitno, samostalni NVDA dodatak.

## English

The first version of eSpeak DS9.

Downloads: eSpeakDS9-Setup.exe is the setup (SAPI 5 voice for 64-bit and 32-bit programs, settings program, JAWS symbol file, NVDA add-on). eSpeakDS9.nvda-addon is the NVDA add-on alone. The setup is not digitally signed, so SmartScreen may report an unknown publisher: More info, then Run anyway.

Corrections:
- Numbers with a thousands separator (150.000,23 or 1 234 567) are read as one number.
- Superscript digits (² ³ ¹) are read again; on Windows the original engine skipped them.
- With punctuation spoken, brackets and quotation marks no longer sound like "icon".
- Original bugs that damaged the dictionary with long entries and long lines have been fixed.
- In the Croatian voice (also used for Serbian and Bosnian): fractions, mathematical signs, degrees, superscripts and subscripts, Roman numerals (now spelled out), symbols, currencies and units with a special sign have proper names, with grammatical forms that follow the number.

New:
- Emoji and other Unicode symbols are spoken by their names in 61 languages, including skin tones, flags and combined emoji. A run of the same emoji is counted: "3 face with tears of joy".
- Decorative letters (mathematical, full-width, circled) are read as ordinary letters. Characters from the Unicode private use area are read as "icon".
- Espeak DS9 now comes with over 100 built-in variants.
- The voice works in 32-bit and 64-bit programs. It has its own name, so it can be installed next to the old eSpeak.
- A settings program has been designed and built in (SAPI 5 only).
- Setting the default rate, pitch and volume, and automatic language switching.
- A variant editor has been designed and added. You can now make your own variants with 45 parameters and a live preview (SAPI 5 only).
- A basic text to speech converter has been built in. Files in txt, docx, odt, rtf, html and epub can be converted to wav or mp3. The output is one file, with controls for voice, rate, pitch and volume (SAPI 5 only).
- Last but not least, a standalone NVDA add-on.

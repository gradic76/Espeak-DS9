# Pregled: brojevi, mjere i simboli u hrvatskom (eSpeak 1.48.04)

Mjereno 2026-12-28 x64 programom za naredbeni redak (isti motor kao SAPI5), glas hr, zapis fonema (-x). Primjeri su u ds9\tests\hr-units.txt. Hrvatski koristi zajednički rječnik hbs (hbs_list, hbs_rules) i postavke za hr, bs i sr u tr_languages.cpp. eSpeak NG 1.52 ima iste postavke brojeva za hr, pa ništa od ovoga nije ispravio.

Važno: ovo je ono što eSpeak sam izgovori. JAWS i NVDA prije slanja glasu tekst obrađuju svojim rječnicima simbola, pa korisnik može čuti drugo. "Celcius" eSpeak ne kaže nikad: za °C kaže "stupanj ce". To vjerojatno dolazi iz JAWS-a; neprovjereno.

## A. Greške u kodu motora

1. ², ³ i ¹ Windows smatra znamenkama (Microsoftov iswdigit; standard C i Linux kažu da nisu), pa ih motor čita kao broj i dobije smeće: "m²" je "m nula", "x²" je "iks nula", a "10³" samo "deset". Vrijedi za sve jezike i za izvorni 32-bitni eSpeak. Ostali eksponenti (⁴ do ⁹) i indeksi (₂) čitaju se kao obične znamenke: "2⁵" je "dva pet", "H₂O" je "ha dva o".
2. Razdjelnik tisućica ne radi ni s točkom ni s razmakom. NUM_THOUS_SPACE isključi točku i po komentaru dopušta razmak, ali kod razmak dopušta samo uz NUM_ALLOW_SPACE, koji hr nema. "1.234" je "jedan točka dvjesto trideset četiri", a "1 234 567" je "jedan, dvjesto trideset četiri, petsto šezdeset sedam".

## B. Simboli bez hrvatskog naziva

Uzima se engleski naziv iz en_list ili se znak preskoči.

- Engleski: ½ (a half), ¼ (a quarter), ¾ (three quarters), ⅓ (one third), ⅔ (two thirds), "1½" (jedan a half), ± (plus or minus), ≠ (not equal to), ∞ (infinity), √ (square root), № (number).
- Šuti: ⅛ i ostali razlomci izvan ova četiri, ≈, ≤, ≥, →, ′ (minuta, kut), ″.

## C. Gramatika koje nema

1. Mjerne jedinice se ne razvijaju, nego se čitaju kao slova: "5 kg" je "pet ka ge", "100 km" je "sto ka em", "5 km/h" je "pet ka em kroz ha", "1 kWh" je "ka dvostruko ve ha", "250 g" je "ge", "2 min" je "min", "5 s" je "es". Isto za m, cm, mm, l, ml, h, V, Hz, MB, GB, kn i HRK.
2. Nema slaganja s brojem. "2 °C" i "5 °C" su "dva stupanj ce" i "pet stupanj ce", a "90°" je "devedeset stupanj". "10 €" je "deset euro".
3. Redni brojevi s točkom ne postoje: "1." je "jedan", "21." je "dvadeset jedan", a "1. siječnja" je "jedan siječnja".
4. Datum: "28.12.2026." je "dvadeset osam točka dvanaest točka dvije tisuće dvadeset šest". S razmacima ("28. 12. 2026.") točke otpadnu, ali se brojevi čitaju kao glavni.
5. Vrijeme: "10:45" je "deset dvotočka četrdeset pet".
6. Valute: "$5" je "dolar pet" (krivi red), a "2,50 €" je "dva zarez pedeset euro".
7. Decimalni broj: "3,14" je "tri zarez četrnaest". Je li to dobro ili treba "tri cijelo četrnaest", odlučuje Gordan.

## D. Rimski brojevi

- Najava "rimsko" ispred svakog: "Luj rimsko četrnaest", "Ivan Pavao rimsko dva". Gordan je odlučio da najava ide van.
- Čitaju se kao glavni, a ne redni brojevi: treba "Luj četrnaesti", "Ivan Pavao drugi", "dvadeset prvo stoljeće".
- Nedosljednost na koju se Gordan žalio: "I. dio" se čita kao slovo I, a "II. svjetski rat" kao "rimsko dva".
- "MMXXVI" se čita kao besmislica ("mmksksvi"): veliki brojevi se ne prepoznaju.

## Što radi dobro

Negativni brojevi ("minus pet"), "plus tri", postotak i promil, "36,6" (trideset šest zarez šest), "2 × 3" (dva puta tri), "6 ÷ 2" (šest podijeljeno dva), "§ 5" (odlomak pet), "1/2" (jedan kroz dva), "dvije tisuće" (ženski rod uz tisuću), indeksi u formulama.

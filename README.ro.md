# Kaze 1.0.2 - Tempest

[Descărcări](https://github.com/dedemann18/kaze-ide/releases/tag/v1.0.2) · [Kaze Language](https://github.com/dedemann18/kaze-language) · [Kaze Core](https://github.com/dedemann18/kaze-core) · [Kaze IDE](https://github.com/dedemann18/kaze-ide)

**Ai programe mai vechi?** Această versiune elimină sintaxa veche. [Vezi ghidul de migrare](https://github.com/dedemann18/kaze-ide/blob/main/MIGRATION.md).

[English](README.md)

**Modificări nesalvate** — Dacă ai modificări nesalvate în orice filă, Kaze cere sistemului Windows să oprească închiderea, repornirea sau deconectarea. Anulează operația în Windows și salvează sau renunță la modificări înainte să încerci din nou. O oprire forțată poate duce la pierderea datelor. După repornire, verifică Ctrl+K → Recover a draft.

Kaze este un limbaj de programare cu un editor pentru Windows, conceput pentru a face codul ușor de citit. Un program este un fișier text cu extensia `.kz` sau `.kaze`. Poți afișa rezultate în consolă, crea aplicații cu ferestre sau compila programe de calcul în fișiere executabile.

## Instalare și actualizare

1. Trimite doar **Kaze-Setup.exe**. Ai nevoie de Windows 10 sau 11 pe 64 de biți și .NET Framework 4.8. Pachetul nu are semnătură digitală. Rulează doar copii din surse de încredere.
2. Salvează proiectele, închide Kaze și pornește instalatorul. Acesta verifică folderul de instalare al utilizatorului curent și aplicația Kaze înregistrată pentru deschiderea fișierelor. Nu poate găsi toate copiile portabile neînregistrate.
3. Confirmă instalarea în `%LOCALAPPDATA%\Programs\Kaze`. Instalatorul adaugă Kaze IDE în meniul Start și înregistrează ambele extensii. Windows poate cere să alegi aplicația implicită. Copia portabilă înregistrată rămâne la locul ei. Pornește noua versiune din Start.
4. Pentru actualizare, rulează un instalator mai nou. Aceeași versiune oferă repararea instalării. Instalatorul refuză revenirea la o versiune mai veche. Funcționează fără internet și nu caută actualizări pe server. Ține proiectele în alt folder. Instalatorul înlocuiește fișierele proprii, inclusiv ghidurile.

## Noutăți în Tempest

**1.0.2** accelerează buclele pentru numere prime și liste, reduce alocările temporare pentru text și fișiere și permite exportul nativ pentru lungimea, egalitatea și concatenarea directă a șirurilor. Vezi [testele](#teste-de-performanță).

**1.0.1** redeschide în ordine fișierele .kaze și .kz salvate, fără să le ruleze. Ultima fereastră închisă stabilește sesiunea următoare. Un dublu clic pe un fișier îl selectează. Închide o filă cu Ctrl+W ca să o excluzi. Fișierele lipsă sunt omise. Consola afișează ultimele mesaje fără semnale sonore și păstrează întregul jurnal pentru salvare.

La prima instalare, **Change** alege folderul în care va fi creat subfolderul Kaze. Rulează din nou instalatorul pentru actualizare, reparare sau **Uninstall Kaze**. Dezinstalarea cere confirmare. Poți elimina și preferințele și memoria cache de compilare. Proiectele, ciornele, istoricul, pachetele și ghidurile modificate rămân pe disc.

În **Ctrl+K** găsești fragmente de cod, proiectarea vizuală a ferestrelor, documentație Markdown din comentarii, pictograme .ico pentru exporturi cu runtime inclus și comenzi Git de citire. Folosește Git doar în proiecte de încredere. **F12** sau Ctrl+clic caută prima declarație în filele deschise. **F2** redenumește identificatorii din filele deschise, inclusiv câmpuri și nume din alte domenii. Verifică rezultatele înainte de salvare. Pentru fișiere de cel mult 500.000 de caractere, Ctrl+Z poate recupera până la zece salvări anterioare din `%LOCALAPPDATA%\Kaze\History` sau `KAZE_HOME\History`. Protejează aceste copii private.

În Preferences poți activa verificarea versiunilor stabile la pornire prin GitHub, din `dedemann18/kaze-ide`. Verificarea necesită o versiune publicată. Actualizările nu se instalează automat.

### Cereri web

Folosește `+ requests` și `set raspuns get("https://example.com/")`. Verifică `raspuns.ok`, `status`, `body` și `headers`. Sunt disponibile și post, put, patch, delete, upload, download și request pentru antete și timp de așteptare. Folosește HTTPS sau HTTP local pe loopback. Redirecționările sunt oprite. Limita răspunsurilor text este 8 MiB. Datele de tip listă sau dicționar se transmit ca JSON. Citește secretele prin env și transmite-le numai serviciului dorit. Pentru execuție în fundal folosește async fn.

Listează pachetele cu `Kaze.exe packages` și actualizează cu `Kaze.exe update shapes.kz`. Versiunea anterioară se salvează separat. Verifică sursa înainte de utilizare.

## Exemple

Deschide **Examples**, scrie numele unui subiect și apasă **Enter** pentru a deschide programul selectat. Apasă **F5** pentru a-l rula. Fiecare previzualizare propune un mic exercițiu. Poți căuta și după numele fișierului sau după un fragment de cod.

| Subiect | Ce poți încerca |
| --- | --- |
| Start here | În **Double it twice**, folosește rezultatul unui apel la următorul apel al funcției. |
| Play | Alege un drum în **River adventure** sau adaugă o întrebare în **Flashcards**. |
| Logic | Compară **First primes** cu **Build a prime test**. |
| Data | Schimbă propoziția în **Count words** și verifică de câte ori apare fiecare cuvânt. |
| Math | Convertește temperaturi sau combină două culori. |
| Projects | Creează un grafic al precipitațiilor sau păstrează o listă de lectură în SQLite. |

Sunt 48 de exemple. Începe cu **Movie tickets** din Examples și apasă F1 pentru a găsi **Learn by doing**, o serie de 12 lecții. Dacă vrei să păstrezi rezultatele lângă program, salvează mai întâi exemplul într-un folder de exerciții. **Save a postcard**, **Plot a week of rain** și **Reading list** creează un fișier text, o imagine PNG și, respectiv, o bază de date SQLite. Dacă folosești arhiva cu exemple, extrage fișierele într-un folder în care poți scrie și deschide `README.md` pentru cuprins.

### Numele versiunilor

Kaze folosește formatul `versiune majoră.versiune minoră.corecție - numele versiunii majore`. Toate versiunile din seria 1.x se numesc **Tempest**.

- O corecție mică schimbă 1.0.0 în **1.0.1 - Tempest**.
- O funcție importantă sau rezolvarea unei erori grave schimbă 1.0.0 în **1.1.0 - Tempest**. Numărul corecției revine la zero.
- Următoarea versiune majoră începe de la **2.0.0** și primește un nume nou.

Modificările care țin doar de documentație nu schimbă versiunea.

Rulează `Kaze.exe --version` pentru a vedea versiunea instalată.

## Completarea codului

Începe să scrii sau apasă Ctrl+Space. Prefixul apare îngroșat, iar completarea într-o nuanță mai discretă. Alege cu ↑ și ↓, acceptă cu Tab sau Enter și închide lista cu Esc. Sugestiile folosesc variabile, funcții, biblioteci și rânduri scrise anterior. Dacă apare Needs, adaugă biblioteca indicată. Caută funcția în Libraries pentru a vedea parametrii și explicația.

## Editorul

Deschide **Examples → First primes** și apasă **F5**. Schimbă numărul de rezultate și rulează din nou. Deschiderea unui fișier sursă nu îl execută. Scrii în stânga și vezi rezultatele în Console. În **Libraries** poți adăuga o bibliotecă și consulta funcțiile ei. **F1** deschide ghidul.

| Acțiune | Taste |
|---|---|
| Fișier nou, deschidere, salvare | Ctrl+N, Ctrl+O, Ctrl+S |
| Salvare sub alt nume | Ctrl+Shift+S |
| Rulare sau oprire | F5 sau Ctrl+Enter |
| Oprire | Esc |
| Căutare comenzi sau file | Ctrl+K |
| Schimbarea sau închiderea filei | Ctrl+Tab, Ctrl+W |

Editorul închide automat parantezele. Tastează paranteza de închidere pentru a trece peste ea. Salvează rezultatele lungi cu butonul Save din consolă înainte de următoarea rulare.

## Primul program

```kaze
>> 2, 4, 6, 8, 10
fn twice(n) {
    return n * 2
}
set ct limit 5
set i from 1 limit {
    print twice(i) endl
}
```

Citește bucla astfel — pentru fiecare i de la unu până la cinci, inclusiv. Scrie fiecare instrucțiune pe un rând separat. Acoladele grupează instrucțiunile. Un comentariu începe cu `>>`. O funcție trimite o valoare înapoi cu `return`. Comanda print afișează valoarea, iar endl trece la rândul următor.

- `set score 0` creează sau modifică o variabilă. `ct` blochează reatribuirea. Folosește `increase score by 2` sau `decrease score`.
- `input name "Nume? " age "Vârsta? "` citește câte o linie pentru fiecare variabilă. Mesajele sunt opționale. Ambele forme de input recunosc automat numerele, true, false și null. Restul rămâne text. Folosește inputText("Cod? ") pentru a păstra zerourile inițiale.
- Pentru calcule ai +, -, *, /, mod și **. Compară cu `is`, ==, !=, <, <=, > sau >=. Combină condițiile cu and, or și not.
- Folosește `if score > 0 { print score }` și opțional `else`. Încearcă `while score > 0 { decrease score }`, `repeat 3 times { print "!" }` sau `i from 5 1 step -1 { print i }`. Comanda break oprește bucla, iar continue trece la pasul următor.

## Liste, vectori, dicționare și pointeri

```kaze
+ lists vectors maps

set items [1, 2]
push(items, 3)
set p &items[0]
set *p 4
print scale(items, 2) endl
set player map()
put(player, "score", 10)
print player["score"] endl
```

Pozițiile încep de la zero. Pointerul p indică primul element, deci scrierea prin el modifică lista. Rezultatul este [8, 4, 6]. Atribuirea unei liste păstrează aceeași listă. Elementele unei liste constante se pot modifica. Parcurge lista cu `item in items { print item endl }`. Dicționarele folosesc chei de tip text. Adaugă o cheie cu put și folosește paranteze pătrate pentru citire sau modificare.

## Fișiere și erori

```kaze
+ files time
try {
    if not fileExists("hello.txt") {
        writeFile("hello.txt", "Kaze")
    }
    wait(250)
    print readFile("hello.txt") endl
} catch problem {
    print problem endl
}
```

Căile relative pornesc din folderul programului salvat sau al aplicației exportate. Filele nesalvate folosesc `%LOCALAPPDATA%\Kaze\Files`. Pentru alte locații folosește căi precum `C:/Docs/notes.txt`. Funcția writeFile înlocuiește conținutul, appendFile adaugă text, readLines întoarce o listă, iar deleteFile șterge definitiv fișierul. Rulează doar programe de încredere. Acestea au drepturile tale de acces în Windows. Funcția wait folosește milisecunde. Înlocuiește apelurile vechi sleep cu wait.

Apasă pe eroarea din consolă ca să ajungi la rândul respectiv. Citește codul evidențiat și sugestia **Try this**. Verifică numele, bibliotecile, valorile lipsă și parantezele. De exemplu, `sqrt(9)` necesită `+ math`. Verifică o condiție cu `assert x > 0` sau semnalează o eroare cu `throw "Oops"`. Blocul catch tratează erorile apărute în timpul rulării.

## Aplicații desktop

```kaze
+ windows
window("Kaze", 320, 140)
button("ok", "Click", 20, 20, 280, 80)
while nextEvent() is "ok" {
    setText("ok", "Hello!")
}
```

Fiecare control primește un identificator, text, coordonatele x și y, lățimea și înălțimea în pixeli. Funcția nextEvent afișează fereastra și așteaptă un clic. Întoarce identificatorul controlului sau text gol la închidere. Poți avea o singură fereastră activă. Încearcă **counter.kaze** și **notes.kaze**. Apasă Ctrl+K → **Export Windows app**. Fișierul EXE include codul sursă și mediul de rulare, necesită .NET Framework 4.8 și funcționează fără editor. Distribuie separat fișierele de date. Folosește textBox și label pentru introducerea și afișarea datelor. Nu include parole în cod.

## Terminal și compilare nativă

```powershell
.\Kaze.exe --info
.\Kaze.exe --run primes.kaze
.\Kaze.exe --native primes.kaze my-primes.exe
.\my-primes.exe
```

Rulează comenzile din folderul care conține Kaze.exe și programul tău. În editor folosește Ctrl+K → **Build native console app**. Pentru acest mod opțional ai nevoie de Clang pentru MinGW x64 pe calculatorul unde compilezi. Selectează clang++.exe când ți se cere, adaugă-l în PATH sau setează KAZE_CXX la calea completă. Instalatorul nu include Clang. Alege un nume nou pentru executabil.

Compilarea nativă traduce în C++ optimizat funcții numerice, bucle, liste, calcule și instrucțiuni de afișare compatibile. Executabilul funcționează fără Kaze sau Clang. Folosește Run pentru pointeri, tipuri dinamice, citire din consolă, acces la fișiere și alte funcții incompatibile. Mediul obișnuit stochează compact listele numerice și folosește instrucțiuni vectoriale când procesorul permite. Listele mixte și pointerii pot ocupa memorie suplimentară.

## Încearcă noutățile din 0.10.0

Deschide **Examples → Team scores** și apasă **F5**. Schimbă bonusul și rulează din nou ca să vezi scorul. În **paint.kaze** poți desena cu mouse-ul. **jobs.kaze** arată cum rulezi o funcție în fundal, iar **totals.kaze** verifică un calcul.

```kaze
fn scor(puncte, bonus = 2) {
    return puncte + bonus, bonus
}
set varsta int 16
varsta += 1
set total, extra scor(7)
print "Ai {varsta} ani și {total} puncte, inclusiv {extra} puncte bonus." endl
```

- Kaze deduce tipul automat. Dacă vrei să îl verifici, scrie `int`, `number`, `text`, `bool`, `list` sau `map` după numele variabilei. Numerele întregi trebuie să fie între −9.007.199.254.740.991 și 9.007.199.254.740.991. Folosește `+=`, `-=`, `*=`, `/=` sau `%=` pentru a modifica o variabilă.
- Poți scrie `{varsta + 1}` într-un mesaj. Pentru acolade obișnuite, scrie `{{` și `}}`. Parametrii cu valori implicite se pun la sfârșit și acceptă valori literale. Mai multe rezultate returnate formează o listă.
- Definește `struct Jucator { nume, puncte }`, creează `set p Jucator("Mira", 7)` și citește `p.puncte`. Definește opțiuni cu `enum Loc { acasa, deplasare }` și alege o ramură cu `match`, ca în **team.kaze**. Structurile sunt dicționare, iar opțiunile sunt nume stocate ca text.
- O funcție `async fn` rulează separat. Transmite valori simple, cum ar fi numere și texte. Citește datele, gestionează variabilele comune și apelează alte funcții proprii din programul principal. Scrie `set job prepare(21)`, apoi `set raspuns await job`. Mesajele apar la `await`. La încheierea programului, Kaze cere oprirea sarcinilor rămase.

### Lucrul cu proiecte

Salvează un fișier auxiliar lângă program și scrie `+ "utilities.kz"` pe un rând separat. Fiecare import pornește din folderul fișierului care îl cere. Fișierele se încarcă o singură dată și împart același spațiu de nume. Salvează fișierele importate înainte de rulare. Bibliotecile se scriu în continuare fără ghilimele, de exemplu `+ math lists`.

Apasă **Ctrl+K** și alege **Install a local package** pentru a copia un modul de încredere format dintr-un singur fișier, precum `shapes.kz`. Scrie `use shapes` pentru a-l încărca. În terminal, instalează-l cu `Kaze.exe install shapes.kz`. Pentru a partaja pachete, setează `KAZE_REGISTRY` la calea absolută a unui folder comun de încredere. Rulează `Kaze.exe publish shapes.kz` pentru a copia fișierul acolo și `Kaze.exe install shapes` pentru instalarea locală. Fișierele existente sunt protejate împotriva suprascrierii. Nu există un registru public, gestionare automată a versiunilor sau descărcări automate.

| Taste | Acțiune |
| --- | --- |
| Ctrl+Shift+O / Ctrl+B | Deschide un folder de proiect sau afișează și ascunde lista de fișiere |
| Ctrl+F / Ctrl+H | Caută sau înlocuiește text exact în fișierul curent sau în toate filele deschise |
| Ctrl+Shift+F / Ctrl+M | Aranjează indentarea sau restrânge și extinde un bloc |
| F9 / F6 / F10 | Pune un punct de oprire în fișierul principal, pornește sau continuă depanarea, avansează un pas și vezi variabilele |
| F7 | Vezi cele 20 de rânduri care consumă cel mai mult timp, inclusiv așteptările, și memoria alocată pe firul principal. În proiecte, rândurile sunt numerotate după combinarea fișierelor |
| Ctrl+, | Schimbă culorile, mărimea textului și salvarea automată la patru secunde pentru fișierul activ salvat anterior |
| Ctrl+K | Caută comenzi, recuperează o ciornă sau exportă o aplicație |

Verificarea automată marchează prima problemă în fișierele editabile de până la 200.000 de caractere. Ține cursorul peste rând pentru ajutor sau peste o funcție pentru parametri. Ciornele sunt stocate în `%LOCALAPPDATA%\Kaze\Recovery` cât timp există modificări nesalvate. Se șterg la închiderea normală. După o oprire neașteptată, alege **Recover a draft**.

### Biblioteci și distribuție

**Libraries** cuprinde 46 de grupuri, inclusiv funcțiile de bază, cu 263 de semnături documentate. Grupurile noi acoperă desenul, tastatura, mouse-ul, sunetul WAV, imaginile, graficele, fizica, matricele, firele de execuție, testarea, expresiile regulate, JSON, HTTPS, sistemul, clipboardul, SQLite, ZIP și terminalul. Pentru SQLite folosește `+ database`. Trimite câte o instrucțiune SQL și o listă de valori pentru marcajele `?`. Rețeaua folosește HTTPS. Tastatura și mouse-ul funcționează în fereastra aplicației tale.

Alege **Export console app** sau rulează `Kaze.exe --build main.kz myapp.exe` pentru un EXE de consolă cu toate funcțiile limbajului. **Export Windows app** creează o aplicație cu fereastră proprie. Ambele includ codul sursă lizibil, cu importurile integrate, și necesită .NET Framework 4.8. Copiază separat fișierele externe. Destinatarul poate rula aplicația fără să instaleze Kaze.

**Build native console app** acceptă un subset de operații numerice. Kaze păstrează până la 16 compilări în `%LOCALAPPDATA%\Kaze\Builds`. Modificarea programului generat, a căii sau a datei compilatorului ori a opțiunilor de compilare declanșează recompilarea. Golește acest folder după alte schimbări ale uneltelor de compilare. `KAZE_HOME` schimbă folderul de bază pentru compilări și pachete. Kaze simplifică unele calcule, inserează direct anumite funcții cu un parametru, elimină instrucțiunile inaccesibile și distribuie automat înmulțirile mari de matrice pe mai multe nuclee. Depanarea și măsurarea performanței încetinesc execuția.


## Teste de performanță

Windows x64, Ryzen 7 7800X3D. **Timp median în milisecunde. Valorile mai mici sunt mai bune.** Ultima coloană arată memoria rezidentă maximă observată în MiB. Am retestat ambele versiuni pe același calculator. Numerele versiunilor din tabel se referă la limbaj.

| Versiune | Prime | Radicali | Listă | Ramuri | Citire | Citire + căutare | Pornire + prime | MiB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| C++ | 1,329 | 0,372 | 0,159 | 0,137 | 0,117 | 0,115 | 27,29 | 5,8 |
| Java | 1,331 | 0,407 | 0,258 | 0,214 | 0,296 | 0,362 | 105,31 | 43,6 |
| C | 1,334 | 0,372 | 0,074 | 0,137 | 0,126 | 0,116 | 23,13 | 5,3 |
| Rust | 1,346 | 0,372 | 0,146 | 0,306 | 0,133 | 0,162 | 32,44 | 5,6 |
| C# | 1,351 | 0,372 | 0,171 | 0,246 | 0,588 | 0,760 | 48,62 | 14,9 |
| TypeScript | 1,366 | 0,370 | 0,237 | 0,289 | 0,319 | 0,293 | 96,24 | 58,0 |
| JavaScript | 1,375 | 0,367 | 0,245 | 0,288 | 0,313 | 0,316 | 69,55 | 42,5 |
| Go | 1,558 | 0,363 | 0,106 | 0,254 | 0,175 | 0,184 | 33,29 | 6,7 |
| **Language 1.0.1** | **2,031** | **0,364** | **0,183** | **0,387** | **0,524** | **1,065** | **109,04** | **25,1** |
| **Core 1.0.1** | **2,033** | **—** | **—** | **0,394** | **—** | **—** | **111,27** | **25,0** |
| Language 1.0.0 | 2,667 | 0,366 | 0,272 | 0,488 | 0,655 | 2,748 | 107,16 | 26,3 |
| Core 1.0.0 | 2,682 | — | — | 0,490 | — | — | 105,75 | 25,8 |
| PHP | 22,509 | 4,399 | 3,146 | 3,821 | 0,142 | 0,134 | 75,63 | 15,9 |
| Python | 29,077 | 8,482 | 4,831 | 6,880 | 0,285 | 0,455 | 82,97 | 13,4 |
| PowerShell | 38,277 | 255,079 | 10,756 | 10,928 | 0,697 | 0,791 | 398,25 | 124,8 |

Am măsurat 45 de execuții după încălzire pentru fiecare dintre primele șase teste. Am numărat numerele prime până la 50.000, am însumat 200.000 de radicali, am creat și însumat o listă de 100.000 de numere, am testat ramuri cu resturi de împărțire în 200.000 de iterații și am citit un fișier de 256 KiB cu și fără căutare de text. Am măsurat separat nouă porniri cu calculul numerelor prime și trei porniri pentru memorie. Liniuțele indică biblioteci indisponibile în Core.

În Language 1.0.1 timpul a scăzut cu 24% pentru numere prime, 33% pentru liste și 61% pentru citire cu căutare. În Core, scăderea a fost de 24% la numere prime și 20% la ramuri. Pornirea unui program de o linie s-a schimbat puțin (Language 81,47 → 81,14 ms, Core 79,78 → 78,74 ms). Pornirea cu calculul numerelor prime a durat mai mult pentru ambele versiuni noi.

În testul separat cu export nativ din IDE 1.0.2, programul a pornit și a terminat în 28,13 ms, față de 27,08 ms în C++, 32,42 ms în Rust și 103,39 ms în Kaze Language. Compilarea a durat 860 ms cu memoria cache goală și 134 ms la reutilizare. Rezultatele depind de program și de calculator. JavaScript și TypeScript folosesc Node.js.

[Teste și metodologie](benchmarks/README.md) · [CSV](benchmarks/results.csv) · [JSON](benchmarks/samples.json)

## Cod sursă și teste

Dezarhivează proiectul pe Windows. Ai nevoie de .NET Framework 4.8, PowerShell și Node.js pentru testele de regresie. Din folderul proiectului rulează

```powershell
.\work\native\build.ps1 -Destination '..\..\outputs\Kaze.exe'
.\work\setup\build.ps1
.\work\setup\build.ps1 -Test
node work/check.js
node work/check-examples.js
.\work\release-tests.ps1
.\outputs\Kaze.exe --run work/packed-tests.kaze
```

Vei obține outputs/Kaze.exe și outputs/Kaze-Setup.exe. Testul instalatorului folosește un folder temporar și un număr de versiune anterior. Editorul se află în work/native/Kaze.cs și Editor.cs. Compiler.cs analizează codul, Runtime.cs și Libraries.cs implementează operațiile, Values.cs gestionează listele, Windows.cs gestionează controalele, iar Native.cs și Console.cpp implementează compilarea nativă. Folosește work/speed.ps1 pentru teste de performanță. Rezultatele depind de calculator și de program. ThirdParty.txt conține licența bibliotecii vectoriale.

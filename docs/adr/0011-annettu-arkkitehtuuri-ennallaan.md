# ADR 0011: Annettu arkkitehtuuri pysyy ennallaan, muutokset omaan tiedostoon

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-10

## Konteksti

Juuren [arkkitehtuuri.md](../../arkkitehtuuri.md) on tehtävän mukana annettu arkkitehtuuri. Se kuvaa ensimmäisen version: backend, säännöt 1–25, ei käyttöliittymää eikä ilmoituksia.

ADR:t 0005–0010 muuttivat tavoitteita ja ratkaisuja, ja muutokset kirjoitettiin suoraan juuren tiedostoon: 37 kohtaa Osissa, Teknologioissa, Kansiorakenteessa, Konventioissa, Kielloissa (6, 7, 11, 12, 13 sekä uudet 14 ja 15), tilakaaviossa, Testeissä, Ei-tavoitteissa ja Valmis-listassa. Tämän jälkeen kukaan ei enää nähnyt, mikä oli annettua ja mikä tämän projektin päätöstä. Annettua vasten ei myöskään voinut arvioida, noudattaako toteutus sitä.

AGENTS.md oli kasvanut samalla tavalla: siinä oli specien tilataulukko ja projektin kuvaus, jotka toistivat specejä ja ADR:iä ja vanhenivat niiden mukana. Kurssin ohjeen mukaan AGENTS.md kertoo vain kolme asiaa: mitä luetaan ensin, mihin ei kosketa ja miten työ tarkistetaan.

## Päätös

1. Juuren arkkitehtuuri.md palautetaan sanasta sanaan annetuksi, eikä sitä muokata. Se on vertailukohta.
2. Kun annettu ei enää päde, muutos kirjataan kahteen paikkaan: ADR kertoo miksi, ja [docs/arkkitehtuuri.md](../arkkitehtuuri.md) kertoo, mitä juuren osiota muutos koskee ja mikä teksti on voimassa. Juuren osio on siellä joko ennallaan, täydennetty tai korvattu.
3. Etusija ristiriidassa:
   1. docs/arkkitehtuuri.md, mutta vain osioissa, jotka sen taulukko nimeää
   2. juuren arkkitehtuuri.md
   3. muut dokumentit.
4. Kiellot ovat docs/arkkitehtuuri.md:ssä kokonaisina (1–15), koska koodi ja dokumentit viittaavat niihin numerolla. Jokaisessa on merkintä *annettu*, *muutettu* tai *uusi*.
5. AGENTS.md tiivistetään kurssin ohjeen mukaiseksi: mitä luetaan ensin, mihin ei kosketa, missä pysähdytään, miten käynnistetään ja tarkistetaan. Specien tila luetaan speceistä, ei AGENTS.md:stä.
6. Tiedosto `kysymyksia vastauksia.txt` on asiakasvierailun alkuperäinen muistiinpano, ja tilaus.md ja havainnot.md perustuvat siihen. Se säilytetään sellaisenaan lähteenä.

## Seuraukset

- ADR:t 0005 ja 0006 sanoivat, että juuren arkkitehtuuri.md päivitetään, ja ADR 0010 viittasi juuren kieltoon 14. Kaikki kolme viittaavat nyt docs/arkkitehtuuri.md:hen.
- Koodin ja dokumenttien viittaukset kieltoihin pysyvät ennallaan, koska numerot eivät muuttuneet. Kiellot 14 ja 15 löytyvät vain docs/arkkitehtuuri.md:stä.
- Annetussa on kohtia, jotka eivät enää pidä paikkaansa, esimerkiksi tilat `CheckedIn` ja `ExpiredNoShow` sekä (!)-merkityt säännöt 10, 11 ja 16. Lukijan pitää aina katsoa docs/arkkitehtuuri.md:n taulukosta, onko osio muuttunut. AGENTS.md:n lukujärjestys ohjaa tähän.
- Uuden muutoksen tekeminen annettuun vaatii ADR:n ja rivin docs/arkkitehtuuri.md:n taulukkoon. Se on hitaampaa kuin suora muokkaus, mutta muutos jää näkyviin.

## Harkitut vaihtoehdot

- **Juuren tiedosto pysyy muutettuna, alkuperäinen arkistoidaan.** Hylätty: AGENTS.md ja tehtävänanto nimeävät juuren tiedoston määrääväksi, ja arkistoitu alkuperäinen jäisi lukematta.
- **Muutokset juuren tiedostoon merkinnöin (esim. "muutettu, ADR 0005").** Hylätty: annettu teksti ei silloinkaan olisi enää sanasta sanaan annettu, eikä sitä voisi verrata alkuperäiseen.
- **docs/arkkitehtuuri.md kokonaisena uutena arkkitehtuurina.** Hylätty: kaksi kokonaista arkkitehtuuria erkanisivat toisistaan, eikä kumpikaan kertoisi, mikä on muuttunut.

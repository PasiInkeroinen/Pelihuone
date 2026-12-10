# Tilaus

## Asiakkaan tilaus

Opiskelijakunta ylläpitää kampuksen pelihuonetta. Siellä on pelitietokoneita ja konsoleita. Nyt varaukset tehdään Discord-kanavalla ja oven paperilapulla. Se ei toimi: sama kone on luvattu kahdelle, joku istuu koneella koko iltapäivän, ja turnauspäivänä tilassa on ihmisiä, jotka "varasivat koneen viime viikolla".

### Tarve asiakkaan sanoin

- Opiskelijan pitää pystyä varaamaan **yksi pelipiste** tietyksi ajaksi.
- Henkilökunnan pitää pystyä järjestämään **tapahtuma**, joka varaa koko tilan.
- Kenen tahansa pitää nähdä, mikä on vapaana **juuri nyt** ja **tänään**.

### Ehdottomat säännöt

1. Samaa pelipistettä ei saa kahdelle samaan aikaan.
2. Tapahtuman aikana ei ole yksittäisvarauksia.
3. Varaus on aukioloaikojen sisällä.
4. Varauksella on yläraja.
5. Varauksen voi perua vain ennen sen alkua.

### Reunaehdot

- Sääntöjen ei pidä olla kiinni tallennustavassa. Ensi vuonna tila laajenee toiselle kampukselle, ja silloin katsotaan uudestaan, mihin data menee.
- Seuraava tekijä ei ole käynyt huoneessa eikä muista tätä keskustelua. Ennen kuin se kirjoittaa ohjelman, sen pitää lukea reposta kieli, säännöt ja niiden paikka, osien rajat ja se, miten repoa käsitellään.

## Tarkentavat kysymykset ja vastaukset

Opettaja vastaa asiakkaan roolissa. Tyhjä vastaus tarkoittaa, että kysymys on vielä auki. Jos vastaus jää saamatta, oletus kirjataan tiedostoon [havainnot.md](havainnot.md) (Avoimet kysymykset ja Oletukset). Kun vastaus on ristiriidassa arkkitehtuurin kanssa, arkkitehtuuri ratkaisee, ja ohitus on kirjattu samaan paikkaan (esim. X1 ja X14).

### Pelipisteet

| # | Kysymys | Vastaus |
|---|---------|---------|
| P1 | Montako pelipistettä tilassa on? | 6 tietokonetta, 1 Nintendo Switch, 1 PS5 ja yksi yhteinen TV, eli 7 pelipistettä (ks. X1). |
| P2 | Mitä tyyppejä pisteet ovat (PC, konsoli)? Varataanko tietty piste vai "mikä tahansa vapaa PC"? | |
| P3 | Voiko pelipisteen poistaa käytöstä (rikki, huolto)? Mitä sen varauksille silloin tapahtuu? | Hajonneesta laitteesta pitää voida tehdä vikailmoitus. Varausten kohtalo on auki. *Jatkokysymys X6.* |

### Aukioloajat

| # | Kysymys | Vastaus |
|---|---------|---------|
| A1 | Mitkä ovat aukioloajat? Ovatko ne samat joka arkipäivä? Entä viikonloput? | Aukioloaika on arkisin 7–16. Viikonloppuisin tila on suljettu, eikä varauksia voi tehdä. |
| A2 | Onko poikkeuspäiviä (lomat, pyhät)? Kuka ne määrittää? | Poikkeuspäivinä (esim. lomat ja pyhät) tila on suljettu. Kuka poikkeuspäivät määrittää, on auki (ks. X15). |
| A3 | Pitääkö varauksen sekä alkaa että päättyä aukioloaikana? | Osittain: "varausten tulee noudattaa kampuksen aukioloaikoja". Tulkinta: koko varaus on aukioloajan sisällä. |

### Varauksen yläraja ja kesto

| # | Kysymys | Vastaus |
|---|---------|---------|
| Y1 | Mikä on yhden varauksen enimmäiskesto? | Enintään 4 h. |
| Y2 | Onko rajoja opiskelijaa kohden: montako varausta päivässä tai viikossa, montako samaan aikaan? | Enintään 4 h vuorokaudessa yhteensä, ja varauksia saa olla useita (ks. X2). Samanaikaisten varausten määrä on auki. |
| Y3 | Kuinka pitkälle etukäteen voi varata? | |
| Y4 | Onko varauksella vähimmäiskesto tai aikayksikkö (esim. 30 min)? | Aikayksikköä ei kovakoodata. Admin muokkaa sitä dashboardilla, esim. 15 min tai enemmän. Vähimmäiskesto on 30 min (ks. X14). |
| Y5 | Voiko varauksen aloittaa heti, kesken alkaneen aikayksikön? | |

### Tunnistautuminen ja roolit

| # | Kysymys | Vastaus |
|---|---------|---------|
| T1 | Miten opiskelija tunnistetaan (opiskelijatunnus, kampuskirjautuminen, sähköposti)? | Opiskelija tunnistetaan Xamk-tunnuksella kirjautumalla. |
| T2 | Miten henkilökunta tunnistetaan? Kuka päättää, kuka on henkilökuntaa? | Henkilökunta on admin (ks. X3). Kuka myöntää admin-oikeudet, on auki. |
| T3 | Näkeekö "kuka tahansa" vapaat pisteet kirjautumatta? Näkyykö varaajan nimi muille? | |

### Tapahtumat

| # | Kysymys | Vastaus |
|---|---------|---------|
| E1 | Mitä tapahtuu, jos joku on jo varannut koneen tapahtuman ajalle? Estetäänkö tapahtuman luonti, perutaanko varaukset, vai ilmoitetaanko varaajalle? | Tapahtuma on etusijalla. Kun admin luo tapahtuman, sen ajalle osuvat varaukset perutaan, ja varaajat saavat ilmoituksen. Lisäksi kaikki muut käyttäjät saavat ilmoituksen tapahtumasta. |
| E2 | Varaako tapahtuma aina koko tilan, vai voiko se varata vain osan pisteistä? | Tapahtuma, esim. turnaus, varaa aina koko huoneen. |
| E3 | Voiko tapahtuma olla aukioloaikojen ulkopuolella? Onko tapahtumalla ylärajaa? | Tapahtumaan pätevät samat varaus- ja perumissäännöt kuin varaukseen, joten se on aukioloaikojen sisällä. 4 h:n enimmäiskesto ei koske tapahtumaa, joten se voi kestää koko päivän (ks. X16). |
| E4 | Voiko tapahtuman perua tai siirtää, ja millä ehdoin? | Tapahtumaan pätevät samat perumissäännöt kuin varaukseen: sen voi perua vain ennen alkua. |

### Peruminen ja muutokset

| # | Kysymys | Vastaus |
|---|---------|---------|
| C1 | Kuka voi perua varauksen: vain varaaja, vai myös henkilökunta? Koskeeko "vain ennen alkua" myös henkilökuntaa? | Varaaja hallitsee omia varauksiaan itse. Admin voi tarvittaessa muuttaa kenen tahansa varauksia. Koskeeko "vain ennen alkua" myös adminia, on auki. |
| C2 | Voiko varausta muokata (siirtää, pidentää), vai pitääkö se perua ja tehdä uusi? | Kyllä, varausta voi muokata ennen sen alkua. Alkanutta varausta ei voi pidentää (ks. X17). |
| C3 | Voiko käynnissä olevan varauksen lopettaa etuajassa, jotta piste vapautuu? | Kyllä, varauksen voi lopettaa kesken, ja piste vapautuu. |
| C4 | Mitä tapahtuu, jos varaaja ei saavu paikalle? | Ei tapahdu mitään. Varaus pysyy voimassa. |

### Aika ja laajeneminen

| # | Kysymys | Vastaus |
|---|---------|---------|
| L1 | Saako varaus alkaa samalla hetkellä, kun edellinen päättyy (esim. 14:00–15:00 ja 15:00–16:00)? | Periaatteessa kyllä: varaus saa alkaa samalla hetkellä, kun edellinen päättyy. Ratkaisutapa mietitään. Ehdotus: aikaväli on puoliavoin [alku, loppu), eli loppuhetki ei kuulu varaukseen. Ks. [domain.md](domain.md). |
| L2 | Onko toisella kampuksella omat pisteet, aukioloajat ja säännöt? Onko opiskelijan yläraja kampuskohtainen vai yhteinen? | |
| L3 | Millä käyttöliittymällä järjestelmää käytetään (web, mobiili, Discord-botti, näyttö ovella)? Kuuluuko se tähän tilaukseen? | Sekä web- että mobiilinäkymä vaaditaan. Sivulla on Discord-linkki. |

### Jatkokysymykset vastausten pohjalta

| # | Kysymys | Vastaus |
|---|---------|---------|
| X1 | Onko yksi TV yhteinen Switchille ja PS5:lle? Jos on, konsolit eivät ole kaksi erillistä pelipistettä vaan yksi ("konsolipiste"). Montako pelipistettä on siis yhteensä: 7 vai 8? | TV on yhteinen. Konsolit muodostavat yhden konsolipisteen, joten pelipisteitä on 7: kuusi PC:tä ja yksi konsolipiste. |
| X2 | Tarkoittaako "max 4h /vrk yksi varaus", että opiskelijalla on yksi varaus päivässä ja se kestää enintään 4 h? Vai saako tehdä useita varauksia, joiden yhteiskesto on enintään 4 h vuorokaudessa? | Yksi varaus kestää enintään 4 h. Varauksia saa olla useita pienempiä, mutta niiden yhteiskesto on enintään 4 h vuorokaudessa. |
| X3 | Mitkä ovat kolme roolia? Ehdotus: vierailija (ei kirjautunut, näkee vapaat), opiskelija (varaa) ja admin (tapahtumat, laitteet, tilastot). Onko "henkilökunta" sama kuin admin? | Roolit ovat vierailija, opiskelija ja admin. Tilauksen "henkilökunta" tarkoittaa adminia. |
| X4 | Mitä ilmoitusjärjestelmä tarkoittaa: ilmoitus sivulla, sähköposti, push-ilmoitus vai Discord? Kuka saa ilmoituksen mistäkin (turnaus kaikille, vikailmoitus adminille, perutusta varauksesta varaajalle)? | Ilmoitukset lähetetään sähköpostilla. |
| X5 | Pelilista: tarvitaanko pelikohtainen tieto siitä, mille alustalle peli on asennettu ja millä tilillä sitä pelataan (oma Steam, Battle.net, koulun tili)? Ylläpitääkö listaa admin? | |
| X6 | Kun laitteesta tehdään vikailmoitus, poistuuko piste varattavista automaattisesti vai vasta, kun admin vahvistaa? Mitä sen tuleville varauksille tapahtuu? | |
| X7 | Toivelista: voiko kuka tahansa kirjautunut lisätä toiveen? Voiko toiveita äänestää? Moderoiko admin? | |
| X8 | Mitä käyttöastetilaston pitää näyttää (esim. varatut tunnit pisteittäin, päivittäin, viikoittain, käyttämättä jääneet varaukset)? | |
| X9 | Lisävaatimukset laajentavat tilausta selvästi. Mikä on pakollista ensimmäisessä versiossa ja mikä voi tulla myöhemmin? | Kaikki lisävaatimukset tehdään kerralla (2026-12-07, [ADR 0005](adr/0005-toinen-versio-kaikki-lisavaatimukset.md)). |
| X10 | Kun konsolipiste varataan, valitaanko samalla konsoli (Switch tai PS5)? Vai saako varaaja käyttää kumpaa tahansa? | Saa käyttää kumpaa tahansa. Varattava kohde on konsolipiste, ei yksittäinen konsoli. |
| X11 | Saako opiskelijalla olla useita tulevia varauksia yhtä aikaa (esim. eri päiville)? | Saa. Opiskelijalla voi olla useita tulevia varauksia eri päiville. Vuorokausiraja 4 h koskee jokaista päivää erikseen. |
| X12 | Kirjautuuko myös admin Xamk-tunnuksella? Miten admin-rooli annetaan (esim. nimetyt tunnukset, Xamkin ryhmä)? | |
| X13 | Kun tapahtuma peruu varauksia, saako opiskelija ne tunnit takaisin saman päivän 4 h kiintiöönsä? | Kyllä. Perutun varauksen tunnit palautuvat opiskelijan saman päivän 4 h kiintiöön. |
| X14 | Ovatko myös muut raja-arvot adminin muokattavissa dashboardilla: vähimmäiskesto (30 min), enimmäiskesto (4 h), päiväkiintiö (4 h) ja aukioloajat (7–16)? | Ei. Kiinteitä rajoja, kuten aukioloaikoja, ei voi muuttaa dashboardilla. Muutosmahdollisuus kuitenkin varataan, jos tarvetta ilmenee: raja-arvot pidetään yhdessä paikassa asetuksina eikä hajallaan koodissa. |
| X15 | Kirjaako admin poikkeuspäivät dashboardille? Mitä jo tehdyille varauksille tapahtuu, jos päivä merkitään jälkikäteen suljetuksi (perutaan ja ilmoitetaan kuten tapahtumassa)? | |
| X16 | Koskeeko varauksen 4 h:n enimmäiskesto myös tapahtumaa? Turnaus voi kestää koko päivän (7–16). | Ei koske. Tapahtuma voi kestää koko aukiolopäivän (7–16). |
| X17 | Voiko varausta muokata vielä sen alettua (esim. pidentää)? Entä tapahtumaa? | Alkanutta varausta ei voi pidentää. Varaaja voi kuitenkin tehdä uuden varauksen, jos kone on vapaana, esim. 30 min:n varauksen perään. Uusi varaus noudattaa normaaleja sääntöjä, myös 4 h:n päiväkiintiötä. |

## Lisävaatimukset

Asiakkaalta tulleet tarkennukset, jotka eivät olleet alkuperäisessä tilauksessa (lähde: [kysymyksia vastauksia.txt](../kysymyksia%20vastauksia.txt)).

### Varaukset

- Varaukset noudattavat kampuksen aukioloaikoja, jotka ovat arkisin 7–16. Viikonloppuisin tila on suljettu (ks. A1).
- Varaus saa alkaa samalla hetkellä, kun edellinen päättyy (ks. L1).
- Opiskelijalla voi olla useita varauksia eri päiville (ks. X11).
- Konsolipisteen varaaja saa käyttää kumpaa tahansa konsolia (ks. X10).
- Varauksen kesto on vähintään 30 min ja enintään 4 h.
- Varauksen aikayksikkö ei ole kovakoodattu. Admin muokkaa sitä dashboardilla, esim. 15 min (ks. Y4).
- Poikkeuspäivinä tila on suljettu (ks. A2).
- Varaaja hallitsee omia varauksiaan. Admin voi tarvittaessa muuttaa kenen tahansa varauksia (ks. C1).
- Varausta voi muokata ennen sen alkua, ja sen voi lopettaa kesken (ks. C2 ja C3).
- Alkanutta varausta ei voi pidentää. Tilalle voi tehdä uuden varauksen heti perään, jos piste on vapaana (ks. X17).
- Jos varaaja ei saavu, mitään ei tapahdu (ks. C4).
- Muut raja-arvot, kuten aukioloajat, ovat kiinteitä. Ne pidetään kuitenkin yhdessä paikassa, jotta niitä voi myöhemmin muuttaa (ks. X14).
- Opiskelijan varausten yhteiskesto on enintään 4 h vuorokaudessa. Varauksia saa olla useita (ks. X2).

### Kalusto

- 6 tietokonetta, 1 Nintendo Switch, 1 PS5 ja 1 TV.
- Konsolit jakavat TV:n, joten ne muodostavat yhden konsolipisteen. Pelipisteitä on yhteensä 7 (ks. X1).
  *Toteutuksessa pelipisteitä on 8: PS5 ja Switch ovat erillisiä pisteitä, jotka jakavat TV:n, koska arkkitehtuuri vaatii Switchin käsikonsolitilan ([ADR 0001](adr/0001-tapahtuma-ja-pelipisteet.md)).*
- Hajonneesta laitteesta voi tehdä vikailmoituksen (ks. X6).

### Käyttäjät ja roolit

- Roolit ovat vierailija, opiskelija ja admin (ks. X3).
- Kirjautuminen tapahtuu Xamk-tunnuksella (ks. T1).
  - **Vierailija** näkee vapaat pisteet ja tiedot tilasta.
  - **Opiskelija** varaa pelipisteitä.
  - **Admin** järjestää tapahtumat, hallinnoi laitteita ja näkee tilastot.

### Ilmoitukset

- Järjestelmässä on ilmoitusjärjestelmä, joka lähettää ilmoitukset sähköpostilla. Esimerkiksi kun admin luo turnauksen, kaikki saavat ilmoituksen (ks. X4).
- Tapahtuma, esim. turnaus, varaa koko huoneen. Siihen pätevät samat varaus- ja perumissäännöt kuin varaukseen, paitsi 4 h:n enimmäiskesto: tapahtuma voi kestää koko päivän (ks. E2–E4 ja X16).
- Tapahtuma on etusijalla. Sen ajalle osuvat varaukset perutaan, ja varaajat saavat ilmoituksen perumisesta (ks. E1).
- Perutun varauksen tunnit palautuvat opiskelijan päiväkiintiöön (ks. X13).
- Kaikki muut käyttäjät saavat ilmoituksen uudesta tapahtumasta (ks. E1).

### Tieto tilasta

- Pelitilan säännöt.
- Mistä tila löytyy, kuva tilasta ja pohjapiirros koneiden sijoittelusta.
- Discord-linkki.
- Mitä pelejä voi pelata, esim. omalla Steam-tilillä kirjautumalla, ja voiko lisätä muita palveluita, kuten Battle.net (ks. X5).

### Admin

- Dashboard, jossa on tilastoja tilan käyttöasteesta (ks. X8).
- Dashboardilla muokataan varausten asetuksia, kuten aikayksikköä (ks. Y4 ja X14).

### Toivelista

- Toivelista, johon käyttäjät voivat kertoa esimerkiksi, mitä pelejä he haluavat (ks. X7).

### Käyttöliittymä

- Xamkin värimaailma.
- Vaalea ja tumma teema.
- Suomi ja englanti.
- Sekä web- että mobiilinäkymä.

## Mitä huoneessa selvitetään

- Huoneen todellinen kalusto: pelipisteiden määrä, tyypit ja tunnisteet (kuvat kansioon [images/](images/)).
- Nykyinen tapa: miten Discord ja paperilappu toimivat ja missä ne pettävät.
- Domainin kieli: mitä sanoja käyttäjät käyttävät (pelipiste, varaus, tapahtuma, aukioloaika …) → [domain.md](domain.md).
- Säännöt tarkkoina invariantteina ja se, missä kukin sääntö valvotaan.
- Vastaukset yllä oleviin kysymyksiin, tai kirjattu oletus siitä, mikä jäi auki.
- Mitä tilaus **ei** kata (ei-tavoitteet) → [arkkitehtuuri.md, Ei-tavoitteet](arkkitehtuuri.md#ei-tavoitteet).

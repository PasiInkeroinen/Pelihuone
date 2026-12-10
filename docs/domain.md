# Domain

Pelihuoneen varausjärjestelmän kieli, säännöt ja niiden paikka. Ristiriidassa ratkaisee arkkitehtuuri: ensin [arkkitehtuuri.md](arkkitehtuuri.md) (muutokset annettuun) niissä osioissa, joita se muuttaa, sitten juuren annettu [arkkitehtuuri.md](../arkkitehtuuri.md). Tehdyt tulkinnat ja oletukset ovat tiedostossa [havainnot.md](havainnot.md).

Säännön perässä oleva **(!)** tarkoittaa, että asiakas ei ole vahvistanut sääntöä. Sen testi kirjoitetaan mutta ohitetaan, eikä sääntöä toteuteta ennen kuin merkki poistetaan ([arkkitehtuuri.md](arkkitehtuuri.md#kiellot), kielto 11). Tällä hetkellä (!)-merkittyjä sääntöjä ei ole.

## Sanasto

Koodissa-sarake on nimi, jota koodi käyttää. Muita sanoja ei käytetä.

| Termi | Merkitys | Koodissa |
|-------|----------|----------|
| Pelihuone | Kampuksen tila, jossa pelipisteet ovat. Omistaa aukioloajat, poikkeuspäivät ja varausasetukset. Tässä versiossa niitä on yksi. | `GameRoom` |
| Pelipiste | Yksi varattava kohde: PC tai konsoli. Tunnistetaan asiakkaan sanalla, esim. `PC-1`, `PS5`, `SWITCH`. | `GamingStation` |
| Alusta | Pelipisteen laji: PC, PS5 tai Switch. | `Platform` |
| Pisteen tila | Onko piste varattavissa: käytössä, huollossa tai poistettu. | `StationStatus` |
| Sijainti | Pelipisteen paikka huoneessa. Tieto pohjapiirrosta varten, ei käytetä säännöissä. | `Position` |
| Yhteinen TV | Huoneen ainoa TV, jota PS5 ja TV-tilassa pelattava Switch käyttävät. Ei ole pelipiste. | (sääntö 17) |
| Käyttötapa | Switch-varauksen tapa: TV:llä tai käsikonsolina. | `SwitchMode` |
| Aukioloaika | Viikonpäiväkohtainen aikaväli, jolloin tila on auki. Viikonloppuna suljettu. | `OpeningHours` |
| Poikkeuspäivä | Päivä, jolloin tila on suljettu (loma, pyhä) tai sillä on poikkeava aukioloaika. | `OpeningException` |
| Varausasetukset | Raja-arvot, joilla säännöt tarkistetaan: aikayksikkö, vähimmäis- ja enimmäiskesto, päiväkiintiö ja varaushorisontti. Luetaan pelihuoneesta, ei kovakoodata. | `BookingPolicy` |
| Aikaväli | Puoliavoin väli [alku, loppu): loppuhetki ei kuulu väliin. 14.00–15.00 ja 15.00–16.00 eivät ole päällekkäiset. | `TimeSlot` |
| Aikayksikkö | Askel, jonka rajoille alku ja loppu osuvat (esim. 15 min). | `BookingPolicy.TimeUnit` |
| Varaus | Yhden käyttäjän oikeus yhteen pelipisteeseen yhden aikavälin ajan. | `Booking` |
| Varauksen tila | Tallennettu tila: voimassa tai peruttu. | `BookingStatus` |
| Tila nyt | Varauksen laskettu tila hetkellä nyt: voimassa, peruttu tai päättynyt. | `BookingState`, `StatusAt(now)` |
| Päättynyt | Laskettu tila: loppuhetki on ohi tai varaus lopetettiin etuajassa. Ei tallenneta. | `StatusAt(now)` → `BookingState.Ended` |
| Peruminen | Varauksen lopettaminen ennen alkua. Kirjaa perujan ja syyn. | `Cancel` |
| Perumisen syy | Varaaja, admin, tapahtuma tai esto. | `CancellationReason` |
| Siirto | Varauksen aikavälin tai pisteen vaihtaminen ennen alkua. | `MoveBooking` |
| Pidennys | Varauksen lopun siirtäminen myöhemmäksi ennen alkua. | `ExtendBooking` |
| Lopetus etuajassa | Käynnissä olevan varauksen päättäminen, jotta piste vapautuu. | `EndEarly` |
| Sallittu toiminto | Toiminto, jonka pyytäjä voi tehdä varaukselle (peru, siirrä, pidennä, lopeta) tai tapahtumalle (peru) nyt. Laskettu (ADR 0010). | `BookingAction`, `RoomEventAction` |
| Tapahtuma | Adminin järjestämä tilaisuus (esim. turnaus), joka varaa koko huoneen. **Ei** `Event`. | `RoomEvent` |
| Päiväkiintiö | Enimmäisaika, jonka käyttäjän varaukset saavat kattaa yhtenä päivänä. Lasketaan aikavälien unionina. | `BookingPolicy.DailyQuota` |
| Käytetty aika | Käyttäjän voimassa olevien varausten aikavälien unionin pituus yhtenä päivänä. Laskettu. | `GetUsedTime` |
| Saatavuus | Mitkä pisteet ovat vapaina nyt tai minä aikoina tänään. Laskettu. | `GetAvailabilityNow`, `GetAvailabilityForDay` |
| Käyttäjä | Kirjautunut henkilö. Näkyy muille vain tunnisteena ja näyttönimenä. | `User` |
| Näyttönimi | Käyttäjän itse valitsema nimi, jonka muut kirjautuneet näkevät. | `User.DisplayName` |
| Rooli | Vierailija (ei kirjautunut), opiskelija tai admin. Tilauksen "henkilökunta" on admin. | `Role` |
| Sähköpostiosoite | Kirjautumisen tunniste. Ei näy missään vastauksessa. | `Email` |
| Sallittu domain | Sähköpostin domain, jolla saa kirjautua (esim. Xamkin domain). | `ISystemSettings.AllowedDomains` |
| Kirjautumiskoodi | Lyhytikäinen kertakäyttöinen koodi, joka lähetetään sähköpostiin. Tallennetaan vain tiivisteenä. | `LoginCode` |
| Laiteistunto | Yhden laitteen kirjautuminen, tunnistetaan satunnaisella istuntotunnisteella. | `DeviceSession` |
| Esto | Adminin asettama aikaväli, jonka ajan käyttäjä ei saa varata. | `Suspension` |
| Huoneen säännöt | Tilan käyttöohjeet, jotka käyttäjä hyväksyy ennen ensimmäistä varausta. | `RoomGuidelines` |
| Peli | Pelattavissa oleva peli. | `Game` |
| Asennus | Tieto siitä, millä alustalla peli on ja millä tilillä sitä pelataan (oma Steam, Battle.net, koulun tili). | `Installation` |
| Pelitoive | Käyttäjän toive pelistä toivelistalle. | `GameRequest` |
| Vikailmoitus | Käyttäjän ilmoitus rikkinäisestä pelipisteestä. Ei muuta pisteen tilaa itsestään. | `FaultReport` |
| Tiedote | Adminin julkaisema uutinen tilasta. | `NewsPost` |
| Kuva | Adminin lataama kuva tilasta tai pohjapiirros. Tallennetaan tietokantaan (ADR 0008). | `RoomImage` |
| Kuvan laji | Kuva tilasta tai pohjapiirros. Pohjapiirroksia on enintään yksi. | `ImageKind` |
| Huonekartta | Käyttöliittymän näkymä, joka piirtää pelipisteet sijaintiensa mukaan pohjapiirroksen päälle. Ei tallenneta. | (spec 010, 013) |
| Kieli | Käyttäjän kieli: suomi tai englanti. Ilmoitus lähetetään tällä kielellä. | `Language` |
| Ilmoitus | Sähköposti, joka kertoo käyttäjälle muutoksesta (uusi tapahtuma, peruttu varaus, esto, vikailmoitus). Tallennetaan jonoon samassa yksikössä kuin muutos. | `Notification` |
| Ilmoituksen laji | Mistä ilmoitus kertoo: tapahtuma järjestetty, tapahtuma peruttu, varaus peruttu, esto, vikailmoitus. | `NotificationKind` |
| Ilmoituksen tila | Odottaa, lähetetty tai epäonnistunut. | `NotificationStatus` |
| Tapahtumailmoitukset | Käyttäjän valinta, saako hän ilmoituksen uusista ja perutuista tapahtumista. Omaa varausta koskeva ilmoitus tulee aina. | `User.WantsEventNotifications` |
| Käyttöaste | Varattu aika suhteessa aukioloaikaan jaksolla, pisteittäin ja päivittäin. Laskettu. | `GetUsage` |
| Sääntövirhe | Säännön hylkäys: tunnus (kebab-case), viesti asiakkaan sanoin ja yksityiskohdat. Paluuarvo, ei poikkeus. | `RuleViolation` |

## Käsitteet

**Pelihuone** on juuri. Se omistaa pelipisteet, aukioloajat, poikkeuspäivät ja varausasetukset. Jokainen sääntö kulkee pelihuoneen kautta, vaikka niitä on nyt vain yksi; toinen kampus on ensi vuonna toinen pelihuone.

**Pelipisteet** ovat kuusi PC:tä (`PC-1`…`PC-6`), `PS5` ja `SWITCH`. PS5 ja Switch ovat erillisiä pelipisteitä, mutta ne jakavat yhden TV:n (sääntö 17). Switchiä voi pelata käsikonsolina, jolloin se ei käytä TV:tä.

**Varaus** kuuluu yhdelle käyttäjälle ja yhdelle pelipisteelle, ja sillä on yksi aikaväli. Tallennettu tila on `Active` tai `Cancelled`. Päättynyt lasketaan hetkestä `now`. Etuajassa lopetetun varauksen loppu siirtyy lopetukseen (sääntö 11). Check-iniä ei ole: jos varaaja ei saavu, varaus pysyy voimassa (C4).

**Tapahtuma** kuuluu pelihuoneelle eikä pelipisteelle: se varaa koko huoneen. Se noudattaa aukioloaikaa ja perumissääntöä, mutta ei varauksen enimmäiskestoa eikä päiväkiintiötä.

**Käyttäjä** kirjautuu sähköpostiin lähetetyllä koodilla. Hänellä on rooli, näyttönimi, laiteistuntoja ja mahdollisesti estoja.

**Sisältö** (pelit, asennukset, pelitoiveet, vikailmoitukset, tiedotteet, huoneen säännöt, kuvat) on tietoa, jonka backend tallentaa ja palauttaa. Se ei vaikuta varaussääntöihin.

**Ilmoitus** syntyy use casessa samassa yksikössä kuin muutos, josta se kertoo, ja lähtee saman pyynnön lopussa (ADR 0007). Se tallentaa vastaanottajan tunnisteen, ei osoitetta.

### Varausasetukset ja oletusarvot

Arvot ovat pelihuoneen asetuksia. Oletukset ovat vain tiedostossa `appsettings.json` ja testien kiinteistöissä, ei koodissa (arkkitehtuuri.md, kielto 9).

| Asetus | Oletus | Lähde |
|--------|--------|-------|
| Aukioloaika | arkisin 7–16, la–su suljettu | tilaus A1 |
| Aikayksikkö | 15 min | tilaus Y4 |
| Vähimmäiskesto | 30 min | tilaus Y4 |
| Enimmäiskesto | 4 h | tilaus Y1 |
| Päiväkiintiö | 4 h | tilaus Y2, X2 |
| Varaushorisontti | 60 pv | oletus (havainnot.md) |
| Kirjautumiskoodin voimassaolo | 10 min | oletus (havainnot.md) |
| Koodin pyyntöraja | 3 koodia / 15 min / osoite | oletus (havainnot.md) |
| Koodin yritysraja | 5 väärää yritystä | oletus (havainnot.md) |
| Laiteistunnon vanheneminen | 24 h ilman käyttöä | oletus (havainnot.md) |
| Ilmoituksen yritysraja | 3 yritystä | oletus (havainnot.md, ADR 0007) |
| Piilokopioryhmän koko | 50 vastaanottajaa | oletus (ADR 0007) |
| Lähetysraja pyyntöä kohden | 500 vastaanottajaa | oletus (ADR 0007) |
| Kuvan enimmäiskoko | 5 Mt | oletus (ADR 0008) |
| Kuvia tilasta enintään | 10 | oletus (ADR 0008) |
| Tilastojakson enimmäispituus | 92 pv | oletus (havainnot.md) |

## Invariantit

Säännön **Paikka** kertoo, missä se valvotaan. Säännöt 1–13 ovat Domainissa, ja ne testataan ilman tallennusta, palvelinta ja kelloa. Säännöt 14–29 tarvitsevat muita varauksia, käyttäjän tietoja tai tallennusta, joten ne ovat use caseissa. Säännöt 30 ja 31 ovat Domainissa, ja use case kutsuu niitä ([arkkitehtuuri.md](arkkitehtuuri.md#osat), Osat).

### Domain: säännöt 1–13

| # | Sääntö | Paikka | Sääntövirhe | Lähde |
|---|--------|--------|-------------|-------|
| 1 | Aikaväli on puoliavoin [alku, loppu), alku on ennen loppua, ja kumpikin osuu aikayksikön rajalle (14.10 hylätään, kun yksikkö on 15 min). | `TimeSlot.Create(start, end, timeUnit)` | `virheellinen-aikavali` | L1, Y4 |
| 2 | Koko aikaväli on saman päivän aukioloajan sisällä. Viikonloppuna ja suljettuna poikkeuspäivänä ei voi varata. | `GameRoom.IsOpen(slot)` | `suljettu` | A1–A3 |
| 3 | Varauksen kesto on vähintään vähimmäiskesto ja enintään enimmäiskesto. | `Booking.Create(..., policy, now)` | `liian-lyhyt`, `liian-pitka` | Y1, Y4 |
| 4 | Varaus alkaa aikaisintaan nyt ja enintään varaushorisontin päässä. Mennyttä aikaa ei voi varata. Aikaisin alku on nyt pyöristettynä ylöspäin aikayksikön rajalle (säännön 1 kanssa; ADR 0010). | `Booking.Create(..., policy, now)`, `BookingPolicy.EarliestStart(now)` | `menneisyydessa`, `liian-kaukana` | Y3 |
| 5 | Varausasetukset ovat johdonmukaiset: aikayksikkö jakaa tunnin tasan (esim. 15, 20, 30 tai 60 min), vähimmäiskesto ≤ enimmäiskesto ≤ päiväkiintiö, ja kestot ovat aikayksikön monikertoja. | `BookingPolicy.Create(...)` | `virheelliset-asetukset` | X14 |
| 6 | Vain käytössä olevan pelipisteen voi varata. Huollossa tai poistettua pistettä ei voi. | `GamingStation.CanBook()` | `piste-ei-kaytossa` | P3 |
| 7 | Switch-varauksella on käyttötapa (TV tai käsikonsoli). PS5-varaus käyttää aina TV:tä. PC-varauksella ei ole käyttötapaa. | `GamingStation.CanBook(mode)` | `virheellinen-kayttotapa` | arkkitehtuuri.md, Valmis |
| 8 | Peruttu varaus ei ole voimassa: se ei varaa pistettä eikä kuluta päiväkiintiötä. | `Booking.IsActive(now)` | – | X13 |
| 9 | Varauksen voi perua vain ennen sen alkua, perui sen kuka tahansa (myös admin). Peruminen kirjaa perujan ja syyn. | `Booking.Cancel(by, reason, now)`, `Booking.CanChange(now)` | `jo-alkanut` | tilaus 5, C1 |
| 10 | *Poistettu.* Check-iniä ja raukeamista ei ole. Jos varaaja ei saavu, varaus pysyy voimassa. Numeroa ei käytetä uudelleen. | – | – | C4, ADR 0005 |
| 11 | Käynnissä olevan varauksen voi lopettaa etuajassa kerran. Piste vapautuu lopetushetkestä, ja loppu siirtyy aikayksikön rajalle ylöspäin. Jo lopetettua ei lopeteta uudelleen. | `Booking.EndEarly(by, now, policy)`, `Booking.CanEndEarly(now)` | `ei-kaynnissa`, `jo-lopetettu` | C3 |
| 12 | Varausta voi siirtää tai pidentää vain ennen sen alkua. Uusi aikaväli tarkistetaan säännöillä 1–7 kuin uusi varaus. Alkanutta varausta ei pidennetä; tilalle tehdään uusi varaus. | `Booking.Move(slot, station, now, policy)`, `Booking.Extend(end, now, policy)`, `Booking.CanChange(now)` | `jo-alkanut` | C2, X17 |
| 13 | Tapahtuman aikaväli noudattaa sääntöjä 1, 2 ja 4. Se saa kestää koko aukiolopäivän (ei enimmäiskestoa), ja sen voi perua vain ennen alkua. | `RoomEvent.Create(...)`, `RoomEvent.Cancel(by, now)`, `RoomEvent.CanCancel(now)` | kuten 1, 2, 4, 9 | E3, E4, X16 |

### Application: säännöt 14–25

| # | Sääntö | Paikka | Sääntövirhe | Lähde |
|---|--------|--------|-------------|-------|
| 14 | Samalla pelipisteellä ei ole kahta voimassa olevaa päällekkäistä varausta. Tarkistus ja tallennus tehdään samassa yksikössä. | `BookStation`, `MoveBooking`, `ExtendBooking` | `paallekkainen-varaus` | tilaus 1 |
| 15 | Tapahtuman aikana ei ole yksittäisvarauksia. | `BookStation`, `MoveBooking`, `ExtendBooking` | `tapahtuma-kaynnissa` | tilaus 2 |
| 16 | Käyttäjän voimassa olevien varausten aikavälien **unioni** samana päivänä on enintään päiväkiintiö. Kaksi päällekkäistä varausta eri pisteille kuluttaa vain yhteisen ajan kerran. Etuajassa lopetettu varaus kuluttaa alusta uuteen loppuunsa (sääntö 11). | `BookStation`, `MoveBooking`, `ExtendBooking`, `GetUsedTime` | `paivakiintio-taynna` | Y2, X2, X11, X13 |
| 17 | Yhteistä TV:tä käyttää kerrallaan vain yksi: PS5-varaus ja TV-tilassa oleva Switch-varaus eivät ole päällekkäin. Switch käsikonsolina ei käytä TV:tä. | `BookStation`, `MoveBooking`, `ExtendBooking` | `tv-varattu` | X1, arkkitehtuuri.md |
| 18 | Tapahtuman luonti peruu sen ajalle osuvat alkamattomat varaukset syyllä *tapahtuma* ja palauttaa ne listana; perutut varaajat saavat ilmoituksen (27). Tapahtumat eivät ole päällekkäin keskenään. Jos ajalle osuu jo alkanut varaus, tapahtuma hylätään. | `OrganizeRoomEvent` | `paallekkainen-tapahtuma`, `alkanut-varaus-tapahtuman-ajalla` | E1, E2 |
| 19 | Estetty käyttäjä ei voi varata eikä siirtää varausta eston aikana. Esto päättyy, kun `now` ohittaa sen lopun; ajastinta ei ole. Eston asettaminen peruu käyttäjän alkamattomat varaukset eston ajalta syyllä *esto*. | `BookStation`, `MoveBooking`, `Suspend` | `kayttaja-estetty` | arkkitehtuuri.md |
| 20 | Rooli rajaa tekemisen: vierailija vain lukee saatavuutta ja tilan tietoja; opiskelija varaa itselleen; admin järjestää tapahtumat, hallinnoi pisteitä, asetuksia, estoja ja rooleja. | jokainen use case (`ICurrentUser`) | `ei-oikeutta` | X3, T2 |
| 21 | Opiskelija hallitsee vain omia varauksiaan. Admin voi perua, siirtää ja pidentää kenen tahansa varausta saman ajan säännöillä (9, 12). | `CancelBooking`, `MoveBooking`, `ExtendBooking`, `EndBookingEarly` | `ei-oikeutta` | C1 |
| 22 | Kirjautumiskoodin saa vain sallitun domainin sähköpostiin. Koodi on kertakäyttöinen ja voimassa voimassaoloajan; tallennetaan vain tiiviste. Uusi koodi mitätöi osoitteen aiemmat. Pyyntöraja: enintään N koodia aikaikkunassa. Yritysraja: M väärää yritystä mitätöi koodin. | `LoginCode.Redeem`, `LoginCode.Supersede` (Domain), `RequestLoginCode`, `LoginWithCode` | `domain-ei-sallittu`, `koodi-virheellinen`, `liian-monta-pyyntoa` | T1, arkkitehtuuri.md |
| 23 | Laiteistunto on voimassa, kunnes käyttäjä kirjautuu ulos tai istunto vanhenee käyttämättömänä; vanheneminen lasketaan `now`-hetkestä. Ensimmäiset adminit tulevat konfiguraatiosta, muut admin antaa. | `LoginWithCode`, `Logout`, `AssignRole` | `istunto-vanhentunut` | T2, X12 |
| 24 | Käyttäjä varaa vasta, kun hänellä on näyttönimi ja hän on hyväksynyt huoneen säännöt (voimassa oleva versio). | `BookStation` | `nayttonimi-puuttuu`, `saannot-hyvaksymatta` | arkkitehtuuri.md |
| 25 | Kirjautumaton näkee vapaat ja varatut ajat mutta ei kenenkään nimeä. Kirjautunut näkee näyttönimen. Kukaan ei näe sähköpostia, koodia eikä tiivistettä. | `GetAvailabilityNow`, `GetAvailabilityForDay`, kaikki vastaukset | – | T3, arkkitehtuuri.md |

### Application: hallinta

| # | Sääntö | Paikka | Sääntövirhe | Lähde |
|---|--------|--------|-------------|-------|
| 26 | Pelipisteen tunnus on yksilöllinen, myös poistettujen kesken. Pistettä, jolla on tulevia tai käynnissä olevia voimassa olevia varauksia, ei poisteta. | `AddStation`, `RemoveStation` | `tunnus-kaytossa`, `pisteella-varauksia` | spec 007 |

### Lisävaatimukset: säännöt 27–31

| # | Sääntö | Paikka | Sääntövirhe | Lähde |
|---|--------|--------|-------------|-------|
| 27 | Muutos, josta ilmoitetaan, tallentaa ilmoitukset samassa yksikössä. Vastaanottajat: **tapahtuma järjestetty** → jokainen käyttäjä, jolla tapahtumailmoitukset ovat päällä, paitsi järjestäjä ja perutut varaajat; **varaus peruttu tapahtuman vuoksi** → varaaja aina; **tapahtuma peruttu** → jokainen käyttäjä, jolla tapahtumailmoitukset ovat päällä, paitsi peruja; **admin perui toisen varauksen** → varaaja; **esto** → estetty käyttäjä (loppu, syy ja perutut varaukset); **vikailmoitus** → jokainen admin paitsi ilmoittaja. Käyttäjä ei saa ilmoitusta omasta toimestaan. | `OrganizeRoomEvent`, `CancelRoomEvent`, `CancelBooking`, `Suspend`, `ReportFault` | – | E1, X4, oletus (havainnot.md) |
| 28 | Ilmoitus lähetetään vasta, kun muutos on tallennettu, vastaanottajan kielellä. Epäonnistunut lähetys yritetään uudelleen enintään yritysrajan verran; sen jälkeen ilmoitus on *epäonnistunut*. Viestissä ei ole vastaanottajien sähköpostiosoitteita (piilokopiot), koodia eikä tiivistettä. | `SendPendingNotifications` (Application), `Notification.MarkSent`, `Notification.MarkFailed` (Domain) | – | ADR 0007 |
| 29 | Käyttöaste lasketaan jaksolle, joka on enintään tilastojakson enimmäispituus: pisteittäin ja päivittäin voimassa olevien varausten aika aukioloajan sisällä jaettuna aukioloajalla. Tapahtumien aika näytetään erikseen. Vain admin. Ei tallenneta. | `GetUsage` | `virheellinen-aikavali`, `ei-oikeutta` | X8, oletus (havainnot.md) |
| 30 | Kuva on JPEG, PNG tai WebP tiedoston alun perusteella ja enintään kuvan enimmäiskoko; kuvateksti on enintään 200 merkkiä. Kuvia tilasta on enintään asetuksen verran. Pohjapiirroksia on yksi: uusi korvaa vanhan. | `RoomImage.Create` (Domain), `UploadImage` (Application) | `virheellinen-kuva`, `kuva-liian-suuri`, `kuvia-liikaa` | ADR 0008 |
| 31 | Käyttäjän kieli on suomi tai englanti, oletus suomi. Kieli koskee ilmoituksia; käyttöliittymä vaihtaa sen samalla, kun käyttäjä vaihtaa näkymän kieltä. | `User.SetLanguage` (Domain), `SetLanguage` (Application) | – | L3, ADR 0006 |

## Käyttäytymiset

- **Varaa** (`BookStation`): säännöt 1–7, 14–17, 19, 20 ja 24. Palauttaa varauksen tai ensimmäisen hylkäävän sääntövirheen.
- **Peru** (`CancelBooking`): säännöt 9, 20 ja 21. Perutun varauksen aika palautuu päiväkiintiöön (8).
- **Siirrä / pidennä** (`MoveBooking`, `ExtendBooking`): sääntö 12, sitten uutena varauksena 1–7 ja 14–17. Varaus itse ei ole päällekkäinen itsensä kanssa.
- **Lopeta etuajassa** (`EndBookingEarly`): säännöt 11, 20 ja 21. Piste vapautuu, ja lopetuksen jälkeinen aika ei kuluta kiintiötä (16).
- **Järjestä tapahtuma** (`OrganizeRoomEvent`): säännöt 13, 18 ja 20. Palauttaa perutut varaukset.
- **Peru tapahtuma** (`CancelRoomEvent`): säännöt 13 ja 20. Tapahtuman perutut varaukset eivät palaa voimaan.
- **Kirjaudu** (`RequestLoginCode`, `LoginWithCode`, `Logout`): säännöt 22 ja 23. Koodi lähetetään heti, ei jonon kautta.
- **Ilmoitukset**: muutos tallentaa ilmoitukset (27), ja `SendPendingNotifications` lähettää ne pyynnön lopussa (28). Admin näkee jonon ja voi lähettää epäonnistuneet uudelleen.
- **Käyttöaste** (`GetUsage`): sääntö 29.
- **Kuvat** (`UploadImage`, `RemoveImage`, `ListImages`): sääntö 30. Admin lataa ja poistaa, kuka tahansa katsoo.
- **Oma tili** (`SetLanguage`, `SetNotificationPreference`): sääntö 31 ja tapahtumailmoitusten valinta.
- **Pisteen hallinta** (`AddStation`, `SetStationStatus`, `RemoveStation`, `MoveStation`): admin. Vikailmoitus ei muuta pisteen tilaa; admin tekee sen.

## Lasketut näkymät

Näitä ei tallenneta. Ne lasketaan joka kysymyksellä tallennetuista varauksista ja hetkestä `now` ([arkkitehtuuri.md](arkkitehtuuri.md#kiellot), kiellot 6 ja 7).

| Näkymä | Mistä lasketaan |
|--------|-----------------|
| Varauksen tila nyt (`StatusAt(now)`) | tallennettu tila + aikaväli + `now` |
| Saatavuus nyt | pisteiden tila + voimassa olevat varaukset + tapahtumat + aukioloaika hetkellä `now` |
| Saatavuus päivälle | sama päivän aukioloajalle aikayksiköittäin sekä aikaisin alku: `now` pyöristettynä ylöspäin aikayksikön rajalle (ADR 0010) |
| Varauksen ja tapahtuman toiminnot (`toiminnot`) | tallennettu tila + aikaväli + `now` (säännöt 9, 11, 12 ja 13: `Booking.CanChange`, `Booking.CanEndEarly`, `RoomEvent.CanCancel`) + pyytäjän rooli (säännöt 20 ja 21) (ADR 0010) |
| Käytetty aika | käyttäjän voimassa olevien varausten aikavälien unioni päivältä |
| Eston voimassaolo | eston aikaväli + `now` |
| Istunnon voimassaolo | viimeinen käyttö + vanhenemisaika + `now` |
| Käyttöaste | voimassa olevat varaukset + tapahtumat + aukioloajat + poikkeuspäivät jaksolta |

## Arvo vai luku

- **Hetki** on `DateTimeOffset` UTC:nä. Varaus tallennetaan hetkinä, joten kesäajan vaihto ei siirrä sitä.
- **Aukioloaika** on paikallista kellonaikaa (`TimeOnly`) viikonpäivälle. Sääntö 2 muuntaa varauksen hetket pelihuoneen aikavyöhykkeeseen ennen vertailua.
- **Päivä** (päiväkiintiö, poikkeuspäivä) on pelihuoneen paikallinen `DateOnly`.
- **Kesto** on `TimeSpan`. Asetukset ovat kestoja, eivät minuuttimääriä koodissa.
- **Pelipisteen tunnus** (`PC-1`) on asiakkaan sana ja merkkijono. Muut entiteetit tunnistetaan `Guid`illa.

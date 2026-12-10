# Havainnot

Mitä asiakasvierailulla nähtiin ja kuultiin, mitkä kysymykset ovat auki ja mitä on oletettu niiden tilalle.

Lähde: vierailulla tehdyt muistiinpanot [kysymyksia vastauksia.txt](../kysymyksia%20vastauksia.txt). Kysymykset ja asiakkaan vastaukset ovat tiedostossa [tilaus.md](tilaus.md). Kuvia huoneesta ei ole tuotu repoon; kansio [images/](images/) on niitä varten.

## Mitä huoneessa nähtiin

Sarake *Mihin vaikuttaa* kertoo, missä havainto on otettu huomioon.

| Havainto huoneessa | Mihin vaikuttaa |
|--------------------|-----------------|
| 6 tietokonetta, 1 Nintendo Switch, 1 PS5 ja yksi TV | Pelipisteet `PC-1`…`PC-6`, `PS5`, `SWITCH`; yhteinen TV on sääntö 17 ([ADR 0001](adr/0001-tapahtuma-ja-pelipisteet.md)) |
| Varausten tulee noudattaa kampuksen aukioloaikoja | Sääntö 2 |
| Varauksen kesto vähintään 30 min, enintään 4 h, ja 4 h vuorokaudessa | Säännöt 3 ja 16 (varausasetukset) |
| Tarvitaan admin; vähintään kolme käyttäjäroolia | Roolit vierailija, opiskelija ja admin (sääntö 20) |
| Hajonneesta laitteesta pitää voida tehdä ilmoitus | Vikailmoitus (`FaultReport`), spec 009; ei muuta pisteen tilaa itsestään |
| Ilmoitusjärjestelmä, esim. turnauksesta kaikille | Sähköposti-ilmoitukset jonosta pyynnön lopussa (säännöt 27 ja 28, spec 011, [ADR 0007](adr/0007-ilmoitukset-jonosta-pyynnon-lopussa.md)) |
| Käyttöliittymä Xamkin väreillä, vaalea ja tumma teema, suomi ja englanti, web- ja mobiilinäkymä | React-käyttöliittymä (spec 010, [ADR 0006](adr/0006-kayttoliittyma-reactilla.md)) |
| Pitää tietää, mitä pelejä voi pelata, esim. omalla Steam-tilillä; laajennettavissa (Battle.net) | Peli ja asennus (`Game`, `Installation`), spec 009 |
| Pelitilan säännöt kerrottava | Huoneen säännöt (`RoomGuidelines`); hyväksyntä ennen varaamista (sääntö 24) |
| Kuvat, mistä tila löytyy, millainen se on, pohjapiirros koneiden sijoittelusta | Kuvat tietokantaan (`RoomImage`, sääntö 30, spec 013, [ADR 0008](adr/0008-kuvat-tietokantaan.md)); huonekartta pisteiden sijainneista |
| Discord-linkki sivulle | `RoomGuidelines.DiscordLink` |
| Adminille statistiikka käyttöasteesta | Käyttöaste (sääntö 29, spec 012) |
| Toivelista, esim. mitä pelejä käyttäjät haluavat | Pelitoive (`GameRequest`), spec 009 |
| Tehtävänanto: "tee tehtävät 01, 02, 03 domainiin saakka" | Tilaaja vastasi X9:ään, että kaikki lisävaatimukset tehdään kerralla. Kaikki osat on toteutettu käyttöliittymää myöten ([ADR 0005](adr/0005-toinen-versio-kaikki-lisavaatimukset.md)). |

## Nykyinen tapa

Varaukset tehdään Discord-kanavalla ja oven paperilapulla. Sama kone luvataan kahdelle, joku istuu koneella koko iltapäivän, ja turnauspäivänä tilassa on ihmisiä, jotka "varasivat koneen viime viikolla" (tilaus).

## Huoneessa selvinneet

- **X9 (2026-12-07):** kaikki lisävaatimukset tehdään kerralla toisessa versiossa ([ADR 0005](adr/0005-toinen-versio-kaikki-lisavaatimukset.md)).
- **C3 ja C4 (2026-12-07):** lopetus etuajassa vahvistettu (sääntö 11). Check-in ja raukeaminen poistettu (sääntö 10), koska saapumatta jäämisestä ei seuraa mitään. Etuajassa lopetettu varaus kuluttaa kiintiötä alusta lopetukseen (sääntö 16).

## Avoimet kysymykset

Kysymykset, joihin asiakas ei ole vastannut tai on vastannut vain osittain (tunnukset kuten [tilaus.md](tilaus.md):ssä). Jokaiselle on tehty oletus, joka on kerrottu tarkemmin kohdassa [Oletukset](#oletukset). Kun asiakas vastaa, vastaus kirjataan tilaus.md:hen ja kohtaan Huoneessa selvinneet, ja oletus poistetaan tai korjataan.

| Kysymys | Mitä on auki | Oletus nyt |
|---------|--------------|------------|
| P2 | Varataanko tietty piste vai "mikä tahansa vapaa PC"? | Aina tietty piste. |
| P3, X6 | Poistaako vikailmoitus pisteen käytöstä? Mitä huoltoon asetetun pisteen varauksille tapahtuu? | Vikailmoitus ei muuta pisteen tilaa. Huoltoon asetetun pisteen varaukset jäävät. |
| A2 | Kuka määrittää poikkeuspäivät? | Admin. |
| Y2 | Montako varausta opiskelijalla saa olla samaan aikaan? | Päällekkäiset varaukset eri pisteille sallitaan. |
| Y3 | Kuinka pitkälle etukäteen voi varata? | 60 pv. |
| Y5 | Voiko varauksen aloittaa kesken alkaneen aikayksikön? | Ei. Varaus alkaa aikayksikön rajalta. |
| T2, X12 | Kuka myöntää admin-oikeudet? Kirjautuuko admin Xamk-tunnuksella? | Ensimmäiset adminit konfiguraatiosta, sitten admin antaa roolin. Admin kirjautuu kuten muut. |
| T3 | Näkeekö kirjautumaton vapaat pisteet? Näkyykö varaajan nimi? | Näkee ajat, ei nimiä (arkkitehtuuri.md, Valmis; sääntö 25). |
| C1 | Koskeeko "vain ennen alkua" myös adminia? | Koskee. |
| X4 | Kuka saa minkäkin ilmoituksen? | Sääntö 27. |
| X5 | Ylläpitääkö pelilistaa admin? Tarvitaanko alusta ja tili? | Admin ylläpitää. Asennus kertoo alustan ja tilin. |
| X7 | Kuka voi lisätä toiveen? Voiko toiveita äänestää? Moderoiko admin? | Kirjautunut lisää. Ei äänestystä eikä moderointia. |
| X8 | Mitä käyttöastetilaston pitää näyttää? | Sääntö 29. |
| X14 | Saako admin muuttaa aukioloaikoja ja kestorajoja? Asiakas: ei, mutta muutosmahdollisuus varataan. | Saa (arkkitehtuuri.md:n mukaan). |
| X15 | Mitä tehdyille varauksille tapahtuu, kun päivä suljetaan jälkikäteen? | Varaukset jäävät. |
| L2 | Toisen kampuksen pisteet, aukioloajat ja kiintiö. | Ei tässä versiossa. |
| – | Xamkin tarkat värikoodit ja logon käyttö. | Stitch-mallin tokenit. |
| – | Mistä osoitteesta ilmoitukset lähtevät, ja kuka vastaa niihin? | Asetus `Pelihuone:Smtp:From`. |
| – | Opiskelijoiden ja henkilökunnan sähköpostien tarkka domain. | `edu.xamk.fi` ja `xamk.fi`. |

## Oletukset

Arkkitehtuuri menee ristiriidoissa tilauksen edelle: juuren annettu [arkkitehtuuri.md](../arkkitehtuuri.md) ja sen muutokset [arkkitehtuuri.md](arkkitehtuuri.md):ssä. Kun arkkitehtuuri ei sano asiasta mitään, noudatetaan tilausta.

### Huone ja pelipisteet

- **Pelipisteitä on 8, ei 7.** PS5 ja Switch ovat erillisiä pelipisteitä, jotka jakavat TV:n (sääntö 17). Switchiä voi pelata käsikonsolina. Tämä ohittaa tilauksen X1- ja X10-vastaukset (yksi konsolipiste). Perustelu: arkkitehtuuri.md, Valmis. → ADR 0001.
- **Varataan aina tietty piste** (P2 auki), ei "mitä tahansa vapaata PC:tä" (spec 001, Ei-tavoitteet).
- **Aukioloajan oletus on arkisin 7–16** (A1). Arkkitehtuuri.md:n kielto 9 mainitsee 7–21 vain esimerkkinä luvusta, jota ei saa kovakoodata.
- **Admin voi muuttaa aukioloaikoja ja kaikkia varausasetuksia** (X14, spec 008). Asiakkaan mukaan vain aikayksikkö on muokattava, mutta muutosmahdollisuus varataan. Annettu arkkitehtuuri nimeää use caset `SetOpeningHours` ja `SetBookingPolicy` (Kansiorakenne) ja vaatii, että uusi arvo otetaan käyttöön ilman uudelleenkäännöstä (Valmis).
- **Admin määrittää poikkeuspäivät** (A2 auki, spec 008).
- **Poikkeuspäivän merkitseminen ei peru varauksia** (X15 auki). Uusia varauksia ei synny suljetulle päivälle.
- **Vikailmoitus ei poista pistettä käytöstä.** Admin asettaa tilan (X6 auki). Huoltoon asetetun pisteen varaukset jäävät ennalleen, kunnes asiakas vastaa. Pistettä, jolla on tulevia varauksia, ei voi poistaa (sääntö 26).
- **Kuvia tilasta on enintään 10, kukin enintään 5 Mt** (ADR 0008).
- **Toista pelihuonetta ei ole tässä versiossa** (L2 auki). Jokainen sääntö kulkee silti pelihuoneen kautta, joten toinen kampus on toinen pelihuone.

### Varaukset ja tapahtumat

- **Varaus alkaa aikayksikön rajalta** (Y5 auki). Kesken alkaneeseen yksikköön ei voi varata. Oletus on yhdessä paikassa, `BookingPolicy.EarliestStart`, ja käyttöliittymä saa aikaisimman alun rajapinnasta (ADR 0010).
- **Opiskelijalla saa olla päällekkäisiä varauksia eri pisteille** (Y2 auki). Kiintiö lasketaan unionina (sääntö 16).
- **Varaushorisontti on 60 pv** (Y3 auki). Asetus.
- **Admin-sääntökin noudattaa "vain ennen alkua"** (C1 auki). Perustelu: arkkitehtuuri.md, Valmis: "perui sen kuka tahansa".
- **Tapahtuma hylätään, jos sen ajalle osuu jo alkanut varaus**, koska alkanutta varausta ei voi perua (sääntö 9).

### Kirjautuminen ja käyttäjät

- **Kirjautuminen tehdään sähköpostiin lähetetyllä koodilla**, ja sallittu domain rajaa käyttäjät Xamkin osoitteisiin. Tämä vastaa tilauksen "Xamk-tunnusta" (T1) ilman kampuksen SSO:ta. Admin kirjautuu samalla tavalla (X12 auki).
- **Sallitut domainit ovat `edu.xamk.fi` ja `xamk.fi`.** Opiskelijoiden ja henkilökunnan osoitteiden tarkka domain pitää vahvistaa Xamkilta.
- **Kirjautumiskoodi on voimassa 10 min**, ja laiteistunto vanhenee 24 h:n käyttämättömyyden jälkeen. Molemmat ovat asetuksia.
- **Koodia voi pyytää 3 kertaa 15 minuutissa osoitetta kohden, ja 5 väärää yritystä mitätöi koodin.** Uusi koodi mitätöi edellisen. Asetuksia (spec 005).
- **Ensimmäinen kirjautuminen luo käyttäjän roolilla opiskelija.** Admin-rooli tulee konfiguraatiosta tai adminilta (spec 008).
- **Ensimmäiset adminit tulevat konfiguraatiosta**, ja admin antaa roolin muille (T2, X12 auki).
- **Kirjautumaton näkee vapaat ja varatut ajat mutta ei kenenkään nimeä**; kirjautunut näkee näyttönimen (T3 auki, sääntö 25). Perustelu: arkkitehtuuri.md, Valmis.
- **Jos huoneen sääntöjä ei ole julkaistu, varaaminen ei vaadi hyväksyntää** (sääntö 24 koskee voimassa olevaa versiota).

### Sisältö, ilmoitukset ja käyttöaste

- **Admin ylläpitää pelilistaa** (X5 auki). Asennus kertoo, millä alustalla peli on ja millä tilillä sitä pelataan (`Installation`).
- **Kuka tahansa kirjautunut voi lisätä pelitoiveen** (X7 auki). Toiveita ei äänestetä eikä moderoida (spec 009).
- **Ilmoitusten vastaanottajat** (X4 auki): uudesta ja perutusta tapahtumasta kaikille, joilla tapahtumailmoitukset ovat päällä; perutusta varauksesta varaajalle aina; estosta estetylle; vikailmoituksesta adminille. Kukaan ei saa ilmoitusta omasta toimestaan (sääntö 27).
- **Tapahtumailmoitukset voi kytkeä pois** omasta tilistä. Omaa varausta tai estoa koskevaa ilmoitusta ei voi kytkeä pois. Perustelu: kaikille lähtevä sähköposti on muuten roskaposti niille, jotka eivät pelaa turnauksia.
- **Ilmoitus yritetään 3 kertaa**, sen jälkeen admin näkee sen epäonnistuneena ja voi lähettää uudelleen (ADR 0007).
- **Ilmoitusten lähettäjä** on asetus `Pelihuone:Smtp:From`, kunnes asiakas kertoo osoitteen.
- **Käyttöaste** (X8 auki): pisteittäin ja päivittäin varattu aika aukioloajasta prosentteina, varausten määrä, perutut syittäin ja tapahtumien tunnit erikseen. Jakso enintään 92 pv (sääntö 29).

### Käyttöliittymä

- **Mobiilinäkymä on sama sovellus kapealla näytöllä** (L3). Natiivisovellusta ei tehdä.
- **Xamkin värit ovat Stitch-mallin tokeneita** yhdessä tiedostossa (`web/src/theme/tokens.css`), kunnes tarkat värikoodit ja logon käyttö saadaan Xamkin graafisesta ohjeistosta.
- **Oletuskieli on suomi.** Selain voi ehdottaa englantia; käyttäjän valinta tallentuu.
- **Kirjautuneen kieli tulee tililtä** (sääntö 31): kirjautuminen vaihtaa käyttöliittymän tilin kieleen, ja kielivalitsin tallentaa valinnan tilille. Vierailijan kieli muistetaan selaimessa.
- **Varattava väli valitaan päivänäkymän tuntiruudukosta** napauttamalla vapaita tuntilohkoja. Alkua ja loppua siirretään rajapinnan aikayksikön verran (`GET asetukset`). Osittain varatusta tunnista valitaan sen vapaa osa. Kuluvasta tunnista valinta alkaa rajapinnan antamasta aikaisimmasta alusta (`aikaisinAlku`), ei selaimen kellosta. Valinta ei tarkista sääntöjä, vaan ne tarkistaa backend (kielto 14, ADR 0010). Spec 010, kriteerit 24, 47 ja 48.
- **Peruminen, lopetus ja poisto vaativat vahvistuksen** dialogissa (Esc peruu). Siirto ja pidennys tehdään varauksen alle avautuvalla lomakkeella.
- **Content-Security-Policy ei salli inline-skriptejä eikä -tyylejä** (`script-src 'self'; style-src 'self'`). Vite ei tuota inline-koodia, ja Reactin tyyliattribuutit asetetaan DOM:n kautta.
- **Vierailijan kirjautumisesta palataan näkymään, josta tultiin** (`/kirjaudu?paluu=…`). Paluu hyväksytään vain saman sovelluksen polkuna (`/…`, ei `//…`), jotta linkillä ei voi ohjata toiselle sivustolle.
- **Käyttöliittymän muotoilu noudattaa juuren `.editorconfig`ia** (CRLF, 4 välilyöntiä): Prettier lukee sen.

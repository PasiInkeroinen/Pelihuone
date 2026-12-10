# Rajapinta

HTTP-rajapinta JSON-muodossa. Reitit ja kentät ovat suomeksi ilman ääkkösiä, ja koodin tunnisteet tulevat [domain.md](domain.md):n Koodissa-sarakkeesta. API ei sisällä sääntöjä: se muuntaa pyynnön komennoksi ja sääntövirheen statuskoodiksi ([arkkitehtuuri.md](../arkkitehtuuri.md), Osat).

## Versio

- Polun alussa on versio: `/api/v1/…`.
- Kentän tai reitin **lisääminen** ei muuta versiota. Kentän poistaminen, uudelleennimeäminen tai merkityksen muutos tarkoittaa uutta versiota (`/api/v2`), ja vanha versio pidetään rinnalla.
- Tietokannan migraatio ja rajapinnan muutos tehdään samassa muutoksessa ja samassa specissä.
- OpenAPI-kuvaus on osoitteessa `/openapi/v1.json` (kehitystilassa).
- **Poikkeus ennen julkaisua (ADR 0005):** v1:stä poistettiin kenttä `armoaika` sekä varauksen tilat `kirjauduttu` ja `rauennut`, koska sääntöä 10 ei ole. Versiota ei nostettu, koska v1:tä ei ole julkaistu.
- Specien 010–015 reitit ja kentät lisättiin v1:een toisessa versiossa (ADR 0005). Lisäys ei muuttanut versiota.

## Tunnistautuminen

- Kirjautunut pyyntö lähettää otsakkeen `Authorization: Bearer <istuntotunniste>` (ADR 0003).
- Ilman otsaketta pyyntö on **vierailijan** pyyntö. Reitti, joka vaatii kirjautumisen, palauttaa 401.
- Roolit: `vierailija`, `opiskelija`, `admin` (sääntö 20).

## Reitit

Sarake *Kuka* kertoo pienimmän roolin: V = vierailija, O = opiskelija, A = admin.

### Kirjautuminen ja oma tili (spec 005)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| POST | `/api/v1/kirjautuminen/koodi` | V | Lähetä kirjautumiskoodi sähköpostiin (sääntö 22). Sallitulle domainille vastaa aina 202, myös tuntemattomalle osoitteelle. |
| POST | `/api/v1/kirjautuminen` | V | Kirjaudu koodilla. Palauttaa istuntotunnisteen. |
| POST | `/api/v1/uloskirjautuminen` | O | Päätä tämä laiteistunto. |
| GET | `/api/v1/oma` | O | Oma tunniste, näyttönimi, rooli ja hyväksytty sääntöversio. |
| PUT | `/api/v1/oma/nayttonimi` | O | Aseta näyttönimi. |
| POST | `/api/v1/oma/saannot-hyvaksytty` | O | Hyväksy huoneen sääntöjen voimassa oleva versio. |
| PUT | `/api/v1/oma/kieli` | O | Aseta ilmoitusten kieli: `fi` tai `en` (spec 011, sääntö 31). |
| PUT | `/api/v1/oma/ilmoitukset` | O | Tapahtumailmoitukset päälle tai pois (spec 011). |

### Varaukset (spec 001, 003, 004, 014)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| POST | `/api/v1/varaukset` | O | Varaa pelipiste (`BookStation`). |
| GET | `/api/v1/varaukset/{id}` | O | Yksi varaus: oma, tai kenen tahansa adminille. |
| GET | `/api/v1/varaukset/omat` | O | Omat tulevat ja käynnissä olevat varaukset, sivutettuna. |
| DELETE | `/api/v1/varaukset/{id}` | O | Peru varaus (`CancelBooking`, sääntö 9). |
| PATCH | `/api/v1/varaukset/{id}` | O | Siirrä tai pidennä ennen alkua (`MoveBooking`, `ExtendBooking`, sääntö 12). |
| POST | `/api/v1/varaukset/{id}/lopetus` | O | Lopeta käynnissä oleva varaus etuajassa (`EndBookingEarly`, sääntö 11, spec 003). |

### Saatavuus (spec 006)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET | `/api/v1/saatavuus/nyt` | V | Jokainen pelipiste ja onko se vapaa juuri nyt. |
| GET | `/api/v1/saatavuus?paiva=2027-01-11` | V | Päivän varatut ja vapaat välit pisteittäin. Adminille ja omalle varaukselle välin tunniste `varaus` (spec 014). |
| GET | `/api/v1/kaytetty-aika?paiva=2027-01-11` | O | Oma käytetty aika ja jäljellä oleva päiväkiintiö. |

### Tapahtumat (spec 002)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| POST | `/api/v1/tapahtumat` | A | Järjestä tapahtuma (`OrganizeRoomEvent`). Palauttaa perutut varaukset. |
| GET | `/api/v1/tapahtumat?alkaen=2027-01-11` | V | Tulevat tapahtumat, sivutettuna. |
| GET | `/api/v1/tapahtumat/{id}` | V | Yksi tapahtuma. |
| DELETE | `/api/v1/tapahtumat/{id}` | A | Peru tapahtuma ennen alkua (`CancelRoomEvent`). |

### Pelipisteet (spec 007)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET | `/api/v1/pelipisteet` | V | Kaikki pelipisteet, niiden alusta, tila ja sijainti. |
| POST | `/api/v1/pelipisteet` | A | Lisää pelipiste. |
| PATCH | `/api/v1/pelipisteet/{tunnus}/tila` | A | Aseta tila: `kaytossa`, `huollossa`. |
| PATCH | `/api/v1/pelipisteet/{tunnus}/sijainti` | A | Siirrä pistettä huoneessa. |
| DELETE | `/api/v1/pelipisteet/{tunnus}` | A | Poista piste käytöstä pysyvästi. |

### Asetukset, käyttäjät ja estot (spec 008, 014)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET | `/api/v1/asetukset` | V | Aukioloajat, poikkeuspäivät ja varausasetukset. |
| PUT | `/api/v1/asetukset/aukioloajat` | A | Aseta viikonpäivien aukioloajat. |
| PUT | `/api/v1/asetukset/poikkeuspaivat/{paiva}` | A | Merkitse poikkeuspäivä. |
| DELETE | `/api/v1/asetukset/poikkeuspaivat/{paiva}` | A | Poista poikkeuspäivä. |
| PUT | `/api/v1/asetukset/varausasetukset` | A | Aseta varausasetukset (sääntö 5). |
| GET | `/api/v1/kayttajat?haku=…` tai `?sahkoposti=…` | A | Hae käyttäjiä näyttönimellä tai osoitteella; osoite ei näy vastauksessa (spec 014). |
| PUT | `/api/v1/kayttajat/{id}/rooli` | A | Anna rooli. |
| GET | `/api/v1/estot` | A | Voimassa olevat estot (spec 014). |
| POST | `/api/v1/estot` | A | Estä käyttäjä aikavälille (sääntö 19). |
| DELETE | `/api/v1/estot/{id}` | A | Poista esto. |

Sallitut sähköpostidomainit eivät ole tässä versiossa rajapinnassa, vaan konfiguraatiota (`Pelihuone:AllowedDomains`; spec 008, Ei-tavoitteet).

### Sisältö (spec 009, 013, 014)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET, PUT | `/api/v1/saannot` | V / A | Huoneen säännöt, sijainti ja Discord-linkki. PUT luo uuden version. |
| GET, POST | `/api/v1/pelit` | V / A | Pelit ja asennukset (alusta, tili). |
| PUT, DELETE | `/api/v1/pelit/{id}` | A | Muokkaa tai poista peli (spec 014). |
| GET, POST | `/api/v1/pelitoiveet` | O | Pelitoiveet. |
| POST | `/api/v1/vikailmoitukset` | O | Ilmoita rikkinäisestä pisteestä. |
| GET | `/api/v1/vikailmoitukset` | A | Vikailmoitukset. |
| GET, POST | `/api/v1/tiedotteet` | V / A | Tiedotteet. |
| DELETE | `/api/v1/tiedotteet/{id}` | A | Poista tiedote (spec 014). |
| GET | `/api/v1/kuvat?laji=tila\|pohjapiirros` | V | Kuvien tiedot ilman tavuja (spec 013). |
| GET | `/api/v1/kuvat/{id}` | V | Kuva tavuina, välimuistiotsakkeet (spec 013). |
| POST | `/api/v1/kuvat` | A | Lataa kuva (multipart: `tiedosto`, `laji`, `kuvateksti`; sääntö 30, spec 013). |
| DELETE | `/api/v1/kuvat/{id}` | A | Poista kuva (spec 013). |

### Kehitys (spec 015)

Vain kehitysympäristössä (`Development`). Muualla molemmat reitit vastaavat 404 `ei-loydy` (ADR 0009).

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET | `/api/v1/kehitys/testikayttajat` | V | Testikäyttäjät: `tunnus`, `nayttonimi`, `rooli`. |
| POST | `/api/v1/kehitys/kirjautuminen` | V | Kirjaudu testikäyttäjänä tunnuksella (`tunnus`) ilman koodia. Vastaus kuten *Kirjautuminen*. |

### Ilmoitukset (spec 011)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET | `/api/v1/ilmoitukset?tila=odottaa\|epaonnistunut\|lahetetty` | A | Ilmoitusjono, sivutettuna (sääntö 28). |
| POST | `/api/v1/ilmoitukset/laheta` | A | Lähetä odottavat ja epäonnistuneet uudelleen (ADR 0007). |

### Käyttöaste (spec 012)

| Metodi | Polku | Kuka | Kuvaus |
|--------|-------|------|--------|
| GET | `/api/v1/kayttoaste?alku=2027-01-11&loppu=2027-01-15` | A | Käyttöaste pisteittäin ja päivittäin (sääntö 29). |

## Kentät

_Kentät kuvataan sanoina, ei koodina._

**Hetki** on ISO 8601 -merkkijono, jossa on aikavyöhyke (`2027-01-11T10:00:00+02:00`). Vastauksessa hetki on UTC:nä (`2027-01-11T08:00:00Z`). **Päivä** on muotoa `2027-01-11`. **Kellonaika** on pelihuoneen paikallista aikaa muodossa `07:00`. **Kesto** on minuutteina kokonaislukuna.

Kenttä, jolla ei ole arvoa, jätetään vastauksesta pois. Esimerkiksi suljetun päivän saatavuudessa ei ole kenttiä `aukeaa` ja `sulkeutuu`.

**Varaa-pyyntö** sisältää pelipisteen tunnuksen (`pelipiste`), alkuhetken (`alku`), loppuhetken (`loppu`) ja Switchille käyttötavan (`kayttotapa`: `tv` tai `kasikonsoli`). Varaajaa ei lähetetä, vaan se on istunnon käyttäjä.

**Varaus-vastaus** sisältää varauksen tunnisteen (`id`), pelipisteen tunnuksen, alku- ja loppuhetken, käyttötavan (vain Switch), tilan hetkellä nyt (`tila`: `voimassa`, `peruttu`, `paattynyt`), varaajan tunnisteen ja näyttönimen (`varaaja`) sekä perutulle perujan roolin ja syyn (`perumisenSyy`: `varaaja`, `admin`, `tapahtuma`, `esto`). Etuajassa lopetetulla on lopetushetki (`lopetettu`), ja sen `loppu` on siirretty aikayksikön rajalle ylöspäin (spec 003). Kenttä `toiminnot` luettelee, mitä pyytäjä voi varaukselle nyt tehdä: `peru`, `siirra` ja `pidenna` ennen alkua (säännöt 9 ja 12) ja `lopeta` käynnissä olevalle, jota ei ole jo lopetettu (sääntö 11). Päättyneellä ja perutulla lista on tyhjä, samoin etuajassa lopetetulla. Varaus-vastaus annetaan vain varaajalle ja adminille (sääntö 21). Käyttöliittymä näyttää painikkeet tämän listan mukaan (ADR 0010). Uuden välin säännöt ja esto tarkistetaan vasta pyynnön yhteydessä.

**Tapahtuma-pyyntö** sisältää nimen (`nimi`), kuvauksen (`kuvaus`), alku- ja loppuhetken.

**Tapahtuma-vastaus** sisältää tunnisteen, nimen, kuvauksen, alku- ja loppuhetken, järjestäjän näyttönimen, pyytäjän sallitut toiminnot (`toiminnot`: `peru` adminille ennen alkua, säännöt 13 ja 20; muille tyhjä; ADR 0010) ja tapahtuman luonnissa listan perutuista varauksista (`perututVaraukset`). Lista sisältää varauksen tunnisteen, pelipisteen, välin ja varaajan tunnisteen. Siitä näkee, kenelle pitäisi ilmoittaa.

**Saatavuus nyt** on lista pelipisteistä. Jokaisella pisteellä on tunnus, alusta, tila, `vapaa` (kyllä/ei), `vapaaAsti` tai `varattuAsti` ja kirjautuneelle varaajan näyttönimi. Kirjautumaton ei näe nimeä (sääntö 25). Jos tapahtuma on käynnissä, mukana on tapahtuman nimi ja loppu.

**Saatavuus päivälle** sisältää päivän aukioloajan ja jokaiselle pisteelle varatut välit (alku, loppu, kirjautuneelle näyttönimi, adminille ja varaajalle itselleen varauksen tunniste `varaus`) sekä tapahtumat. Vapaat välit ovat varattujen välisiä aikoja. Kenttä `aikaisinAlku` on aikaisin hetki, jolloin varaus voi nyt alkaa: palvelimen nyt-hetki pyöristettynä ylöspäin aikayksikön rajalle (säännöt 1 ja 4, ADR 0010). Se on sama jokaiselle päivälle, eikä käyttöliittymä tarjoa sitä aiempaa aikaa.

**Käytetty aika** sisältää päivän, käytetyn ajan minuutteina, päiväkiintiön minuutteina ja jäljellä olevan ajan.

**Koodin pyyntö** sisältää sähköpostiosoitteen (`sahkoposti`). Vastaus 202 sisältää vain viestin (`viesti`) ja voimassaoloajan minuutteina (`voimassaMinuutteina`) ja on sama tunnetulle ja tuntemattomalle osoitteelle. Kun sääntö 22:n pyyntöraja täyttyy, vastaus on 429, ja otsake `Retry-After` kertoo sekunnit.

**Kirjautuminen** sisältää osoitteen (`sahkoposti`) ja koodin (`koodi`). Vastaus sisältää istuntotunnisteen (`istunto`), jota käytetään otsakkeessa `Authorization: Bearer`, sekä käyttäjän (`kayttaja`: `id`, `nayttonimi`, `rooli`).

**Oma tili** sisältää tunnisteen, näyttönimen, roolin (`opiskelija` tai `admin`), hyväksytyn sääntöversion (`hyvaksyttySaantoversio`), voimassa olevan sääntöversion (`voimassaOlevaSaantoversio`), ilmoitusten kielen (`kieli`: `fi` tai `en`) ja tapahtumailmoitusten valinnan (`tapahtumailmoitukset`: kyllä/ei). Näyttönimi asetetaan kentällä `nayttonimi`, kieli kentällä `kieli` ja tapahtumailmoitukset kentällä `tapahtumat` (spec 011).

**Pelipiste** sisältää tunnuksen (`tunnus`, esim. `PC-4`), alustan (`alusta`: `pc`, `ps5` tai `switch`), tilan (`tila`: `kaytossa` tai `huollossa`) ja sijainnin (`sijainti`: `x` sarake ja `y` rivi, molemmat nollasta alkaen). Sijainti puuttuu, kunnes admin merkitsee sen. Lista on tunnuksen mukaan, eikä poistettu piste näy siinä.

**Pelipisteen lisäys** sisältää tunnuksen (1–20 merkkiä) ja alustan. Tunnus on yksilöllinen, myös poistettujen kesken (sääntö 26). Tilan muutos sisältää kentän `tila`, siirto kentät `x` ja `y`. Pistettä, jolla on tulevia tai käynnissä olevia voimassa olevia varauksia, ei poisteta. Huoltoon asettaminen ei peru varauksia.

**Asetukset** sisältävät aukioloajat (`aukioloajat`), poikkeuspäivät (`poikkeuspaivat`) ja varausasetukset (`varausasetukset`):

- Aukioloajat ovat sanakirja, jonka avain on viikonpäivä (`maanantai` … `sunnuntai`) ja arvo avaus- ja sulkemisaika (`aukeaa`, `sulkeutuu`). Päivä, jota ei ole sanakirjassa, on suljettu. PUT korvaa koko viikon samassa muodossa.
- Poikkeuspäivä sisältää päivän (`paiva`) ja poikkeavat ajat (`aukeaa`, `sulkeutuu`). Jos ajat puuttuvat, päivä on suljettu. PUT-pyynnön runko on `{ "aukeaa": "09:00", "sulkeutuu": "12:00" }` tai suljetulle päivälle `{}`.
- Varausasetukset sisältävät aikayksikön (`aikayksikko`), vähimmäiskeston (`vahimmaiskesto`), enimmäiskeston (`enimmaiskesto`) ja päiväkiintiön (`paivakiintio`) minuutteina, varaushorisontin päivinä (`varaushorisonttiPaivina`) PUT vaatii kaikki kentät (sääntö 5). Check-in-armoaikaa ei ole (sääntö 10 poistettu).

Muutos vastaa koko asetuksilla ja vaikuttaa vain uusiin varauksiin. Vanhat varaukset eivät muutu.

**Roolin anto** sisältää roolin (`rooli`: `opiskelija` tai `admin`). Vastaus on kohdekäyttäjän tili samassa muodossa kuin *Oma tili*. Rooli tulee voimaan käyttäjän seuraavassa pyynnössä (sääntö 23).

**Käyttäjähaku** (spec 014) tehdään näyttönimen osalla (`haku`, kirjainkoosta välittämättä) tai sähköpostiosoitteella (`sahkoposti`). Vastaus on sivu käyttäjiä: tunniste, näyttönimi, rooli ja voimassa olevan eston loppu (`estettyAsti`). Osoite ei näy vastauksessa.

**Estolista** (spec 014) sisältää voimassa olevat ja tulevat estot alun mukaan: tunnisteen, käyttäjän (`kayttaja`: `id`, `nayttonimi`), alun, lopun ja syyn.

**Esto-pyyntö** sisältää käyttäjän tunnisteen (`kayttaja`), alku- ja loppuhetken sekä syyn (`syy`). Loppu on tulevaisuudessa. **Esto-vastaus** sisältää tunnisteen, käyttäjän tunnisteen, välin, syyn ja listan perutuista varauksista (`perututVaraukset`) samassa muodossa kuin tapahtumalla. Esto peruu eston ajalle osuvat alkamattomat varaukset syyllä `esto`. Alkanut varaus pysyy voimassa (sääntö 19).

**Säännöt** sisältävät version (`versio`), tekstin (`teksti`), sijainnin (`sijainti`) ja Discord-linkin (`discord`, vain `https`). PUT vaatii tekstin ja luo uuden version, joka pitää hyväksyä ennen seuraavaa varausta (sääntö 24).

**Peli** sisältää tunnisteen, nimen (`nimi`, 1–100 merkkiä), kuvauksen (`kuvaus`) ja asennukset (`asennukset`). Asennuksella on alusta, palvelu (`palvelu`, esim. Steam) ja tieto siitä, pelataanko omalla tilillä vai koulun tilillä (`omaTili`: kyllä/ei). Pelit listataan nimen mukaan. Muokkaus (`PUT`) korvaa nimen, kuvauksen ja asennukset samassa muodossa kuin lisäys.

**Pelitoive** sisältää pelin nimen (`peli`, 1–100 merkkiä) ja perustelun (`perustelu`, enintään 500 merkkiä). Vastauksessa on lisäksi tunniste, toivojan näyttönimi (`toivoja`) ja luontihetki (`luotu`).

**Vikailmoitus** sisältää pelipisteen tunnuksen (`pelipiste`) ja kuvauksen (`kuvaus`, 1–1000 merkkiä). Vastauksessa on lisäksi tunniste, ilmoittajan näyttönimi (`ilmoittaja`) ja luontihetki (`luotu`). Ilmoitus ei muuta pisteen tilaa.

**Tiedote** sisältää otsikon (`otsikko`, 1–150 merkkiä) ja tekstin (`teksti`, 1–5000 merkkiä). Vastauksessa on lisäksi tunniste ja julkaisuhetki (`julkaistu`).

**Ilmoitus** (spec 011) on sähköposti, joka syntyy muutoksesta ja lähtee saman pyynnön lopussa (ADR 0007). Ilmoituksia tuottavat reitit: tapahtuman järjestäminen ja peruminen, varauksen peruminen, esto ja vikailmoitus. Jonon rivissä on tunniste, laji (`laji`: `tapahtuma-jarjestetty`, `tapahtuma-peruttu`, `varaus-peruttu-tapahtuma`, `varaus-peruttu-admin`, `esto`, `vikailmoitus`), tila (`tila`: `odottaa`, `lahetetty`, `epaonnistunut`), yritykset (`yritykset`), luontihetki (`luotu`), aihe (`aihe`) ja vastaanottajan näyttönimi (`vastaanottaja`). Uudelleenlähetys palauttaa lähetettyjen ja epäonnistuneiden määrän (`lahetetty`, `epaonnistui`).

**Kuva** (spec 013, sääntö 30) ladataan lomakkeena (`multipart/form-data`): tiedosto (`tiedosto`, JPEG, PNG tai WebP tiedoston alun perusteella), laji (`laji`: `tila` tai `pohjapiirros`) ja kuvateksti (`kuvateksti`, enintään 200 merkkiä). Kuvan tiedoissa on tunniste, laji, kuvateksti, sisältötyyppi (`tyyppi`), koko tavuina (`koko`), lisäyshetki (`lisatty`) ja osoite (`osoite`), josta tavut haetaan. Tavut jaetaan otsakkeilla `Cache-Control: public, max-age=31536000, immutable` ja `ETag`, koska kuva ei muutu: uusi lataus on uusi kuva. Uusi pohjapiirros korvaa vanhan.

**Käyttöaste** (spec 012, sääntö 29) lasketaan jaksolle `alku`–`loppu`, ja molemmat päivät kuuluvat jaksoon. Vastauksessa on jakso, pisteittäin (`pisteet`: `pelipiste`, `varattu`, `aukiolo`, `kayttoaste`) ja päivittäin (`paivat`: `paiva`, `varattu`, `aukiolo`, `kayttoaste`) varattu aika ja aukioloaika minuutteina, voimassa olevien varausten määrä (`varauksia`), perutut syittäin (`perutut`: `varaaja`, `admin`, `tapahtuma`, `esto`) ja tapahtumien minuutit (`tapahtumat`). Käyttöaste on prosentteina yhden desimaalin tarkkuudella. Päivän käyttöaste on pisteiden varattu aika jaettuna aukioloajalla kertaa pisteiden määrä. Suljetulta päivältä käyttöaste puuttuu. Tapahtuman aika ei ole pisteiden varattua aikaa.

**Käyttäjä** näkyy kaikkialla vain tunnisteena (`id`) ja näyttönimenä (`nayttonimi`). Sähköpostiosoite, kirjautumiskoodi ja tiiviste eivät ole yhdessäkään vastauksessa (kielto 8).

## Virheet

Jokainen virhe palautetaan samassa muodossa:

```json
{
  "syy": "paallekkainen-varaus",
  "viesti": "PC-4 on jo varattu klo 10.00–11.00.",
  "tiedot": { "pelipiste": "PC-4", "alku": "2027-01-11T08:00:00Z", "loppu": "2027-01-11T09:00:00Z" }
}
```

`syy` on [domain.md](domain.md):n sääntövirheen tunnus, `viesti` on asiakkaan sanoin suomeksi ja `tiedot` on sanakirja. Muunnoksen tekee `RuleViolationMapper`.

Tuntematon `/api`-polku palauttaa 404 `ei-loydy` samassa muodossa. Muut polut ovat käyttöliittymän reittejä: API jakaa kansion `wwwroot/` ja palauttaa `index.html`:n, ja jokaisessa vastauksessa on otsakkeet `Content-Security-Policy`, `X-Content-Type-Options: nosniff` ja `Referrer-Policy: no-referrer` (ADR 0006, spec 010 tehtävä 6).

## Statuskoodit

| Koodi | Milloin | Syyt |
|-------|---------|------|
| 200 | Luku tai muutos onnistui. | – |
| 201 | Kohde luotiin: varaus, tapahtuma, pelipiste, esto, peli, pelitoive, vikailmoitus tai tiedote. Otsake `Location` osoittaa siihen. | – |
| 202 | Kirjautumiskoodin pyyntö otettiin vastaan. | – |
| 204 | Peruminen, poisto (pelipiste, poikkeuspäivä, esto) tai uloskirjautuminen onnistui. | – |
| 400 | Pyyntö on rikki: JSON ei jäsenny, kenttä puuttuu, hetkessä ei ole aikavyöhykettä, tuntematon käyttötapa. Sääntöä ei vielä tarkistettu. | `virheellinen-pyynto` |
| 401 | Kirjautuminen puuttuu, istunto on vanhentunut tai koodi on väärä. | `kirjautuminen-puuttuu`, `istunto-vanhentunut`, `koodi-virheellinen` |
| 403 | Roolilla ei ole oikeutta, kohde on toisen käyttäjän, tai käyttäjä on estetty. | `ei-oikeutta`, `kayttaja-estetty`, `domain-ei-sallittu` |
| 404 | Varausta, tapahtumaa, pelipistettä, käyttäjää, estoa tai sääntöjä ei ole. | `ei-loydy` |
| 409 | Pyyntö on ristiriidassa nykytilan kanssa (säännöt 9, 11, 12, 14–18, 26). | `paallekkainen-varaus`, `tapahtuma-kaynnissa`, `paivakiintio-taynna`, `tv-varattu`, `paallekkainen-tapahtuma`, `alkanut-varaus-tapahtuman-ajalla`, `jo-alkanut`, `jo-peruttu`, `tunnus-kaytossa`, `pisteella-varauksia`, `ei-kaynnissa`, `jo-lopetettu`, `kuvia-liikaa` |
| 422 | Pyyntö on muodoltaan oikein, mutta arvo rikkoo sääntöä (säännöt 1–7, 24) tai on rikki (esim. tyhjä nimi, sivu 0). | `virheellinen-aikavali`, `suljettu`, `liian-lyhyt`, `liian-pitka`, `menneisyydessa`, `liian-kaukana`, `virheelliset-asetukset`, `piste-ei-kaytossa`, `virheellinen-kayttotapa`, `nayttonimi-puuttuu`, `saannot-hyvaksymatta`, `virheellinen-arvo`, `virheellinen-kuva`, `kuva-liian-suuri` |
| 429 | Kirjautumiskoodia pyydetään liian tiheään (sääntö 22). Otsake `Retry-After`. | `liian-monta-pyyntoa` |

Ensimmäinen hylkäävä sääntö ratkaisee. Säännöt tarkistetaan numerojärjestyksessä, joten vastaus on aina sama samalle pyynnölle ja tilalle.

## Paginaatio

- Listat (`/varaukset/omat`, `/tapahtumat`, `/pelitoiveet`, `/vikailmoitukset`, `/tiedotteet`, `/kayttajat`, `/ilmoitukset`) sivutetaan parametreilla `sivu` (alkaa 1:stä) ja `koko` (oletus 20, enintään 100).
- Vastaus: `{ "kohteet": [...], "sivu": 1, "koko": 20, "yhteensa": 57 }`.
- Järjestys on kiinteä: varaukset ja tapahtumat alkuhetken mukaan, muut uusin ensin.
- Saatavuus, pelipisteet ja pelit eivät ole sivutettuja. Saatavuus on aina yksi päivä ja yksi huone, ja pisteitä ja pelejä on huoneessa kymmeniä, ei satoja.

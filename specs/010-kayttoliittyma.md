# Spec 010: Käyttöliittymä

## Tarina

Opiskelijana haluan nähdä puhelimella tai koneella, mikä on vapaana, ja varata pisteen muutamalla napautuksella suomeksi tai englanniksi. Vierailijana haluan tiedot tilasta ilman kirjautumista. Adminina haluan hoitaa tapahtumat, pisteet, asetukset, käyttäjät ja sisällön samassa sovelluksessa (L3, Käyttöliittymä).

## Säännöt

Käyttöliittymässä ei ole sääntöjä (kielto 14). Se näyttää rajapinnan vastaukset ja kertoo hylkäyksen syyn.

| Periaate | Paikka |
|----------|--------|
| 20 Rooli rajaa näkyvät toiminnot; backend päättää | valikot ja reitit (`web/src/routes.tsx`) |
| 24 Näyttönimi ja sääntöjen hyväksyntä ennen ensimmäistä varausta | aloitusnäkymä (`views/student/Onboarding.tsx`) |
| 25, 8 Vierailija ei näe nimiä; kukaan ei näe sähköpostia, koodia eikä istuntotunnistetta | kaikki näkymät |
| Kielto 15: sisältö tekstinä, ei HTML:nä | kaikki näkymät |
| ADR 0006: kielet, teemat, yksi osoite, istunto | `i18n/`, `theme/`, `api/` |
| ADR 0010: rajapinnan varatuksi ilmoittamaa aikaa ja aikaisinta alkua (`aikaisinAlku`) aiempaa aikaa ei tarjota; selaimen kello ei rajaa valintaa | päivänäkymä (`views/public/DayView.tsx`, `components/daySlots.ts`) |
| ADR 0010: varauksen ja tapahtuman painikkeet rajapinnan kentästä `toiminnot`; selaimen kello ei päätä niistä | `components/BookingActions.tsx`, `views/admin/AdminEventsView.tsx` |

## Näkymät

| Näkymä | Polku | Kuka | Rajapinta |
|--------|-------|------|-----------|
| Vapaana nyt | `/` | V | `saatavuus/nyt`, `tapahtumat`, `tiedotteet` |
| Päivä | `/paiva/:paiva?piste=` | V | `saatavuus?paiva=`, `asetukset`; kirjautuneelle `varaukset`, `kaytetty-aika` |
| Huonekartta | `/kartta` | V | `pelipisteet`, `saatavuus/nyt`, `kuvat?laji=pohjapiirros` |
| Tietoa tilasta | `/tila` | V | `saannot`, `kuvat` |
| Pelit | `/pelit` | V | `pelit` |
| Tiedotteet | `/tiedotteet` | V | `tiedotteet` |
| Tapahtumat | `/tapahtumat` | V | `tapahtumat` |
| Kirjaudu | `/kirjaudu` | V | `kirjautuminen/koodi`, `kirjautuminen` |
| Aloitus | `/aloitus` | O | `oma/nayttonimi`, `saannot`, `oma/saannot-hyvaksytty` |
| Varaa | `/varaa?piste=&paiva=` | O | ohjaa päivänäkymään, jossa piste on valittuna |
| Omat varaukset | `/omat` | O | `varaukset/omat`, `varaukset/{id}`, `kaytetty-aika` |
| Oma tili | `/oma` | O | `oma`, `oma/nayttonimi`, `oma/kieli`, `oma/ilmoitukset`, `uloskirjautuminen` |
| Pelitoiveet | `/toiveet` | O | `pelitoiveet` |
| Vikailmoitus | `/vikailmoitus` | O | `vikailmoitukset`, `pelipisteet` |
| Hallinta: yleiskuva | `/admin` | A | `kayttoaste`, `ilmoitukset` |
| Hallinta: tapahtumat | `/admin/tapahtumat` | A | `tapahtumat` |
| Hallinta: pelipisteet | `/admin/pelipisteet` | A | `pelipisteet` |
| Hallinta: asetukset | `/admin/asetukset` | A | `asetukset/…` |
| Hallinta: käyttäjät | `/admin/kayttajat` | A | `kayttajat`, `kayttajat/{id}/rooli`, `estot` |
| Hallinta: sisältö | `/admin/sisalto` | A | `saannot`, `pelit`, `tiedotteet`, `kuvat` |
| Hallinta: palaute | `/admin/palaute` | A | `vikailmoitukset`, `pelitoiveet` |

## Lähtötila

Testit ajetaan jsdomissa käsin kirjoitettua `FakeApi`-rajapintaa vasten. Sen tila vastaa spec 001:n lähtötilaa: kello ma 11.1.2027 klo 8.00 (Europe/Helsinki), pisteet `PC-1`…`PC-6`, `PS5` ja `SWITCH`, aukiolo ma–pe 7–16, käyttäjät 123 (`Pelaaja 123`), 456 ja admin 900. Selaimen aikavyöhyke on testeissä `America/New_York`, jotta näkyvä aika todistetusti lasketaan pelihuoneen vyöhykkeessä.

## Hyväksymiskriteerit

### Yleiset

- [x] 1. Sovellus avautuu suomeksi. Kielivalitsin vaihtaa englantiin, ja näkyvät tekstit vaihtuvat (otsikko "Vapaana nyt" → "Available now"). Valinta säilyy uudelleenlatauksessa.
- [x] 2. Kirjautuneen kielen vaihto lähettää `PUT /api/v1/oma/kieli { kieli: "en" }`.
- [x] 3. Järjestelmän tumma asetus avaa tumman teeman (`<html class="dark">`). Valitsin vaihtaa vaaleaan, ja valinta säilyy.
- [x] 4. Kapealla näytöllä (375 px) on alavalikko, leveällä (1280 px) sivuvalikko. Mitään näkymää ei tarvitse vierittää vaakasuunnassa.
- [x] 5. `fi.ts`:llä ja `en.ts`:llä on samat avaimet, ja jokaisella rajapinnan `syy`-tunnuksella on käännös molemmilla kielillä.
- [x] 6. Hylkäys näytetään `syy`-tunnuksen käännöksellä valitulla kielellä (409 `paallekkainen-varaus` → "Piste on jo varattu tälle ajalle." / "This station is already booked for that time."). Tuntemattomalle syylle näytetään rajapinnan `viesti`.
- [x] 7. Hetki 08:00Z näytetään pelihuoneen ajassa: suomeksi "10.00", englanniksi "10:00", vaikka selaimen vyöhyke on toinen.
- [x] 8. Verkkovirhe tai 500 näyttää yleisen virheen ja painikkeen "Yritä uudelleen". Sovellus ei kaadu.
- [x] 9. 401 `istunto-vanhentunut` poistaa istunnon, vie kirjautumiseen ja kirjautumisen jälkeen takaisin samaan näkymään.

### Vierailija

- [x] 10. Vapaana nyt näyttää kahdeksan pistettä: vapaa tai varattu, vapaa asti tai varattu asti, huollossa. Nimiä ei näy.
- [x] 11. Käynnissä oleva tapahtuma näkyy nimellä ja loppuajalla, ja pisteet näkyvät varattuina.
- [x] 12. Päivänäkymässä päivä valitaan napauttamalla viikon päivää (edellinen ja seuraava viikko painikkeilla). Näkymä näyttää aukioloajan tuntiruudukkona: tunnit otsakkeena ja ruudukon viivoina, pisteiden varatut välit, tapahtumat ja huolto oikeilla kohdillaan sekä tämän päivän nykyhetken. Suljettu päivä näyttää "Suljettu".
- [x] 13. Huonekartta näyttää pisteet sijaintiensa mukaan pohjapiirroksen päällä. Piste ilman sijaintia luetellaan kartan alla.
- [x] 14. Tietoa tilasta näyttää säännöt, sijainnin, kuvat ja Discord-linkin. Linkki avautuu uuteen välilehteen (`rel="noopener noreferrer"`).
- [x] 15. Pelit näkyvät asennuksineen: alusta, palvelu ja oma tili tai koulun tili.
- [x] 16. Tiedotteet näkyvät uusin ensin, ja "Näytä lisää" hakee seuraavan sivun.
- [x] 17. Tulevat tapahtumat näkyvät listana.
- [x] 18. Vierailija ei näe varaamista, omia varauksia eikä hallintaa. Vapaan pisteen kohdalla on "Kirjaudu varataksesi".

### Kirjautuminen

- [x] 19. Sähköposti lähettää `POST /api/v1/kirjautuminen/koodi`, ja näkymä pyytää koodin. Koodi lähettää `POST /api/v1/kirjautuminen`, istunto tallentuu, ja käyttäjä palaa näkymään, josta tuli.
- [x] 20. 403 `domain-ei-sallittu` ja 429 `liian-monta-pyyntoa` näytetään käännettyinä; 429:ssä kerrotaan odotusaika otsakkeesta `Retry-After`.
- [x] 21. 401 `koodi-virheellinen` näyttää viestin ja tyhjentää koodikentän.
- [x] 22. Käyttäjä, jolta puuttuu näyttönimi tai sääntöjen hyväksyntä, ohjataan aloitusnäkymään ennen varaamista. Siellä asetetaan näyttönimi, luetaan säännöt ja hyväksytään ne.
- [x] 23. Kirjaudu ulos lähettää `POST /api/v1/uloskirjautuminen`, poistaa istunnon ja näyttää vierailijan näkymän.

### Opiskelija

- [x] 24. Kirjautunut napauttaa vapaata tuntilohkoa, ja lohko valitaan. Viereisen vapaan lohkon napautus jatkaa väliä, ja valinnan reunalohkon napautus lyhentää sitä. Varaa lähettää `POST /api/v1/varaukset`, jossa hetkillä on aikavyöhyke; varaus näkyy ruudukossa ja omissa varauksissa.
- [x] 25. Switchille käyttötapa (TV tai käsikonsoli) on pakollinen valinta. Muilla pisteillä kenttää ei ole.
- [x] 26. Hylkäys (esim. 422 `liian-pitka`, 409 `paivakiintio-taynna`) näytetään valinnan kohdalla, ja valinta säilyy.
- [x] 27. Omat varaukset näyttää tulevat ja käynnissä olevat varaukset sekä päivän käytetyn ajan ja jäljellä olevan kiintiön.
- [x] 28. Alkamattoman varauksen voi perua vahvistuksen jälkeen (`DELETE`), ja se poistuu listasta. Alkaneella varauksella ei ole peru-painiketta.
- [x] 29. Alkamattoman varauksen voi siirtää tai pidentää (`PATCH`), ja lista päivittyy.
- [x] 30. Käynnissä olevan varauksen voi lopettaa etuajassa (`POST …/lopetus`), ja uusi loppu näkyy. Lopetuksen jälkeen lopeta-painiketta ei enää ole (spec 003 kriteeri 12).
- [x] 31. Oma tili: näyttönimen muutos, tapahtumailmoitukset päälle tai pois (`PUT /api/v1/oma/ilmoitukset`), kieli ja teema.
- [x] 32. Pelitoiveen voi lähettää, ja lista näyttää toiveet toivojan näyttönimellä.
- [x] 33. Vikailmoitus: piste valitaan listasta, kuvaus kirjoitetaan, ja 201 näyttää kuittauksen.
- [x] 34. Opiskelija ei näe hallintaa. Suora osoite `/admin` näyttää "Ei oikeutta" -näkymän.

### Admin

- [x] 35. Yleiskuva näyttää valitun jakson käyttöasteen (oletus kuluva viikko) pisteittäin ja päivittäin sekä odottavien ja epäonnistuneiden ilmoitusten määrän. "Lähetä uudelleen" kutsuu `POST /api/v1/ilmoitukset/laheta`.
- [x] 36. Tapahtuman järjestäminen näyttää perutut varaukset (piste ja aika). Tulevan tapahtuman voi perua.
- [x] 37. Pelipisteen voi lisätä, asettaa huoltoon tai käyttöön, sijoittaa kartalle napauttamalla ruutua ja poistaa vahvistuksen jälkeen. 409 `pisteella-varauksia` näytetään.
- [x] 38. Asetuksissa muokataan aukioloaikoja viikonpäivittäin, poikkeuspäiviä ja varausasetuksia. 422 `virheelliset-asetukset` näytetään.
- [x] 39. Käyttäjän voi hakea näyttönimellä tai osoitteella, antaa roolin ja asettaa eston (alku, loppu, syy). Eston perumat varaukset näytetään. Voimassa olevat estot näkyvät listana, ja eston voi poistaa.
- [x] 40. Sisältö: säännöistä julkaistaan uusi versio (huomautus: käyttäjien pitää hyväksyä se), pelejä lisätään, muokataan ja poistetaan, tiedotteita julkaistaan ja poistetaan, ja kuvia ja pohjapiirros ladataan ja poistetaan. 422 `virheellinen-kuva` näytetään.
- [x] 41. Palaute näyttää vikailmoitukset ja pelitoiveet uusin ensin.
- [x] 42. Admin voi avata päivänäkymästä kenen tahansa varauksen ja perua, siirtää tai lopettaa sen.

### Tietosuoja, turvallisuus ja saavutettavuus

- [x] 43. Mikään näkymä ei näytä sähköpostiosoitetta (paitsi kirjautumislomakkeen kenttä), koodia (paitsi koodikenttä) eikä istuntotunnistetta.
- [x] 44. Säännöt, tiedotteet, kuvaukset ja toiveet näytetään tekstinä: `<script>` ei suoritu, ja `<b>` näkyy merkkeinä. Rivinvaihdot säilyvät.
- [x] 45. Istuntotunniste lähetetään vain `/api`-pyynnöissä otsakkeessa `Authorization: Bearer`.
- [x] 46. Jokaisella lomakekentällä on nimiö, kaikki toiminnot toimivat näppäimistöllä, ja pisteen tila kerrotaan tekstinä, ei pelkkänä värinä.

### Tuntiruudukko

- [x] 47. Valinnan alkua ja loppua siirretään aikayksikön verran (±, `GET asetukset`), eikä kellonaikaa kirjoiteta. Kunnes asetukset on haettu, ±-painikkeet ovat pois käytöstä (ADR 0010). Valintapaneeli näyttää pisteen, päivän, välin, keston ja kiintiöstä jäljellä olevan ajan. Paneeli on kiinnitetty näkymän alareunaan, mutta se ei peitä valittua tuntia (tunti vieritetään paneelin yläpuolelle), ja sivun lopussa ruudukon alimmatkin rivit ovat näkyvissä.
- [x] 48. Kokonaan varattu, tapahtuman tai huollon peittämä tunti ei ole valittavissa, eikä myöskään aika ennen rajapinnan antamaa aikaisinta alkua (`aikaisinAlku`, ADR 0010). Osittain varatusta tunnista valitaan sen vapaa osa, ja kuluvasta tunnista valinta alkaa `aikaisinAlku`-hetkestä. Selaimen kello ei rajaa valintaa.
- [x] 49. Kapealla näytöllä (375 px) näytetään yksi piste kerrallaan: pistevalitsin ja tunnit allekkain lohkoina. Leveällä näytöllä (1280 px) kaikki pisteet ovat samassa ruudukossa. Valittu piste säilyy osoitteessa (`?piste=`).

### Painikkeet

- [x] 50. Varauksen painikkeet (peru, siirrä, pidennä, lopeta) ja tapahtuman peru-painike näytetään rajapinnan kentän `toiminnot` mukaan, ei selaimen kellon (ADR 0010). Kun selaimen kello on jo varauksen alun jälkeen mutta rajapinnan ei, varauksella on peru-, siirrä- ja pidennä-painikkeet eikä lopeta-painiketta. Kun rajapinnan kello on alun jälkeen mutta selaimen ei, varauksella on vain lopeta-painike. Hallinnan tapahtumalistassa peru-painike näkyy vain tapahtumalla, jonka `toiminnot` sisältää `peru`.

## Ei-tavoitteet

- Natiivi mobiilisovellus, offline-tila ja push-ilmoitukset.
- Muut kielet kuin suomi ja englanti, muut teemat kuin vaalea ja tumma.
- HTML-editori ja kuvien muokkaus selaimessa.
- Sääntöjen tarkistus selaimessa (kielto 14).
- Palvelinrenderöinti.

## Tehtävät

- [x] 1. Ulkoasu Stitchillä [docs/stitch-kehote.md](../docs/stitch-kehote.md):n mukaan; vienti tai MCP-yhteys, tallennus kansioon `web/design/`.
- [x] 2. `web/`: Vite, React, TypeScript, Tailwind CSS, React Router, Vitest; versiot kiinnitetty `package.json`:ssa.
- [x] 3. `api/`: `schema.ts` generoituna OpenAPI:sta, `client.ts`, `session.ts`, `errors.ts` (`syy` → käännös).
- [x] 4. `i18n/` (fi, en) ja `theme/` (tokenit, vaalea, tumma, järjestelmä).
- [x] 5. Näkymät `views/public/`, `views/student/` ja `views/admin/` taulukon mukaan.
- [x] 6. API: staattiset tiedostot kansiosta `wwwroot/`, paluu `index.html`:ään muille kuin `/api`-poluille, Content-Security-Policy-otsake.
- [x] 7. Testit: `web/tests/FakeApi.ts` ja `spec010-*.test.tsx` kriteerit 1–50 (tuntiruudukko: `spec010-ruudukko.test.tsx`).
- [x] 8. ADR 0010: aikaisin alku rajapinnasta (`aikaisinAlku`) eikä selaimen kellosta; ±-painikkeet pois käytöstä ilman asetuksia; kovakoodattu aikayksikkö pois. Kriteerit 47 ja 48.
- [x] 9. ADR 0010: painikkeet `toiminnot`-kentästä (`BookingActions.tsx`, `AdminEventsView.tsx`); selaimen kello vain nykyhetken viivaan ja omien varausten ryhmittelyyn. Kriteeri 50.

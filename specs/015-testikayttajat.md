# Spec 015: Testikäyttäjät kehitykseen

## Tarina

Kehittäjänä ja asiakkaan testaajana haluan kirjautua yhdellä painalluksella testiopiskelijana tai testiadminina ilman sähköpostikoodia ja nähdä näkymissä valmiiksi esimerkkidataa, jotta voin kokeilla varaamista ja hallintaa omalla koneellani ilman sähköpostipalvelinta ja oikeaa Xamk-osoitetta ([ADR 0009](../docs/adr/0009-testikayttajat-kehitykseen.md)).

## Säännöt

Uusia sääntöjä ei ole. Testikäyttäjä on tavallinen käyttäjä, ja kaikki säännöt koskevat sitä samoin kuin muita.

| Periaate | Paikka |
|----------|--------|
| Testikäyttäjät ovat käytössä vain kehitysympäristössä (`Development`); muualla reitit vastaavat kuin niitä ei olisi | `Program.cs` (API), `SignInAsTestAccount`, `ListTestAccounts` (Application) |
| Testikäyttäjät määritellään vain konfiguraatiossa (`Pelihuone:Kehitys:Testikayttajat` tiedostossa `appsettings.Development.json`) | `TestAccounts` (Application) |
| 25, 8 Testikäyttäjän osoitetta ei näytetä; osoite on varattua `.invalid`-aluetta, joten siihen ei voi lähettää postia eikä sillä voi pyytää koodia | `TestAccount` (Application) |

## Lähtötila

Kuten spec 001:ssä. API käynnistyy kehitysympäristössä, ja konfiguraatiossa on testikäyttäjät:

| Tunnus | Näyttönimi | Rooli |
|--------|------------|-------|
| `opiskelija` | Testiopiskelija | opiskelija |
| `opiskelija2` | Testiopiskelija 2 | opiskelija |
| `admin` | Testiadmin | admin |

## Hyväksymiskriteerit

- [x] 1. `GET /api/v1/kehitys/testikayttajat`. → 200, lista: `tunnus`, `nayttonimi`, `rooli`. Ei sähköpostiosoitetta.
- [x] 2. `POST /api/v1/kehitys/kirjautuminen { "tunnus": "opiskelija" }` ilman koodia. → 200, istuntotunniste ja käyttäjä (`rooli` opiskelija, `nayttonimi` Testiopiskelija), samassa muodossa kuin `POST /api/v1/kirjautuminen`.
- [x] 3. Ensimmäinen kirjautuminen luo käyttäjän, jolla on näyttönimi ja voimassa olevat säännöt hyväksyttyinä, joten testiopiskelija voi varata heti (`POST /api/v1/varaukset` → 201).
- [x] 4. Sama tunnus uudelleen. → sama käyttäjä (sama `id`), uusi istunto. Käyttäjiä ei synny lisää.
- [x] 5. `{ "tunnus": "admin" }`. → `rooli` admin, ja istunnolla onnistuu adminin reitti (`GET /api/v1/kayttajat?haku=Testi` → 200).
- [x] 6. Tuntematon tunnus. → 404 `ei-loydy`. Puuttuva tunnus. → 400 `virheellinen-pyynto`.
- [x] 7. Muu ympäristö kuin `Development` (esim. tuotanto), vaikka konfiguraatiossa olisi testikäyttäjiä. → molemmat reitit 404 `ei-loydy`, eikä käyttäjää synny.
- [x] 8. Testikäyttäjä noudattaa sääntöjä: estetty testiopiskelija ei voi varata (403 `kayttaja-estetty`), ja admin voi vaihtaa sen roolin. Konfiguraation rooli palautuu seuraavassa testikirjautumisessa.
- [x] 9. Käyttöliittymä: kirjautumisnäkymä näyttää testikäyttäjät painikkeina, kun rajapinta listaa ne. Painike kirjaa sisään ja palaa näkymään, josta käyttäjä tuli. Kun reitti vastaa 404, painikkeita ei näy.
- [x] 10. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.
- [x] 11. **Testidata:** `npm run testidata` (kansiossa `web/`, API käynnissä) luo rajapinnan kautta testikäyttäjinä esimerkkidatan: säännöt (jos niitä ei ole) ja niiden hyväksynnän, pelit, tiedotteet, tulevat tapahtumat, testikäyttäjien varaukset tuleville arkipäiville, pelitoiveet, vikailmoitukset, pisteiden sijainnit kartalla, pohjapiirroksen, yhden pisteen huollossa, poikkeuspäivät ja tulevan eston. Päivät lasketaan ajohetkestä.
- [x] 12. Toinen ajo ei luo kaksoiskappaleita. Rajapinnan hylkäämä kohde (esim. täynnä oleva kiintiö tai mennyt aika) ohitetaan ja kerrotaan tulosteessa; ajo ei kaadu.
- [x] 13. Ilman testikäyttäjiä (muu ympäristö kuin `Development`) komento pysähtyy virheeseen eikä muuta mitään.

## Ei-tavoitteet

- Testikäyttäjät tuotannossa tai testauspalvelimella, jonka ympäristö ei ole `Development`.
- Testidata tuotantoon tai tietokannan suora täyttö. Testidata kulkee rajapinnan kautta, joten säännöt pätevät siihenkin.
- Testidatan poisto. Kehityskannan voi poistaa (`pelihuone.db`), ja käynnistys luo sen uudelleen.
- Salasana tai muu kirjautumistapa testikäyttäjälle.

## Tehtävät

- [x] 1. Application: `TestAccount`, `TestAccounts`, `ListTestAccounts`, `SignInAsTestAccount`.
- [x] 2. API: `GET /api/v1/kehitys/testikayttajat`, `POST /api/v1/kehitys/kirjautuminen`; testikäyttäjät luetaan konfiguraatiosta vain kehitysympäristössä, ja käynnistys kirjaa varoituksen. `appsettings.Development.json`, rajapinta.md.
- [x] 3. Käyttöliittymä: testikäyttäjien painikkeet kirjautumisnäkymään.
- [x] 4. Testit: use case -testit, `Spec015TestikayttajatTests` kriteerit 1–8 ja 10, `web/tests/spec015-testikayttajat.test.tsx` kriteeri 9.
- [x] 5. `web/scripts/testidata.ts` (data ja ajo rajapinnan kautta) ja `web/scripts/testidata.mjs` (komento), `npm run testidata`; testi `web/tests/spec015-testidata.test.ts` kriteerit 11–13 FakeApi:a vasten.

# ADR 0009: Testikäyttäjät kehitykseen

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-08

## Konteksti

Kirjautuminen vaatii sallitun domainin sähköpostiosoitteen ja koodin, joka lähetetään sähköpostiin (ADR 0003, spec 005). Kehittäjän koneella koodi menee tiedostoon (`Smtp:PickupDirectory`), ja admin-rooli tulee konfiguraatiosta. Käyttöliittymän kokeilu opiskelijana ja adminina on siksi hidasta, ja asiakkaan testaaja tarvitsisi oikean Xamk-osoitteen. Käyttäjä pyysi testiopiskelijan ja testiadminin, jotka eivät vaadi oikeaa kirjautumista.

## Päätös

1. Kehitysympäristössä (`ASPNETCORE_ENVIRONMENT=Development`) on testikäyttäjiä, joilla kirjaudutaan pelkällä tunnuksella: `POST /api/v1/kehitys/kirjautuminen { "tunnus": "admin" }`. Vastaus on sama kuin koodilla kirjauduttaessa: tavallinen laiteistunto.
2. Testikäyttäjät määritellään konfiguraatiossa (`Pelihuone:Kehitys:Testikayttajat`: tunnus, näyttönimi, rooli) vain tiedostossa `appsettings.Development.json`. API lukee osion vain, kun ympäristö on `Development`. Muussa ympäristössä lista on tyhjä, vaikka konfiguraatiossa olisi testikäyttäjiä, ja reitit vastaavat 404 `ei-loydy` kuin niitä ei olisi.
3. Testikäyttäjä on tavallinen käyttäjä. Ensimmäinen kirjautuminen luo sen näyttönimen ja voimassa olevien sääntöjen hyväksynnän kanssa, ja kaikki säännöt koskevat sitä. Rooli palautuu konfiguraation mukaiseksi jokaisessa testikirjautumisessa.
4. Testikäyttäjän osoite on muotoa `<tunnus>@testikayttaja.invalid`. `.invalid` on varattu alue (RFC 2606), joten osoite ei voi kuulua kenellekään, siihen ei lähde postia, eikä sillä voi pyytää koodia (domain ei ole sallittu).
5. Käyttöliittymä kysyy rajapinnalta, onko testikäyttäjiä (`GET /api/v1/kehitys/testikayttajat`), ja näyttää ne kirjautumisnäkymässä painikkeina. Käyttöliittymässä ei ole omaa kehitystilan lippua.
6. Käynnistys kirjaa varoituksen, kun testikäyttäjät ovat käytössä.
7. Esimerkkidata luodaan komennolla `npm run testidata`, joka kirjautuu testikäyttäjinä ja kutsuu tavallisia reittejä. Backendiin ei tule testidatan koodia, säännöt pätevät dataan, ja komento toimii vain siellä, missä testikäyttäjät ovat (lisätty 2026-12-08).

## Seuraukset

- Kehitys ja asiakkaan testaus eivät tarvitse sähköpostia eikä Xamk-osoitetta.
- Tuotannon turvallisuus nojaa siihen, ettei tuotantoa ajeta `Development`-ympäristössä. Se on jo nyt edellytys, koska `Development` jakaa myös OpenAPI-kuvauksen. Käynnistyksen varoitus näkyy lokissa.
- Tuotannossa kirjautumisnäkymä tekee yhden 404-pyynnön, josta ei näy mitään.

## Harkitut vaihtoehdot

- **Kiinteät istuntotunnisteet testikäyttäjille tietokantaan.** Hylätty: tunniste olisi lähdekoodissa ja toimisi myös tietokannan kopiossa toisessa ympäristössä.
- **Koodin näyttäminen kehityksessä vastauksessa tai lokissa.** Hylätty: rikkoisi kiellon 8 (koodia ei palauteta eikä lokiteta), ja kirjautuminen vaatisi silti osoitteen ja koodin kirjoittamisen.
- **Testidata käynnistyksessä tai tietokantaan suoraan.** Hylätty: ohittaisi säännöt ja use caset (kielto 4), ja data voisi olla ristiriidassa sääntöjen kanssa.
- **Käyttöliittymän kehitystilan lippu (`import.meta.env.DEV`).** Hylätty: API:n jakama käännetty käyttöliittymä ei olisi kehitystilassa, vaikka API olisi. Rajapinta tietää ympäristön.

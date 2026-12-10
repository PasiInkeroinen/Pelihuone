# Spec 009: Sisältö – säännöt, pelit, toiveet, vikailmoitukset ja tiedotteet

## Tarina

Vierailijana haluan lukea pelitilan säännöt, sijainnin, Discord-linkin, pelattavat pelit ja tiedotteet. Kirjautuneena haluan toivoa pelejä ja ilmoittaa rikkinäisestä laitteesta. Adminina haluan ylläpitää näitä tietoja (tilaus, Tieto tilasta, Toivelista, X5, X6, X7).

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 20 Vierailija lukee; kirjautunut toivoo ja ilmoittaa vian; admin ylläpitää | kaikki tämän specin use caset (Application) |
| 24 Sääntöjen uusi versio pitää hyväksyä ennen varaamista | `UpdateGuidelines` (Application), `BookStation` |
| 25 Toivoja ja ilmoittaja näkyvät vain näyttönimenä | `ListGameRequests`, `ListFaultReports` (Application) |
| – Vikailmoitus ei muuta pisteen tilaa | `ReportFault` (Application, havainnot.md) |

## Lähtötila

Kuten spec 001:ssä (säännöt versio 1).

## Hyväksymiskriteerit

### Säännöt ja tiedot tilasta

- [x] 1. `GET /api/v1/saannot` vierailijana. → 200: `versio`, `teksti`, `sijainti` ja `discord`.
- [x] 2. 900: `PUT /api/v1/saannot { teksti, sijainti, discord: "https://discord.gg/pelihuone" }`. → 200, versio 2. 123 varaa → 422 `saannot-hyvaksymatta`.
- [x] 3. Discord-linkki `http://…`. → 422 `virheellinen-arvo`.
- [x] 4. 123 muuttaa sääntöjä. → 403 `ei-oikeutta`.

### Pelit

- [x] 5. 900: `POST /api/v1/pelit { nimi: "Counter-Strike 2", asennukset: [{ alusta: "pc", palvelu: "Steam", omaTili: true }] }`. → 201.
- [x] 6. `GET /api/v1/pelit` vierailijana. → peli asennuksineen nimen mukaan.
- [x] 7. Tyhjä nimi. → 422 `virheellinen-arvo`.
- [x] 8. 123 lisää pelin. → 403 `ei-oikeutta`.

### Toivelista

- [x] 9. 123: `POST /api/v1/pelitoiveet { peli: "Rocket League", perustelu: "…" }`. → 201. `GET /api/v1/pelitoiveet` → toive ja toivojan näyttönimi `Pelaaja 123`.
- [x] 10. Vierailija toivoo. → 401 `kirjautuminen-puuttuu`.
- [x] 11. Tyhjä toive. → 422 `virheellinen-arvo`.

### Vikailmoitukset

- [x] 12. 123: `POST /api/v1/vikailmoitukset { pelipiste: "PC-4", kuvaus: "Näppäimistö ei toimi" }`. → 201. PC-4:n tila pysyy `kaytossa`.
- [x] 13. Tuntematon piste. → 404 `ei-loydy`.
- [x] 14. `GET /api/v1/vikailmoitukset` adminina → ilmoitus ja ilmoittajan näyttönimi. Opiskelijana → 403 `ei-oikeutta`.

### Tiedotteet

- [x] 15. 900: `POST /api/v1/tiedotteet { otsikko, teksti }` kahdesti. → 201. `GET /api/v1/tiedotteet` vierailijana → uusin ensin.
- [x] 16. 123 julkaisee tiedotteen. → 403 `ei-oikeutta`.
- [x] 17. Sivutus: `?sivu=2&koko=1` palauttaa vanhemman tiedotteen, ja `yhteensa` on 2.

### Tietosuoja

- [x] 18. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.

## Ei-tavoitteet

- Kuvat tilasta ja pohjapiirroksen tiedosto. Ne toteuttaa spec 013.
- Toiveiden äänestys ja moderointi (X7 auki).
- Vikailmoituksen käsittelyn tila ([docs/arkkitehtuuri.md](../docs/arkkitehtuuri.md#ei-tavoitteet), Ei-tavoitteet). Ilmoituksen adminille toteuttaa spec 011.
- HTML-editori ja kieliversiot.

## Tehtävät

- [x] 1. Domain: `Game`, `Installation`, `GameRequest`, `FaultReport`, `NewsPost` ja portti `ICatalogRepository`.
- [x] 2. Application: `GetGuidelines`, `UpdateGuidelines`, `ListGames`, `AddGame`, `RequestGame`, `ListGameRequests`, `ReportFault`, `ListFaultReports`, `PublishNews` ja `ListNews`.
- [x] 3. Infrastructure: taulut ja migraatio `Sisalto`.
- [x] 4. API: `ContentController`.
- [x] 5. `Api.Tests`: `Spec009SisaltoTests` kriteerit 1–18.

# Spec 007: Pelipisteiden hallinta

## Tarina

Adminina haluan lisätä, siirtää, huoltaa ja poistaa pelipisteitä, jotta varattavat pisteet vastaavat huoneen todellista kalustoa.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 6 Vain käytössä olevan voi varata; poistettu ei palaa | `GamingStation.CanBook`, `GamingStation.SetStatus` (Domain) |
| 20 Vain admin hallinnoi pisteitä | `AddStation`, `SetStationStatus`, `MoveStation`, `RemoveStation` (Application) |
| 26 Tunnus on yksilöllinen; pistettä, jolla on tulevia voimassa olevia varauksia, ei poisteta | `AddStation`, `RemoveStation` (Application) |

## Lähtötila

Kuten spec 001:ssä.

## Hyväksymiskriteerit

- [x] 1. `GET /api/v1/pelipisteet` vierailijana. → 200 ja 8 pistettä (tunnus, alusta, tila, sijainti), tunnuksen mukaan järjestettynä.
- [x] 2. 900: `POST /api/v1/pelipisteet { tunnus: "PC-7", alusta: "pc" }`. → 201. 123 voi varata PC-7:n.
- [x] 3. 900 lisää PC-4:n uudelleen. → 409 `tunnus-kaytossa`.
- [x] 4. 123 lisää pisteen. → 403 `ei-oikeutta`.
- [x] 5. Alusta `xbox`. → 400 `virheellinen-pyynto`.
- [x] 6. 123:lla on PC-4 10.00–11.00. 900: `PATCH /api/v1/pelipisteet/PC-4/tila { tila: "huollossa" }`. → 200. Uusi varaus PC-4:lle → 422 `piste-ei-kaytossa`, mutta 123:n varaus pysyy voimassa.
- [x] 7. PC-4 palautetaan tilaan `kaytossa`. → varaus onnistuu.
- [x] 8. 900: `PATCH /api/v1/pelipisteet/PC-4/sijainti { x: 2, y: 1 }`. → 200, sijainti näkyy listassa.
- [x] 9. Sijainti `x: -1`. → 422 `virheellinen-arvo`.
- [x] 10. 900: `DELETE /api/v1/pelipisteet/PC-6`. → 204. PC-6 puuttuu listasta, ja varaus PC-6:lle → 404 `ei-loydy`.
- [x] 11. 123:lla on PC-4 10.00–11.00. 900 poistaa PC-4:n. → 409 `pisteella-varauksia`.
- [x] 12. Poistetun pisteen tilan muutos. → 404 `ei-loydy`.
- [x] 13. Tuntematon tunnus `PC-9`. → 404 `ei-loydy`.
- [x] 14. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.

## Ei-tavoitteet

- Pohjapiirroksen kuvatiedosto. Sijainti on ruudukon koordinaatti.
- Pisteen alustan vaihtaminen; poista ja lisää uusi.
- Huoltoon asetetun pisteen varausten automaattinen peruminen (havainnot.md, X6).

## Tehtävät

- [x] 1. domain.md: sääntö 26.
- [x] 2. Application: `ListStations`, `AddStation`, `SetStationStatus`, `MoveStation` ja `RemoveStation`.
- [x] 3. API: `StationsController`.
- [x] 4. `Api.Tests`: `Spec007PelipisteetTests` kriteerit 1–14.

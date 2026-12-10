# Spec 008: Aukioloajat, varausasetukset, roolit ja estot

## Tarina

Adminina haluan muuttaa aukioloaikoja, poikkeuspäiviä ja varausasetuksia ilman ohjelmoijaa, antaa admin-roolin ja estää sääntöjä rikkovan käyttäjän, jotta tila pysyy reiluna (tilaus Y4, X14).

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 2 Aukioloaika ja poikkeuspäivät | `OpeningHours`, `OpeningException`, `GameRoom` (Domain) |
| 5 Varausasetukset ovat johdonmukaiset | `BookingPolicy.Create` (Domain) |
| 19 Esto: estetty ei varaa; esto peruu eston ajalle osuvat alkamattomat varaukset syyllä *esto* | `Suspend`, `LiftSuspension`, `BookStation` (Application) |
| 20 Vain admin muuttaa asetuksia, rooleja ja estoja | kaikki tämän specin muutokset (Application) |
| 23 Admin antaa roolin | `AssignRole` (Application) |

Asetus vaikuttaa vain uusiin varauksiin. Vanhat varaukset eivät muutu (arkkitehtuuri.md, Valmis).

## Lähtötila

Kuten spec 001:ssä.

## Hyväksymiskriteerit

### Asetukset

- [x] 1. `GET /api/v1/asetukset` vierailijana. → 200: aukioloajat viikonpäivittäin, poikkeuspäivät ja varausasetukset minuutteina.
- [x] 2. 900: `PUT /api/v1/asetukset/aukioloajat` lisää lauantain 10.00–14.00. → 200. 123 varaa lauantaina 16.1. 10.00–11.00 → 201.
- [x] 3. Aukioloaika, jossa avaus on sulkemisen jälkeen. → 422 `virheelliset-asetukset`, ja `tiedot.viikonpaiva` on rajapinnan sana (`maanantai`).
- [x] 4. 900: `PUT /api/v1/asetukset/poikkeuspaivat/2027-01-13 {}` (suljettu). → 200. Varaus 13.1. → 422 `suljettu`.
- [x] 5. Poikkeuspäivä 14.1. ajalla 9.00–12.00. → varaus 12.00–13.00 → 422 `suljettu`, varaus 9.00–10.00 → 201.
- [x] 6. `DELETE /api/v1/asetukset/poikkeuspaivat/2027-01-15`. → 204. Varaus 15.1. → 201.
- [x] 7. 123:lla on varaus 13.1. Päivä merkitään suljetuksi. → Varaus pysyy voimassa (havainnot.md, X15).
- [x] 8. 900: `PUT /api/v1/asetukset/varausasetukset` aikayksiköllä 30 min. → 200. Varaus alkaen 10.15 → 422 `virheellinen-aikavali`.
- [x] 9. Varausasetukset, joissa enimmäiskesto ylittää päiväkiintiön. → 422 `virheelliset-asetukset`.
- [x] 10. 123:lla on 3 h:n varaus. Enimmäiskesto muutetaan 2 tuntiin. → Vanha varaus on yhä 3 h ja voimassa.
- [x] 11. 123 muuttaa asetuksia. → 403 `ei-oikeutta`.

### Roolit

- [x] 12. 900: `PUT /api/v1/kayttajat/{456}/rooli { rooli: "admin" }`. → 200. 456 voi järjestää tapahtuman.
- [x] 13. Rooli `vierailija`. → 422 `virheellinen-arvo`.
- [x] 14. Tuntematon käyttäjä. → 404 `ei-loydy`.
- [x] 15. 123 antaa roolin. → 403 `ei-oikeutta`.

### Estot (sääntö 19)

- [x] 16. 900: `POST /api/v1/estot { kayttaja: 456, alku, loppu, syy }`. → 201. 456 varaa → 403 `kayttaja-estetty`.
- [x] 17. 456:lla on varaukset ti 10.00–11.00 ja ke 10.00–11.00. Esto ti 0.00 – ke 0.00. → Ti-varaus perutaan syyllä `esto` ja palautetaan listassa `perututVaraukset`. Ke-varaus pysyy voimassa.
- [x] 18. 456:n varaus on alkanut. Esto. → Alkanut varaus pysyy voimassa (sääntö 9).
- [x] 19. `DELETE /api/v1/estot/{id}`. → 204. 456 voi taas varata.
- [x] 20. Esto, jonka loppu on menneisyydessä. → 422 `virheellinen-aikavali`.
- [x] 21. 123 estää käyttäjän. → 403 `ei-oikeutta`.

### Asetustesti ja tietosuoja

- [x] 22. **Asetustesti:** Sama pyyntö (123 varaa PC-4 10.00–13.00) onnistuu asetuksilla A (enimmäiskesto 4 h) ja hylätään asetuksilla B (2 h) `liian-pitka`, ilman uudelleenkäännöstä (kielto 9).
- [x] 23. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.

Ajetaan myös Domain-testeinä: kriteerit 3, 9 ja 10.

## Ei-tavoitteet

- Sallittujen sähköpostidomainien muutos API:n kautta. Ne ovat tässä versiossa konfiguraatiota (`Pelihuone:AllowedDomains`).
- Asetusmuutosten historia ja loki.
- Automaattinen jäähy (arkkitehtuuri.md, Ei-tavoitteet).
- Ilmoitus estetylle tässä specissä. Sen toteuttaa spec 011 (sääntö 27).

## Tehtävät

- [x] 1. Application: `GetSettings`, `SetOpeningHours`, `SetOpeningException`, `RemoveOpeningException`, `SetBookingPolicy`, `AssignRole`, `Suspend` ja `LiftSuspension`.
- [x] 2. API: `SettingsController` (asetukset) ja `AccessController` (roolit ja estot).
- [x] 3. `Api.Tests`: `Spec008AsetuksetTests` kriteerit 1–23.

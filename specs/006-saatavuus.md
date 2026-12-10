# Spec 006: Saatavuus

## Tarina

Kuka tahansa haluaa nähdä, mikä on vapaana juuri nyt ja tänään, jotta tietää, kannattaako tulla pelihuoneelle. Kirjautunut haluaa nähdä, kuka pisteen on varannut.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 1, 4 Aikaisin alku: nyt pyöristettynä ylöspäin aikayksikön rajalle (ADR 0010) | `BookingPolicy.EarliestStart` (Domain), `GetAvailabilityForDay` (Application) |
| 2 Aukioloaika | `GameRoom.OpenPeriod` (Domain) |
| 6 Huollossa piste ei ole vapaa | `GetAvailabilityNow` (Application) |
| 8 Peruttu varaus ei varaa | `Booking.IsActive` (Domain) |
| 15 Tapahtuma varaa kaikki pisteet | `GetAvailabilityNow`, `GetAvailabilityForDay` (Application) |
| 17 TV-tilan Switch varaa PS5:n | `GetAvailabilityNow` (Application) |
| 25 Nimet vain kirjautuneelle | `GetAvailabilityNow`, `GetAvailabilityForDay` (Application) |

Saatavuutta ei tallenneta, vaan se lasketaan joka kysymyksellä (kielto 6).

## Lähtötila

Kuten spec 001:ssä. Lisäksi käyttäjällä 123 on varaus PC-4 ma 10.00–11.00.

## Hyväksymiskriteerit

- [x] 1. `GET /api/v1/saatavuus/nyt` kello 10.15. → 200 ja kaikki 8 pistettä (tunnus, alusta, tila, `vapaa`).
- [x] 2. PC-4 on `vapaa: false` ja `varattuAsti` 09:00Z. PC-5 on `vapaa: true` ja `vapaaAsti` sulkemiseen 14:00Z.
- [x] 3. Kello 9.00: PC-4 on vapaa ja `vapaaAsti` varauksen alkuun 08:00Z.
- [x] 4. PC-3 huollossa. → `vapaa: false`, tila `huollossa`.
- [x] 5. Kello 6.00 (ennen avausta). → yksikään piste ei ole vapaa.
- [x] 6. 456:lla on SWITCH TV-tilassa 10.00–11.00. Kello 10.15: PS5 on `vapaa: false`.
- [x] 7. `GET /api/v1/saatavuus?paiva=2027-01-11`. → `aukeaa` 05:00Z, `sulkeutuu` 14:00Z, PC-4:llä yksi varattu väli 08:00Z–09:00Z.
- [x] 8. Vierailija ei näe välin näyttönimeä; kirjautunut näkee `Pelaaja 123`.
- [x] 9. Peruttu varaus ei näy päivän saatavuudessa.
- [x] 10. Lauantai 16.1.2027. → `aukeaa` ja `sulkeutuu` puuttuvat.
- [x] 11. Päivän tapahtuma näkyy listassa `tapahtumat`.
- [x] 12. `paiva` puuttuu tai on muotoa `11.1.2027`. → 400 `virheellinen-pyynto`.
- [x] 13. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.
- [x] 14. **Aikaisin alku (ADR 0010):** kello 8.07, aikayksikkö 15 min. `GET /api/v1/saatavuus?paiva=2027-01-11` → `aikaisinAlku` 06:15Z. Kello 8.15 → 06:15Z. Admin vaihtaa aikayksiköksi 30 min; kello 8.07 → 06:30Z. Arvo on sama jokaiselle päivälle (`paiva=2027-01-12` → 06:30Z).

## Ei-tavoitteet

- Naapurihaku ja pelisuodatus ([docs/arkkitehtuuri.md](../docs/arkkitehtuuri.md#ei-tavoitteet), Ei-tavoitteet).
- Huonekartta; se on spec 013:ssa ja käyttöliittymässä (spec 010).
- Viikkonäkymä; käyttöliittymä kysyy päivä kerrallaan.
- Käyttöaste ja tilastot; ne ovat spec 012:ssa.

## Tehtävät

- [x] 1. Application ja API on tehty spec 001:ssä (`GetAvailabilityNow`, `GetAvailabilityForDay`).
- [x] 2. `Api.Tests`: `Spec006SaatavuusTests` kriteerit 1–13.
- [x] 3. Kriteeri 14 (ADR 0010): `BookingPolicy.EarliestStart` ja `BookingPolicyTests`, `DayAvailability.EarliestStart` ja `GetAvailabilityForDayTests`, `DayAvailabilityResponse.aikaisinAlku` ja `Spec006SaatavuusTests` kriteeri 14.

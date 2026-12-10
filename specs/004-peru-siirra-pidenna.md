# Spec 004: Peru, siirrä ja pidennä varaus

## Tarina

Varaajana haluan perua, siirtää tai pidentää varaukseni ennen sen alkua ja nähdä omat varaukseni, jotta suunnitelmien muuttuminen ei vie pistettä muilta. Adminina haluan tehdä saman kenen tahansa varaukselle.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 1–7 Uusi väli tarkistetaan kuin uusi varaus | `TimeSlot.Create`, `Booking.Move`, `Booking.Extend` (Domain) |
| 9 Peru vain ennen alkua | `Booking.Cancel` (Domain) |
| 12 Siirto ja pidennys vain ennen alkua | `Booking.Move`, `Booking.Extend` (Domain) |
| 14–17 Päällekkäisyys, tapahtuma, kiintiö, TV; varaus ei ole päällekkäinen itsensä kanssa | `MoveBooking`, `ExtendBooking` (Application) |
| 19 Estetty ei siirrä | `MoveBooking`, `ExtendBooking` (Application) |
| 21 Opiskelija vain omiaan, admin kenen tahansa | `CancelBooking`, `MoveBooking`, `ExtendBooking`, `ListOwnBookings` (Application) |
| ADR 0010 Vastaus kertoo sallitut toiminnot (`toiminnot`) samoilla tarkistuksilla kuin toiminnot itse | `Booking.CanChange` (Domain), `BookingView` (Application) |

## Lähtötila

Kuten spec 001:ssä. Lisäksi käyttäjällä 123 on varaus PC-4 ma 11.1.2027 klo 10.00–11.00 ("varaus V").

`PATCH /api/v1/varaukset/{id}`: kun rungossa on vain `loppu`, kyse on pidennyksestä (`ExtendBooking`). Muuten se on siirto (`MoveBooking`), ja puuttuvat kentät pysyvät ennallaan.

## Hyväksymiskriteerit

- [x] 1. 123 siirtää V:n välille 12.00–13.00. → 200, uusi aika.
- [x] 2. 123 siirtää V:n pisteelle PC-5. → 200, pelipiste PC-5, sama aika.
- [x] 3. 456:lla on PC-4 12.00–13.00. 123 siirtää V:n välille 12.30–13.30. → 409 `paallekkainen-varaus`.
- [x] 4. 123 siirtää V:n välille 10.30–11.30, joka on osittain sen oman vanhan välin päällä. → 200.
- [x] 5. Siirto välille 15.30–16.30. → 422 `suljettu`.
- [x] 6. Tapahtuma 13.00–16.00. Siirto välille 13.00–14.00. → 409 `tapahtuma-kaynnissa`.
- [x] 7. Kello 10.15: siirto. → 409 `jo-alkanut`.
- [x] 8. 123 pidentää V:n loppuun 12.00. → 200.
- [x] 9. Pidennys loppuun 14.15. → 422 `liian-pitka`.
- [x] 10. 123:lla on lisäksi PC-1 12.00–15.00. Pidennys loppuun 12.00. → 409 `paivakiintio-taynna`.
- [x] 11. Kello 10.15: pidennys. → 409 `jo-alkanut` (tilaus X17).
- [x] 12. 456 siirtää V:n. → 403 `ei-oikeutta`.
- [x] 13. Admin 900 siirtää V:n välille 12.00–13.00. → 200.
- [x] 14. 123 peruu V:n. → 204. V:n tila on `peruttu` ja syy `varaaja`.
- [x] 15. 900 peruu V:n. → 204, syy `admin`.
- [x] 16. Kello 10.15: 900 peruu V:n. → 409 `jo-alkanut`.
- [x] 17. `GET /api/v1/varaukset/omat` käyttäjällä 123. → vain 123:n tulevat ja käynnissä olevat varaukset alkuhetken mukaan, sivutettuna. Peruttu ei näy.
- [x] 18. PATCH ilman yhtään kenttää. → 400 `virheellinen-pyynto`.
- [x] 19. 123 on estetty. Siirto. → 403 `kayttaja-estetty`.
- [x] 20. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.
- [x] 21. **Toiminnot (ADR 0010):** Kello 8.00 `GET /api/v1/varaukset/{V}` käyttäjällä 123 ja adminilla 900. → `toiminnot` on `peru`, `siirra`, `pidenna`. Kello 10.15 (alkanut) lista ei sisällä niitä. Perutun V:n lista on tyhjä.

Ajetaan myös Domain-testeinä: kriteerit 5, 7, 9 ja 11 (`Booking.Move`, `Booking.Extend`) sekä 21 (`Booking.CanChange`).

## Ei-tavoitteet

- Varauksen siirto toiselle käyttäjälle.
- Alkaneen varauksen muokkaus (X17); tilalle tehdään uusi varaus.
- Ilmoitus siirrosta, pidennyksestä tai omasta perumisesta (sääntö 27). Kun admin peruu toisen varauksen, varaaja saa ilmoituksen (spec 011).

## Tehtävät

- [x] 1. Application: `MoveBooking`, `ExtendBooking` ja `ListOwnBookings`; säännöt 14–17 jaetaan `BookStation`-use casen kanssa (`BookingRules`).
- [x] 2. API: `PATCH /varaukset/{id}` ja `GET /varaukset/omat`.
- [x] 3. `Api.Tests`: `Spec004PeruSiirraPidennaTests` kriteerit 1–20.
- [x] 4. ADR 0010: Varaus-vastaukseen kenttä `toiminnot` (`BookingAction`, `BookingView`), rajapinta.md. Kriteeri 21.

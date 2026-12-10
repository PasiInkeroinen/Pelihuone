# Spec 002: Järjestä tapahtuma

## Tarina

Adminina haluan järjestää tapahtuman (esim. turnauksen), joka varaa koko pelihuoneen, jotta turnauspäivänä tilassa ei ole ketään, joka "varasi koneen viime viikolla". Haluan myös tietää, kenen varaukset peruuntuivat.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 1 Aikaväli on puoliavoin ja aikayksikön rajalla | `TimeSlot.Create` (Domain) |
| 2 Aukioloajan sisällä | `GameRoom.IsOpen` (Domain) |
| 4 Ei menneisyyteen, enintään varaushorisontin päähän | `RoomEvent.Create` (Domain) |
| 9 Peru vain ennen alkua | `Booking.Cancel`, `RoomEvent.Cancel` (Domain) |
| 13 Tapahtumalla ei ole enimmäiskestoa, ja sen voi perua vain ennen alkua | `RoomEvent.Create`, `RoomEvent.Cancel` (Domain) |
| 15 Ei varausta tapahtuman ajalle | `BookStation` (Application) |
| 18 Tapahtuma peruu alkamattomat varaukset, ei päällekkäisiä tapahtumia, alkanut varaus estää | `OrganizeRoomEvent` (Application) |
| 20 Vain admin järjestää ja peruu tapahtuman | `OrganizeRoomEvent`, `CancelRoomEvent` (Application) |
| 25 Tapahtuman tiedot näkyvät kaikille, perutut varaukset vain adminille | `ListRoomEvents`, `OrganizeRoomEvent` (Application) |
| ADR 0010 Vastaus kertoo, saako pyytäjä perua tapahtuman (`toiminnot`) | `RoomEvent.CanCancel` (Domain), `RoomEventView` (Application) |

## Lähtötila

Sama kuin [spec 001](001-varaa-pelipiste.md):ssä: kello on ma 11.1.2027 klo 8.00, pelihuone, asetukset ja käyttäjät 123, 456 (opiskelijat) ja 900 (admin).

Lisäksi ennen jokaista kriteeriä on tehty nämä varaukset tiistaille 12.1.2027:
- 123: PC-4 12.00–14.00
- 456: PC-5 13.00–15.00
- 456: PS5 9.00–10.00

Pyyntö on `POST /api/v1/tapahtumat` admin 900:n istunnolla, ellei toisin sanota. Lyhenne "900 järjestää ti 13.00–16.00" tarkoittaa tätä pyyntöä nimellä "Turnaus".

## Hyväksymiskriteerit

### Tapahtuman luonti (säännöt 13, 18)

- [x] 1. 900 järjestää ti 13.00–16.00. → 201. Vastauksessa on `id`, nimi, alku `11:00Z`, loppu `14:00Z` ja järjestäjän näyttönimi.
- [x] 2. Kriteerin 1 vastauksessa `perututVaraukset` sisältää täsmälleen käyttäjän 123 PC-4-varauksen ja käyttäjän 456 PC-5-varauksen. Molemmat ovat sen jälkeen tilassa `peruttu`, ja perumisen syy on `tapahtuma`.
- [x] 3. Kriteerin 1 jälkeen käyttäjän 456 PS5-varaus 9.00–10.00 on yhä `voimassa`. Ajalle osumaton varaus ei muutu.
- [x] 4. Kriteerin 1 jälkeen `GET /api/v1/kaytetty-aika?paiva=2027-01-12` käyttäjällä 456. → käytetty 60 min. Perutun varauksen tunnit palautuivat kiintiöön.
- [x] 5. Tapahtumalle ei ole enimmäiskestoa: 900 järjestää ke 13.1. 7.00–16.00. → 201.
- [x] 6. Tapahtuma saa alkaa samalla hetkellä, kun varaus päättyy: 900 järjestää ti 10.00–12.00. → 201. `perututVaraukset` on tyhjä, ja PS5 9.00–10.00 pysyy voimassa.

### Tapahtuman aika (säännöt 1, 2, 4)

- [x] 7. 900 järjestää ti 13.10–16.00. → 422 `virheellinen-aikavali`.
- [x] 8. 900 järjestää ti 15.00–17.00. → 422 `suljettu`.
- [x] 9. 900 järjestää lauantaina 16.1. 10.00–14.00. → 422 `suljettu`.
- [x] 10. 900 järjestää ma 11.1. 7.00–8.00, kun kello on 8.00. → 422 `menneisyydessa`.
- [x] 11. 900 järjestää yli 60 pv päähän. → 422 `liian-kaukana`.

### Ristiriidat (sääntö 18)

- [x] 12. Kriteerin 1 jälkeen 900 järjestää ti 15.00–16.00. → 409 `paallekkainen-tapahtuma`.
- [x] 13. Kriteerin 1 jälkeen 900 järjestää ti 12.00–13.00. → 201. Tapahtumat saavat olla peräkkäin.
- [x] 14. Kello on ti 12.1. klo 12.30, ja 123:n PC-4-varaus 12.00–14.00 on alkanut. 900 järjestää ti 13.00–16.00. → 409 `alkanut-varaus-tapahtuman-ajalla`. Mitään varausta ei peruta, eikä tapahtumaa synny.
- [x] 15. Tapahtuman luonti ja varausten peruminen ovat yksi yksikkö. Jos tallennus epäonnistuu, mikään varaus ei ole peruttu eikä tapahtumaa ole. Use case -testi (`InMemoryUnitOfWork.FailOnCommit`) todistaa, ettei tapahtumaa synny. API-testi todistaa SQLitea vasten myös perumisten peruuntumisen: tietokannan liipaisin hylkää tapahtuman lisäyksen, ja kaikki kolme varausta ovat sen jälkeen voimassa.

### Varaus tapahtuman ajalle (sääntö 15)

- [x] 16. Kriteerin 1 jälkeen 123 varaa PC-1 ti 15.00–15.30. → 409 `tapahtuma-kaynnissa`.
- [x] 17. Kriteerin 1 jälkeen 123 varaa PC-1 ti 12.00–13.00. → 201.

### Roolit (sääntö 20)

- [x] 18. 123 järjestää ti 13.00–16.00 opiskelijan istunnolla. → 403 `ei-oikeutta`. Varauksia ei peruta.
- [x] 19. Pyyntö ilman istuntoa. → 401 `kirjautuminen-puuttuu`.
- [x] 20. Pyynnöstä puuttuu nimi. → 400 `virheellinen-pyynto`.

### Tapahtuman peruminen (säännöt 9, 13)

- [x] 21. Kriteerin 1 jälkeen 900 kutsuu `DELETE /api/v1/tapahtumat/{id}` kello 8.00 ma. → 204. Tapahtuma ei enää näy listassa, ja PC-4 ti 13.00–14.00 voidaan varata.
- [x] 22. Kriteerin 21 jälkeen tapahtuman perumat varaukset (kriteeri 2) pysyvät tilassa `peruttu`.
- [x] 23. Kriteerin 1 jälkeen kello siirretään ti 13.30:een. 900 peruu tapahtuman. → 409 `jo-alkanut`.
- [x] 24. Kriteerin 1 jälkeen 123 peruu tapahtuman. → 403 `ei-oikeutta`.

### Näkyvyys (sääntö 25)

- [x] 25. Kriteerin 1 jälkeen `GET /api/v1/tapahtumat?alkaen=2027-01-11` ilman istuntoa. → 200. Lista sisältää tapahtuman nimen ja ajan, mutta ei perutuja varauksia.
- [x] 26. Kriteerin 1 jälkeen kelloa siirretään hetkeen ti 12.1. klo 14.00. `GET /api/v1/saatavuus/nyt` ilman istuntoa. → jokainen piste on `vapaa: ei`, ja mukana on tapahtuman nimi ja loppu `14:00Z`.
- [x] 27. **Tietosuoja:** Kaikkien tämän specin vastausten rungoissa ei ole sähköpostiosoitetta, 6-numeroista koodia eikä tiivistettä (sama tarkistus kuin spec 001:n kriteerissä 50). `perututVaraukset` näyttää varaajan vain tunnisteena.

### Sallitut toiminnot (säännöt 13 ja 20, ADR 0010)

- [x] 28. Kriteerin 1 vastauksessa `toiminnot` on `peru`. Kello 8.00 ma `GET /api/v1/tapahtumat/{id}` adminilla 900. → `toiminnot` on `peru`. Käyttäjällä 123 ja ilman istuntoa lista on tyhjä. Kello ti 13.30 (alkanut) lista on tyhjä myös adminilla.

Ajetaan myös Domain-testeinä: kriteerit 5 ja 7–11 (`RoomEvent.Create`) sekä 23 ja 28 (`RoomEvent.Cancel`, `RoomEvent.CanCancel`).

## Ei-tavoitteet

- Sähköposti-ilmoitus perutuille varaajille ja muille käyttäjille (tilaus E1). Use case palauttaa listan, mutta lähetys ei kuulu tähän versioon (ADR 0004, kielto 12). Toisessa versiossa ilmoitukset toteuttaa spec 011 (ADR 0005).
- Tapahtuma vain osalle pisteistä. Tapahtuma varaa aina koko huoneen (E2, ADR 0001).
- Tapahtuman siirtäminen tai muokkaaminen. Tapahtuma perutaan ja luodaan uudestaan.
- Tapahtumaan ilmoittautuminen, osallistujalista ja turnauskaavio.
- Toistuvat tapahtumat.
- Perutun tapahtuman varausten palauttaminen voimaan.

## Tehtävät

- [x] 1. Domain: `RoomEvent.Create` ja `RoomEvent.Cancel` testeineen (säännöt 1, 2, 4, 13).
- [x] 2. Domain: portti `IRoomEventRepository` (`FindActiveOverlappingAsync(slot)`), ja `IBookingRepository` saa metodin `FindActiveOverlappingAsync(from, to)`.
- [x] 3. Application: `OrganizeRoomEvent` (sääntö 18, peruminen samassa yksikössä), `CancelRoomEvent` ja `ListRoomEvents`.
- [x] 4. Application: sääntö 15 `BookStation`-use caseen, jos se ei tullut spec 001:ssä.
- [x] 5. Infrastructure: tapahtumien taulu ja migraatio.
- [x] 6. API: `RoomEventsController`, DTO:t ja saatavuuteen tapahtuman tiedot.
- [x] 7. `Api.Tests`: `Spec002JarjestaTapahtumaTests` kriteerit 1–27 järjestyksessä.
- [x] 8. ADR 0010: `RoomEvent.CanCancel`, jota `Cancel` käyttää, ja Tapahtuma-vastaukseen kenttä `toiminnot` (`RoomEventAction`, `RoomEventView`). Kriteeri 28.

# Spec 001: Varaa pelipiste

## Tarina

Opiskelijana haluan varata yhden pelipisteen tietyksi ajaksi, jotta kone on minun silloin, kun tulen paikalle, eikä sitä ole luvattu kenellekään muulle.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 1 Aikaväli on puoliavoin ja aikayksikön rajalla | `TimeSlot.Create` (Domain) |
| 2 Aukioloajan sisällä, ei viikonloppuna eikä poikkeuspäivänä | `GameRoom.IsOpen` (Domain) |
| 3 Vähimmäis- ja enimmäiskesto | `Booking.Create` (Domain) |
| 4 Ei menneisyyteen, enintään varaushorisontin päähän | `Booking.Create` (Domain) |
| 6 Vain käytössä oleva piste | `GamingStation.CanBook` (Domain) |
| 7 Switchillä on käyttötapa, muilla ei | `GamingStation.CanBook` (Domain) |
| 8 Peruttu varaus ei kuluta kiintiötä | `Booking.IsActive` (Domain) |
| 14 Ei päällekkäistä varausta samalle pisteelle | `BookStation` (Application) |
| 15 Ei varausta tapahtuman ajalle | `BookStation` (Application) |
| 16 Päiväkiintiö aikavälien unionina | `BookStation` (Application) |
| 17 Yhteinen TV | `BookStation` (Application) |
| 19 Estetty ei varaa | `BookStation` (Application) |
| 20 Vain kirjautunut opiskelija tai admin varaa | `BookStation` (Application) |
| 24 Näyttönimi ja hyväksytyt säännöt | `BookStation` (Application) |
| 25 Kirjautumaton ei näe nimiä, kukaan ei näe sähköpostia | `GetAvailabilityNow`, `GetAvailabilityForDay` (Application) |

## Lähtötila

Jokainen kriteeri alkaa tästä tilasta, ellei kriteerissä sanota muuta. Kellonajat ovat pelihuoneen paikallista aikaa (Europe/Helsinki, tammikuussa UTC+2).

- **Kello:** maanantai 11.1.2027 klo 8.00. Kello on kiinteä ja siirrettävä.
- **Pelihuone:** pelipisteet `PC-1`…`PC-6`, `PS5` ja `SWITCH`, kaikki käytössä. Aukioloaika ma–pe 7–16, la–su suljettu. Poikkeuspäivä 15.1.2027 suljettu.
- **Varausasetukset:** aikayksikkö 15 min, vähimmäiskesto 30 min, enimmäiskesto 4 h, päiväkiintiö 4 h, varaushorisontti 60 pv.
- **Käyttäjät:** `123` ja `456` ovat opiskelijoita, joilla on näyttönimi ja hyväksytyt säännöt. `900` on admin. Jokaisella on voimassa oleva istunto.
- Varauksia, tapahtumia ja estoja ei ole.

Pyyntö on `POST /api/v1/varaukset` käyttäjän 123 istunnolla, ellei toisin sanota. Lyhenne "123 varaa PC-4 10.00–11.00" tarkoittaa tätä pyyntöä.

## Hyväksymiskriteerit

### Onnistuva varaus ja päällekkäisyys (säännöt 1, 14)

- [x] 1. 123 varaa PC-4 10.00–11.00. → 201. Vastauksessa on `id`, pelipiste `PC-4`, alku `08:00Z`, loppu `09:00Z`, tila `voimassa` ja varaaja `{ id: 123, nayttonimi }`. Otsake `Location` osoittaa varaukseen.
- [x] 2. Kriteerin 1 jälkeen 456 varaa PC-4 10.30–11.30. → 409 `paallekkainen-varaus`. `tiedot` sisältää pisteen ja varatun välin.
- [x] 3. Kriteerin 1 jälkeen 456 varaa PC-4 11.00–12.00. → 201. Loppuhetki ei kuulu varaukseen (puoliavoin).
- [x] 4. Kriteerin 1 jälkeen 456 varaa PC-4 9.00–10.00. → 201.
- [x] 5. Kriteerin 1 jälkeen 456 varaa PC-4 9.00–12.00, joka kattaa varauksen kokonaan. → 409 `paallekkainen-varaus`.
- [x] 6. Kriteerin 1 jälkeen 456 varaa PC-5 10.00–11.00. → 201. Eri piste ei ole päällekkäinen.

### Aikaväli (sääntö 1)

- [x] 7. 123 varaa PC-4 10.10–11.10. → 422 `virheellinen-aikavali`. Alku ei osu aikayksikön rajalle.
- [x] 8. 123 varaa PC-4 11.00–10.00. → 422 `virheellinen-aikavali`.
- [x] 9. 123 varaa PC-4 10.00–10.00. → 422 `virheellinen-aikavali`.

### Aukioloaika (sääntö 2)

- [x] 10. 123 varaa PC-4 6.45–7.45. → 422 `suljettu`.
- [x] 11. 123 varaa PC-4 15.30–16.30. → 422 `suljettu`.
- [x] 12. 123 varaa PC-4 15.00–16.00. → 201. Varaus saa päättyä sulkemishetkellä.
- [x] 13. 123 varaa PC-4 lauantaina 16.1.2027 10.00–11.00. → 422 `suljettu`.
- [x] 14. 123 varaa PC-4 poikkeuspäivänä 15.1.2027 10.00–11.00. → 422 `suljettu`.
- [x] 15. Kesäaika: kelloa siirretään hetkeen ma 29.3.2027 klo 6.00 (kesäaika alkoi 28.3.). 123 varaa PC-4 29.3. 7.00–8.00 (`04:00Z`–`05:00Z`). → 201. Aukioloaika on paikallista aikaa, ja kesäajan vaihto ei siirrä sitä.

### Kesto (sääntö 3)

- [x] 16. 123 varaa PC-4 10.00–10.15. → 422 `liian-lyhyt`.
- [x] 17. 123 varaa PC-4 10.00–10.30. → 201.
- [x] 18. 123 varaa PC-4 10.00–14.00. → 201.
- [x] 19. 123 varaa PC-4 10.00–14.15. → 422 `liian-pitka`.

### Menneisyys ja horisontti (sääntö 4)

- [x] 20. Kello 8.15. 123 varaa PC-4 8.00–9.00. → 422 `menneisyydessa`.
- [x] 21. Kello 8.15. 123 varaa PC-4 8.15–9.15. → 201. Varauksen voi aloittaa heti aikayksikön rajalta.
- [x] 22. 123 varaa PC-4 ma 8.3.2027 10.00–11.00, eli 56 pv päähän. → 201.
- [x] 23. 123 varaa PC-4 ti 16.3.2027 10.00–11.00, eli yli 60 pv päähän. → 422 `liian-kaukana`.

### Pelipiste ja käyttötapa (säännöt 6, 7)

- [x] 24. PC-4 on huollossa. 123 varaa PC-4 10.00–11.00. → 422 `piste-ei-kaytossa`.
- [x] 25. 123 varaa PC-9 10.00–11.00. → 404 `ei-loydy`.
- [x] 26. 123 varaa SWITCH 10.00–11.00 ilman käyttötapaa. → 422 `virheellinen-kayttotapa`.
- [x] 27. 123 varaa PC-4 10.00–11.00 käyttötavalla `tv`. → 422 `virheellinen-kayttotapa`.

### Yhteinen TV (sääntö 17)

- [x] 28. 123 varaa PS5 10.00–11.00, ja sen jälkeen 456 varaa SWITCH 10.30–11.30 käyttötavalla `tv`. → 409 `tv-varattu`.
- [x] 29. Kriteerin 28 PS5-varauksen jälkeen 456 varaa SWITCH 10.30–11.30 käyttötavalla `kasikonsoli`. → 201.
- [x] 30. Kriteerin 28 PS5-varauksen jälkeen 456 varaa SWITCH 11.00–12.00 käyttötavalla `tv`. → 201.
- [x] 31. 456 varaa SWITCH 10.00–11.00 käyttötavalla `tv`, ja sen jälkeen 123 varaa PS5 10.30–11.30. → 409 `tv-varattu`.

### Tapahtuma (sääntö 15)

- [x] 32. Tapahtuma on 13.00–16.00. 123 varaa PC-4 12.30–13.30. → 409 `tapahtuma-kaynnissa`.
- [x] 33. Tapahtuma on 13.00–16.00. 123 varaa PC-4 12.00–13.00. → 201.

### Päiväkiintiö (säännöt 8, 16)

- [x] 34. 123 varaa PC-1 8.00–10.00 ja PC-2 10.00–12.00, ja sitten PC-3 12.00–12.30. → 409 `paivakiintio-taynna`. `tiedot` kertoo käytetyn ajan (240 min) ja kiintiön (240 min).
- [x] 35. 123 varaa PC-1 10.00–12.00 ja PC-2 11.00–13.00. Molemmat → 201. `GET /api/v1/kaytetty-aika?paiva=2027-01-11` → käytetty 180 min, jäljellä 60 min. Päällekkäiset varaukset kuluttavat yhteisen ajan kerran.
- [x] 36. Kriteerin 35 jälkeen 123 varaa PC-3 13.00–14.00. → 201. Sen jälkeen 123 varaa PC-3 14.00–14.30. → 409 `paivakiintio-taynna`.
- [x] 37. Kriteerin 34 jälkeen 123 peruu PC-2:n varauksen, ja sitten 123 varaa PC-3 12.00–12.30. → 201. Perutun varauksen aika palautuu kiintiöön.
- [x] 38. Kriteerin 34 jälkeen 123 varaa PC-3 tiistaina 12.1.2027 10.00–12.00. → 201. Kiintiö on päiväkohtainen.

### Esto (sääntö 19)

- [x] 39. Admin 900 on estänyt käyttäjän 456 välille 11.1. 0.00 – 13.1. 0.00. 456 varaa PC-4 10.00–11.00. → 403 `kayttaja-estetty`. `tiedot` kertoo eston päättymisen.
- [x] 40. Kriteerin 39 jälkeen kelloa siirretään hetkeen ke 13.1.2027 klo 8.00. 456 varaa PC-4 13.1. 10.00–11.00. → 201. Esto päättyi ilman taustaprosessia.

### Kirjautuminen, rooli ja pyynnön muoto (säännöt 20, 24)

- [x] 41. Pyyntö ilman `Authorization`-otsaketta. → 401 `kirjautuminen-puuttuu`.
- [x] 42. **Rinnakkaisuus:** 123 ja 456 lähettävät yhtä aikaa pyynnön PC-4 10.00–11.00. → Toinen saa vastauksen 201 ja toinen 409 `paallekkainen-varaus`. Tietokannassa on yksi varaus (ADR 0002).
- [x] 43. Kelloa siirretään 25 h eteenpäin ilman käyttöä. 123 varaa. → 401 `istunto-vanhentunut`.
- [x] 44. Käyttäjällä 456 ei ole näyttönimeä. 456 varaa PC-4 10.00–11.00. → 422 `nayttonimi-puuttuu`.
- [x] 45. Käyttäjä 456 ei ole hyväksynyt sääntöjä. 456 varaa PC-4 10.00–11.00. → 422 `saannot-hyvaksymatta`.
- [x] 46. Pyynnöstä puuttuu `loppu`, tai `alku` on ilman aikavyöhykettä (`2027-01-11T10:00:00`). → 400 `virheellinen-pyynto`.
- [x] 47. Admin 900 varaa PC-4 10.00–11.00. → 201. Admin noudattaa samoja sääntöjä, myös päiväkiintiötä.

### Näkyvyys ja tietosuoja (sääntö 25)

- [x] 48. Kriteerin 1 jälkeen `GET /api/v1/saatavuus/nyt` kello 10.15 ilman istuntoa. → 200. PC-4 on `vapaa: ei` ja `varattuAsti` `09:00Z`, eikä vastauksessa ole varaajaa eikä näyttönimeä. Muut pisteet ovat vapaita.
- [x] 49. Kriteerin 1 jälkeen `GET /api/v1/saatavuus?paiva=2027-01-11` käyttäjän 456 istunnolla. → 200. PC-4:n välillä 10.00–11.00 on käyttäjän 123 näyttönimi. 456 ei voi lukea varausta `GET /api/v1/varaukset/{id}` (→ 403 `ei-oikeutta`), mutta 900 voi (→ 200).
- [x] 50. **Tietosuoja:** Kaikkien tämän specin vastausten runko tarkistetaan säännöllisellä lausekkeella. Rungoissa ei ole sähköpostiosoitteen muotoista merkkijonoa (`[^@\s]+@[^@\s]+\.[^@\s]+`), 6-numeroista koodia (`\b\d{6}\b`) eikä tiivistettä (`[A-Fa-f0-9]{64}` tai vastaava base64).

Ajetaan myös Domain-testeinä: kriteerit 7–27 (säännöt 1–4, 6, 7) sekä 37 (sääntö 8, `IsActive`).

## Ei-tavoitteet

- Varauksen peruminen, siirto ja pidennys: spec 004. Tässä peruminen on mukana vain kiintiön palautumisen todistamiseksi (kriteeri 37).
- Lopetus etuajassa: spec 003. Check-iniä ja raukeamista ei ole (C4, ADR 0005).
- Ilmoitus varaajalle tai muille. Varaamisesta ei ilmoiteta (sääntö 27, spec 011).
- "Mikä tahansa vapaa PC" -varaus. Varataan aina tietty piste.
- Varaaminen toisen käyttäjän puolesta.
- Samanaikaisten varausten lukumäärän raja. Kiintiö riittää (havainnot.md).
- Käyttöliittymä.

## Tehtävät

- [x] 1. Domain: `TimeSlot`, `BookingPolicy`, `OpeningHours`, `OpeningException`, `GameRoom.IsOpen`, `GamingStation.CanBook`, `Booking.Create` ja `Booking.IsActive` testeineen (säännöt 1–8).
- [x] 2. Domain: portit `IBookingRepository`, `IRoomRepository`, `IRoomEventRepository`, `ISuspensionRepository`, `IUnitOfWork` ja `IClock`.
- [x] 3. Application: `BookStation`, säännöt 14–17, 19, 20 ja 24 järjestyksessä. Fake-tallennus ja `FixedClock`.
- [x] 4. Application: `GetAvailabilityNow`, `GetAvailabilityForDay` ja `GetUsedTime` (unioni).
- [x] 5. Infrastructure: `PelihuoneDbContext`, migraatio, repositoriot ja `EfUnitOfWork` transaktiona.
- [x] 6. Rinnakkaisuus: uniikki-indeksi (pelipiste, alku) voimassa oleville varauksille ja rinnakkaisuustesti use case- ja API-tasolla (ADR 0002). Indeksi on migraatiossa `Alku` SQL:nä; testit `BookStationTests.Varaa_KaksiPyyntoaYhtaAikaa_YksiVaraus` ja `Spec001VaraaPelipisteTests` kriteeri 42.
- [x] 7. API: `BookingsController`, `AvailabilityController`, DTO:t ja `RuleViolationMapper` (rajapinta.md, Statuskoodit).
- [x] 8. `Api.Tests`: `Spec001VaraaPelipisteTests` kriteerit 1–50 järjestyksessä sekä tietosuojatarkistus jokaiselle vastaukselle.

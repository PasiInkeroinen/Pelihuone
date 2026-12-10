# Spec 003: Lopeta varaus etuajassa

Säännöt ratkaistiin asiakkaan vastausten C3 ja C4 mukaan ([ADR 0005](../docs/adr/0005-toinen-versio-kaikki-lisavaatimukset.md)): lopetus etuajassa toteutetaan, check-in ja raukeaminen poistetaan (sääntö 10).

## Tarina

Varaajana haluan lopettaa käynnissä olevan varaukseni etuajassa, jotta piste vapautuu muille ja käyttämättä jäänyt aika palaa päiväkiintiööni.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 11 Käynnissä olevan voi lopettaa etuajassa kerran; loppu siirtyy aikayksikön rajalle ylöspäin | `Booking.EndEarly` (Domain) |
| 16 Etuajassa lopetettu kuluttaa kiintiötä alusta uuteen loppuun | `BookStation`, `GetUsedTime` (Application) |
| 20, 21 Vain varaaja tai admin lopettaa | `EndBookingEarly` (Application) |
| ADR 0010 Käynnissä olevan, jota ei ole jo lopetettu, vastauksessa on toiminto `lopeta` | `Booking.CanEndEarly` (Domain), `BookingView` (Application) |
| 10 Poistettu: check-iniä ja raukeamista ei ole (C4) | – |

## Lähtötila

Kuten spec 001:ssä. Lisäksi käyttäjällä 123 on varaus V = PC-4 ma 10.00–11.00.

## Hyväksymiskriteerit

- [x] 1. Kello 10.20: 123 `POST /api/v1/varaukset/{V}/lopetus`. → 200, `loppu` 08:30Z (10.30 paikallista aikaa), `lopetettu` 08:20Z, `tila` `voimassa`.
- [x] 2. Kello 10.20 saatavuudessa nyt PC-4:n `varattuAsti` on 08:30Z. Kello 10.30 PC-4 on vapaa.
- [x] 3. Lopetuksen jälkeen 456 varaa PC-4 10.30–11.00. → 201.
- [x] 4. Lopetettu varaus kuluttaa kiintiötä 30 min: `GET /api/v1/kaytetty-aika?paiva=2027-01-11` → käytetty 30, jäljellä 210. 123 varaa PC-5 12.00–15.30. → 201.
- [x] 5. Kello 10.30 (aikayksikön rajalla) lopetus. → `loppu` 08:30Z.
- [x] 6. Kello 9.55 (alkamaton) tai 11.05 (päättynyt) lopetus. → 409 `ei-kaynnissa`. Peruttu varaus → 409 `jo-peruttu`.
- [x] 7. 456 lopettaa 123:n varauksen. → 403 `ei-oikeutta`. Admin 900 lopettaa sen. → 200.
- [x] 8. Kello 10.31 `GET /api/v1/varaukset/omat` ei sisällä V:tä, ja `GET /api/v1/varaukset/{V}` näyttää tilan `paattynyt`.
- [x] 9. Check-iniä ei ole: `POST /api/v1/varaukset/{V}/check-in` → 404. `GET /api/v1/asetukset` ei sisällä kenttää `armoaika`, ja `PUT /api/v1/asetukset/varausasetukset` ilman sitä → 200. Kello 10.16 ilman mitään toimia V on yhä `voimassa`.
- [x] 10. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.
- [x] 11. **Toiminnot (ADR 0010):** `GET /api/v1/varaukset/{V}` käyttäjällä 123. Kello 9.55 `toiminnot` ei sisällä `lopeta`. Kello 10.20 lista on täsmälleen `lopeta`, myös adminilla 900. Kello 11.05 (päättynyt) lista on tyhjä.
- [x] 12. **Lopetetaan vain kerran:** kello 10.20 käyttäjä 123 lopettaa V:n. Kello 10.25 `toiminnot` on tyhjä käyttäjällä 123 ja adminilla 900. Uusi lopetus kummaltakin → 409 `jo-lopetettu`, ja `loppu` on yhä 08:30Z ja `lopetettu` 08:20Z.

Ajetaan myös Domain-testeinä: kriteerit 1, 5, 6, 11 ja 12 (`Booking.CanEndEarly`).

## Ei-tavoitteet

- Check-in, raukeaminen ja automaattinen jäähy saapumatta jääneille (C4).
- Lopetuksen peruminen. Lopetettu aika ei palaa varaukseen; tilalle tehdään uusi varaus.
- Ilmoitus lopetuksesta. Varaaja tekee sen itse, ja adminin lopettamasta varauksesta ei ilmoiteta (spec 011 kattaa vain perumisen).

## Tehtävät

- [x] 1. domain.md: sääntö 10 poistettu, säännöt 11 ja 16 vahvistettu (ADR 0005).
- [x] 2. Domain: `Booking.EndEarly(by, now, policy)` ja `EndedEarlyAt`. Poista `BookingStatus.CheckedIn`, `BookingState.CheckedIn`, `BookingState.ExpiredNoShow` ja `BookingPolicy.CheckInGracePeriod`. Migraatio `PoistaCheckIn`.
- [x] 3. Application: `EndBookingEarly` (säännöt 11, 20, 21). Kiintiö ja saatavuus käyttävät lyhennettyä väliä sellaisenaan.
- [x] 4. API: `POST /api/v1/varaukset/{id}/lopetus`, vastaukseen kenttä `lopetettu`. Poista `armoaika`, `kirjauduttu` ja `rauennut`. rajapinta.md.
- [x] 5. Testit: poista ohitetut check-in-testit, ota käyttöön lopetuksen ja kiintiön testit, `Spec003LopetaEtuajassaTests` kriteerit 1–10.
- [x] 6. ADR 0010: `Booking.CanEndEarly`, jota `EndEarly` käyttää, ja toiminto `lopeta` Varaus-vastaukseen. Kriteeri 11.
- [x] 7. Lopetettua ei lopeteta uudelleen: `Booking.CanEndEarly` hylkää syyllä `jo-lopetettu` (409), joten `lopeta` poistuu toiminnoista ja lopeta-painike käyttöliittymästä. domain.md, rajapinta.md, käyttöliittymän sanakirjat. Kriteeri 12.

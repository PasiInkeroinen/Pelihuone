# Spec 014: Hallinnan täydennykset käyttöliittymää varten

## Tarina

Adminina haluan löytää käyttäjän nimellä tai osoitteella, nähdä voimassa olevat estot, korjata ja poistaa pelejä ja tiedotteita sekä avata kenen tahansa varauksen päivänäkymästä, jotta voin hoitaa hallinnan käyttöliittymässä ilman tunnisteiden kopiointia.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 20 Vain admin hakee käyttäjiä, näkee estot ja muokkaa sisältöä | `FindUsers`, `ListSuspensions`, `UpdateGame`, `RemoveGame`, `RemoveNews` (Application) |
| 21 Admin näkee ja hallitsee kenen tahansa varausta; opiskelija vain omaansa | `GetAvailabilityForDay`, `GetBooking` (Application) |
| 25, 8 Haku osoitteella ei palauta osoitetta | `FindUsers` (Application) |

## Lähtötila

Kuten spec 001:ssä. Lisäksi peli "Counter-Strike 2" ja tiedote "Uusi PC-7".

## Hyväksymiskriteerit

- [x] 1. 900: `GET /api/v1/kayttajat?haku=Pelaaja`. → 200, sivutettu lista: `id`, `nayttonimi`, `rooli`, `estettyAsti` (jos esto on voimassa). 123 ja 456 löytyvät, 900 ei.
- [x] 2. 900: `GET /api/v1/kayttajat?sahkoposti=opiskelija123@example.test`. → 123, eikä vastauksessa ole sähköpostiosoitetta. Tuntematon osoite → tyhjä lista.
- [x] 3. 123 hakee käyttäjiä. → 403 `ei-oikeutta`. Ilman hakuehtoa. → 400 `virheellinen-pyynto`.
- [x] 4. 456 on estetty. 900: `GET /api/v1/estot`. → Eston `id`, käyttäjä (`id`, `nayttonimi`), alku, loppu ja syy. Poistettu tai päättynyt esto ei näy.
- [x] 5. 900: `PUT /api/v1/pelit/{id}` uudella nimellä ja asennuksilla. → 200. `DELETE /api/v1/pelit/{id}`. → 204, ja peli puuttuu listasta. Tuntematon tunniste. → 404 `ei-loydy`.
- [x] 6. 900: `DELETE /api/v1/tiedotteet/{id}`. → 204, ja tiedote puuttuu listasta.
- [x] 7. 123 muokkaa tai poistaa pelin tai tiedotteen. → 403 `ei-oikeutta`.
- [x] 8. 123:lla on PC-4 10.00–11.00. Päivän saatavuudessa välillä on `varaus` (tunniste) adminille ja 123:lle, ei 456:lle eikä vierailijalle.
- [x] 9. 900 avaa 123:n varauksen tunnisteella (`GET /api/v1/varaukset/{id}`). → 200 ja varaajan näyttönimi.
- [x] 10. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.

## Ei-tavoitteet

- Käyttäjän poisto ja tietojen vienti.
- Pelitoiveiden moderointi ja äänestys (X7 auki).
- Vikailmoituksen käsittelytila.

## Tehtävät

- [x] 1. Application: `FindUsers`, `ListSuspensions`, `UpdateGame`, `RemoveGame`, `RemoveNews`; `GetAvailabilityForDay` palauttaa varauksen tunnisteen adminille ja omalle varaukselle.
- [x] 2. API: `GET /api/v1/kayttajat`, `GET /api/v1/estot`, `PUT` ja `DELETE /api/v1/pelit/{id}`, `DELETE /api/v1/tiedotteet/{id}`, kenttä `varaus`. rajapinta.md.
- [x] 3. Testit: use case -testit ja `Spec014HallintaTests` kriteerit 1–10.

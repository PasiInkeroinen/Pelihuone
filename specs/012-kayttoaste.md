# Spec 012: Käyttöaste

## Tarina

Adminina haluan nähdä, kuinka paljon pisteitä käytetään päivittäin ja pisteittäin, jotta tiedän, tarvitaanko lisää koneita tai muutetaanko aukioloaikoja (X8).

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 29 Käyttöaste lasketaan, ei tallenneta; jakso enintään 92 pv; vain admin | `GetUsage` (Application) |
| 2 Aukioloaika ja poikkeuspäivät | `GameRoom.OpenPeriod` (Domain) |
| 8, 11 Peruttu ei ole varattua aikaa; etuajassa lopetettu alusta uuteen loppuun | `Booking.IsActive`, `Booking.EndEarly` (Domain) |

Käyttöastetta ei tallenneta (kielto 6). Se lasketaan joka kysymyksellä varauksista, tapahtumista ja aukioloajoista.

## Lähtötila

Kuten spec 001:ssä (pe 15.1.2027 suljettu). Lisäksi:

- 123:lla on PC-4 ma 10.00–12.00.
- 456:lla on PC-5 ma 10.00–11.00 ja PC-5 ti 10.00–11.00, jonka 456 on perunut.
- Tapahtuma ke 13.00–16.00.

## Hyväksymiskriteerit

- [x] 1. 900: `GET /api/v1/kayttoaste?alku=2027-01-11&loppu=2027-01-15`. → 200: `alku`, `loppu`, `pisteet` (tunnus, varattu, aukiolo, käyttöaste), `paivat` (päivä, varattu, aukiolo, käyttöaste), `varauksia`, `perutut` syittäin ja `tapahtumat`. Ajat minuutteina, käyttöaste prosentteina yhden desimaalin tarkkuudella.
- [x] 2. PC-4: varattu 120, aukiolo 2160 (ma–to 4 × 540, pe suljettu), käyttöaste 5.6.
- [x] 3. Päivä 15.1.: aukiolo 0, ja `kayttoaste` puuttuu (nollalla ei jaeta).
- [x] 4. Peruttu varaus ei ole varattua aikaa, mutta näkyy kohdassa `perutut` syyllä `varaaja` (1 kpl).
- [x] 5. Tapahtuman 180 min näkyy kohdassa `tapahtumat`, ei pisteiden varattuna aikana.
- [x] 6. 123 lopettaa varauksensa etuajassa kello 11.00. → PC-4:n varattu on 60.
- [x] 7. Jakso 93 pv tai loppu ennen alkua. → 422 `virheellinen-aikavali`. `alku` puuttuu tai on väärää muotoa. → 400 `virheellinen-pyynto`.
- [x] 8. 123 kysyy. → 403 `ei-oikeutta`. Vierailija. → 401 `kirjautuminen-puuttuu`.
- [x] 9. Asetus `tilastojakson enimmäispituus` 7 pv. → Jakso 8 pv hylätään ilman uudelleenkäännöstä (kielto 9).
- [x] 10. **Tietosuoja:** vastauksessa ei ole nimiä, sähköpostia, koodia eikä tiivistettä.

## Ei-tavoitteet

- Tilastojen vienti tiedostoon (CSV, Excel).
- Käyttäjäkohtaiset tilastot muille kuin käyttäjälle itselleen (käytetty aika, spec 001).
- Kuvaajat backendissä. Käyttöliittymä piirtää ne (spec 010).

## Tehtävät

- [x] 1. Application: `GetUsage` ja `UsageView`; asetus tilastojakson enimmäispituudelle.
- [x] 2. API: `GET /api/v1/kayttoaste`. rajapinta.md.
- [x] 3. `Application.Tests`: `GetUsageTests`; `Api.Tests`: `Spec012KayttoasteTests` kriteerit 1–10.

# Spec 005: Kirjautuminen ja oma tili

## Tarina

Opiskelijana haluan kirjautua Xamkin sähköpostiosoitteellani ilman salasanaa, asettaa näyttönimen ja hyväksyä pelihuoneen säännöt, jotta voin varata pelipisteen. Kukaan muu ei saa nähdä osoitettani.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 20 Rooli tulee istunnosta joka pyynnöllä | `AuthenticateSession` (Application) |
| 22 Koodi vain sallitun domainin osoitteeseen; kertakäyttöinen, voimassa rajatun ajan, vain tiivisteenä; pyyntöraja | `LoginCode` (Domain), `RequestLoginCode`, `LoginWithCode` (Application) |
| 23 Istunto on voimassa, kunnes se päätetään tai vanhenee käyttämättömänä | `DeviceSession` (Domain), `AuthenticateSession`, `Logout` (Application) |
| 24 Näyttönimi ja sääntöjen hyväksyntä ennen varaamista | `User` (Domain), `SetDisplayName`, `AcceptGuidelines`, `BookStation` (Application) |
| 25 Sähköpostia, koodia ja tiivistettä ei näy missään | kaikki vastaukset ja loki |

## Lähtötila

Kuten [spec 001](001-varaa-pelipiste.md):ssä: kello on ma 11.1.2027 klo 8.00, käyttäjät 123, 456 ja 900 istuntoineen sekä huoneen säännöt versio 1. Lisäksi:

- **Sallitut domainit:** `edu.xamk.fi` ja `xamk.fi`.
- **Asetukset:** koodi on voimassa 10 min, koodia voi pyytää 3 kertaa 15 minuutin aikana, koodilla on 5 yritystä, ja istunto vanhenee 24 h:n käyttämättömyyden jälkeen.
- **Sähköposti:** testissä lähetetyt viestit tallentuvat listaan (`RecordingEmailSender`) eivätkä lähde mihinkään.

"Pyydä koodi X" tarkoittaa `POST /api/v1/kirjautuminen/koodi { sahkoposti: X }`. "Kirjaudu X K" tarkoittaa `POST /api/v1/kirjautuminen { sahkoposti: X, koodi: K }`.

## Hyväksymiskriteerit

### Koodin pyyntö (sääntö 22)

- [x] 1. Pyydä koodi `uusi@edu.xamk.fi`. → 202. Osoitteeseen lähtee yksi viesti, jossa on 6-numeroinen koodi.
- [x] 2. Kriteerin 1 vastauksessa ei ole koodia eikä sähköpostiosoitetta.
- [x] 3. Tuntemattomalle ja tunnetulle osoitteelle vastaus on sama (202 ja sama runko), joten vastauksesta ei voi päätellä, onko käyttäjä olemassa.
- [x] 4. Pyydä koodi `joku@gmail.com`. → 403 `domain-ei-sallittu`. Viestiä ei lähde.
- [x] 5. Pyydä koodi `  Uusi@EDU.Xamk.fi `. → 202. Osoite normalisoidaan, ja koodilla voi kirjautua osoitteella `uusi@edu.xamk.fi`.
- [x] 6. Pyydä koodi `ei-osoite`. → 422 `virheellinen-arvo`.
- [x] 7. Pyynnöstä puuttuu `sahkoposti`. → 400 `virheellinen-pyynto`.
- [x] 8. Pyydä koodi samaan osoitteeseen neljä kertaa peräkkäin. → Kolme ensimmäistä 202, neljäs 429 `liian-monta-pyyntoa`, ja otsake `Retry-After` on sekunteina.
- [x] 9. Kriteerin 8 jälkeen kelloa siirretään 15 min eteenpäin. Pyydä koodi. → 202.
- [x] 10. Tietokannassa koodista on vain tiiviste: tallennettu arvo ei ole koodi eikä sisällä sitä.
- [x] 11. Pyydä koodi kahdesti ja kirjaudu ensimmäisellä koodilla. → 401 `koodi-virheellinen`. Kirjaudu toisella. → 200. Vain uusin koodi käy.

### Kirjautuminen koodilla (säännöt 22 ja 23)

- [x] 12. Pyydä koodi ja kirjaudu sillä. → 200. Vastauksessa on `istunto` (43 merkkiä base64url) ja `kayttaja` (`id`, `rooli`).
- [x] 13. Uudella osoitteella kirjautuminen luo käyttäjän roolilla `opiskelija` ilman näyttönimeä.
- [x] 14. Konfiguraatiossa ensimmäisenä adminina oleva osoite saa kirjautuessaan roolin `admin`.
- [x] 15. Kirjaudu väärällä koodilla. → 401 `koodi-virheellinen`.
- [x] 16. Pyydä koodi, siirrä kelloa 10 min ja kirjaudu. → 401 `koodi-virheellinen`.
- [x] 17. Kirjaudu samalla koodilla kahdesti. → 200, sitten 401 `koodi-virheellinen`.
- [x] 18. Viiden väärän yrityksen jälkeen oikeakaan koodi ei kelpaa. → 401 `koodi-virheellinen`.
- [x] 19. Toiseen osoitteeseen lähetetty koodi ei kelpaa tälle osoitteelle. → 401 `koodi-virheellinen`.
- [x] 20. Pyynnöstä puuttuu `koodi`. → 400 `virheellinen-pyynto`.
- [x] 21. Kirjaudu kahdelta laitteelta (kaksi koodia, kaksi kirjautumista). → Kaksi eri istuntoa, ja molemmat toimivat.

### Istunto (sääntö 23)

- [x] 22. `GET /api/v1/oma` istunnolla. → 200: `id`, `nayttonimi`, `rooli`, `hyvaksyttySaantoversio` ja `voimassaOlevaSaantoversio`. Sähköpostia ei ole.
- [x] 23. Tuntematon istuntotunniste. → 401 `istunto-vanhentunut`.
- [x] 24. Istuntoa ei käytetä 24 tuntiin. → 401 `istunto-vanhentunut`.
- [x] 25. Istuntoa käytetään 20 h:n kohdalla ja uudelleen 40 h:n kohdalla. → Molemmat 200; käyttö pitää istunnon voimassa.
- [x] 26. `POST /api/v1/uloskirjautuminen`. → 204. Sama istunto antaa sen jälkeen 401 `istunto-vanhentunut`, mutta saman käyttäjän toinen istunto toimii yhä.
- [x] 27. Uloskirjautuminen ilman istuntoa. → 401 `kirjautuminen-puuttuu`.
- [x] 28. Tietokannassa istunnosta on vain tiiviste: tallennettu arvo ei ole istuntotunniste.

### Oma tili (sääntö 24)

- [x] 29. `GET /api/v1/oma` ilman istuntoa. → 401 `kirjautuminen-puuttuu`.
- [x] 30. `PUT /api/v1/oma/nayttonimi { nayttonimi: "Pelaaja X" }`. → 200, ja `/oma` näyttää uuden nimen.
- [x] 31. Näyttönimi `"X"`. → 422 `virheellinen-arvo`.
- [x] 32. Näyttönimeksi sähköpostiosoite. → 422 `virheellinen-arvo`.
- [x] 33. `POST /api/v1/oma/saannot-hyvaksytty`. → 200, ja `hyvaksyttySaantoversio` on voimassa oleva versio.
- [x] 34. Uusi käyttäjä varaa PC-4:n: ensin 422 `nayttonimi-puuttuu`, nimen jälkeen 422 `saannot-hyvaksymatta` ja hyväksynnän jälkeen 201.
- [x] 35. Säännöistä julkaistaan versio 2. Käyttäjä 123 varaa. → 422 `saannot-hyvaksymatta`. Hyväksynnän jälkeen → 201.
- [x] 36. Kun sääntöjä ei ole julkaistu, `POST /api/v1/oma/saannot-hyvaksytty`. → 404 `ei-loydy`.

### Roolit (sääntö 20)

- [x] 37. Koodilla kirjautunut opiskelija järjestää tapahtuman. → 403 `ei-oikeutta`.
- [x] 38. Kun käyttäjän rooli muuttuu adminiksi, se tulee voimaan heti seuraavassa pyynnössä samalla istunnolla: tapahtuman järjestäminen → 201.

### Tietosuoja (kiellot 8 ja 12)

- [x] 39. Koko specin aikana lokiin ei kirjoiteta sähköpostiosoitetta eikä kirjautumiskoodia.
- [x] 40. Järjestelmä lähettää sähköpostia vain kirjautumiskoodista. Varaus, peruminen ja tapahtuma eivät lähetä viestejä.
- [x] 41. **Tietosuoja:** Kaikkien tämän specin vastausten runko tarkistetaan kuten spec 001:n kriteerissä 50: ei sähköpostiosoitetta, ei 6-numeroista koodia, ei tiivistettä. Kirjautumisvastauksen `istunto`-kenttä on sallittu, koska se on käyttäjän oma tunniste.

Ajetaan myös Domain-testeinä: kriteerit 15–18 (`LoginCode.Redeem`), 24–26 (`DeviceSession`) ja 31–32 (`User.SetDisplayName`).

## Ei-tavoitteet

- Kampuksen SSO (ADR 0003).
- Salasanat, OAuth ja JWT.
- Roolin antaminen API:n kautta (spec 008). Tässä rooli muutetaan suoraan tietokantaan (kriteeri 38).
- Käyttäjän poistaminen ja tietojen lataaminen.
- Istuntojen listaus laitteittain.
- Sähköpostiviestin ulkoasu ja kieliversiot.

## Tehtävät

- [x] 1. Domain: `LoginCode` (luonti, `IsUsableAt`, `Redeem` yrityksineen), portit `ILoginCodeRepository` ja `IEmailSender`, `ICodeHasher.NewLoginCode` ja tunnukset `koodi-virheellinen`, `domain-ei-sallittu` ja `liian-monta-pyyntoa`.
- [x] 2. Application: `RequestLoginCode`, `LoginWithCode`, `Logout`, `GetOwnAccount`, `SetDisplayName` ja `AcceptGuidelines` testeineen (`RecordingEmailSender`, `FakeCodeHasher`).
- [x] 3. Infrastructure: `LoginCodes`-taulu ja migraatio, `EfLoginCodeRepository` ja `SmtpEmailSender` (kehityksessä viestit kansioon, ei lokiin).
- [x] 4. API: `AuthController` ja `AccountController`, `Retry-After`-otsake.
- [x] 5. `Api.Tests`: `Spec005KirjautuminenTests` kriteerit 1–41 järjestyksessä ja lokin tarkistus.

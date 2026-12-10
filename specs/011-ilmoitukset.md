# Spec 011: Sähköposti-ilmoitukset

## Tarina

Opiskelijana haluan sähköpostin, kun varaukseni perutaan tai huoneeseen tulee turnaus, jotta en tule paikalle turhaan. Adminina haluan tiedon vikailmoituksesta ja nähdä, jos ilmoitus ei lähtenyt (E1, X4).

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 27 Ilmoitukset tallennetaan samassa yksikössä; vastaanottajat lajeittain | `OrganizeRoomEvent`, `CancelRoomEvent`, `CancelBooking`, `Suspend`, `ReportFault` (Application) |
| 28 Lähetys tallennuksen jälkeen, vastaanottajan kielellä, yritysraja, piilokopiot | `SendPendingNotifications` (Application), `Notification` (Domain) |
| 31 Kieli suomi tai englanti | `User.SetLanguage` (Domain), `SetLanguage` (Application) |
| 8 Ei sähköpostia, koodia eikä tiivistettä vastauksissa, lokissa eikä viestin sisällössä | kaikki |
| 20 Vain admin näkee jonon ja lähettää uudelleen | `ListNotifications`, `SendPendingNotifications` (Application) |

Lähetys tapahtuu saman pyynnön lopussa ennen vastausta ([ADR 0007](../docs/adr/0007-ilmoitukset-jonosta-pyynnon-lopussa.md)).

## Lähtötila

Kuten spec 001:ssä. Lisäksi:

- 123:n kieli on suomi ja 456:n englanti. Molemmilla tapahtumailmoitukset ovat päällä.
- `789` on opiskelija, jolla on näyttönimi `Pelaaja 789`, hyväksytyt säännöt ja tapahtumailmoitukset pois.
- SMTP toimii (`RecordingEmailSender`). Yritysraja 3, piilokopioryhmä 50, lähetysraja 500.

## Hyväksymiskriteerit

### Tapahtumat ja perutut varaukset

- [x] 1. 123:lla on PC-4 ti 10.00–11.00. 900 järjestää tapahtuman "Turnaus" ti 9.00–16.00. → 201, ja ennen vastausta on lähetetty: 123:lle suomeksi "varauksesi peruttiin" (piste, aika, tapahtuman nimi) ja 456:lle englanniksi "uusi tapahtuma" (nimi, aika). 789 ja 900 eivät saa viestiä.
- [x] 2. Tapahtumaviesti lähtee piilokopioina: viestin näkyvä vastaanottaja on lähettäjä itse, eivätkä vastaanottajat näe toistensa osoitteita. Viestin aiheessa ja rungossa ei ole sähköpostiosoitetta, 6-numeroista koodia eikä tiivistettä.
- [x] 3. 900 peruu tapahtuman. → 123 ja 456 saavat ilmoituksen perumisesta omalla kielellään. 789 ja 900 eivät saa.
- [x] 4. 900 peruu 123:n varauksen. → 123 saa ilmoituksen (peruja `admin`). 123 peruu oman varauksensa. → Ilmoitusta ei lähde.
- [x] 5. 900 estää 456:n ti 0.00 – ke 0.00, kun 456:lla on varaus ti 10.00–11.00. → 456 saa yhden englanninkielisen viestin: eston loppu, syy ja peruttu varaus.
- [x] 6. 123 tekee vikailmoituksen PC-4:stä. → 900 saa viestin: piste, kuvaus ja ilmoittajan näyttönimi `Pelaaja 123`.

### Jono

- [x] 7. SMTP heittää virheen. 900 järjestää tapahtuman. → 201, tapahtuma on tallessa, ja `GET /api/v1/ilmoitukset?tila=odottaa` (admin) näyttää ilmoitukset tilassa `odottaa` ja yrityksiä 1.
- [x] 8. SMTP toimii taas. Seuraava ilmoituksia tuottava pyyntö (900 peruu 123:n varauksen) lähettää myös jonossa odottaneet.
- [x] 9. Kolme epäonnistunutta yritystä. → Tila `epaonnistunut`, eikä seuraava pyyntö yritä enää. 900: `POST /api/v1/ilmoitukset/laheta`. → 200, ilmoitukset lähetetään ja tila on `lahetetty`.
- [x] 10. Piilokopioryhmä 2 ja viisi tapahtumailmoituksen vastaanottajaa samalla kielellä. → 3 viestiä.
- [x] 11. Lähetysraja 3 ja viisi vastaanottajaa. → 3 lähtee, 2 jää tilaan `odottaa`.
- [x] 12. Jonon vastauksessa on laji, tila, yritykset, luontihetki ja vastaanottajan näyttönimi, ei sähköpostia. 123 lukee jonon. → 403 `ei-oikeutta`.

### Oma tili

- [x] 13. 123: `PUT /api/v1/oma/ilmoitukset { tapahtumat: false }`. → 200. Uusi tapahtuma ei tuota 123:lle viestiä, mutta tapahtuman perumasta varauksesta tulee viesti.
- [x] 14. 123: `PUT /api/v1/oma/kieli { kieli: "en" }`. → 200, ja seuraava ilmoitus on englanniksi. Kieli `sv`. → 400 `virheellinen-pyynto`.
- [x] 15. `GET /api/v1/oma` sisältää `kieli` ja `tapahtumailmoitukset`.

### Kirjautumiskoodi ja tietosuoja

- [x] 16. Kirjautumiskoodi lähtee heti eikä näy jonossa (spec 005 ennallaan).
- [x] 17. **Tietosuoja:** vastauksissa ja lokissa ei ole sähköpostia, koodia eikä tiivistettä.

Ajetaan myös Domain-testeinä: kriteerit 9 (yritysraja) ja 14 (kieli).

## Ei-tavoitteet

- Discord-, push- ja tekstiviesti-ilmoitukset.
- HTML-sähköpostit. Viesti on tekstiä.
- Muistutus ennen varauksen alkua ja ilmoitus lopetuksesta.
- Ilmoitusasetukset lajeittain muille kuin tapahtumille.

## Tehtävät

- [x] 1. Domain: `Notification`, `NotificationKind`, `NotificationStatus`, `Language`, `User.SetLanguage`, `User.WantsEventNotifications`, portti `INotificationRepository`; `IEmailSender` lähettää piilokopioina.
- [x] 2. Application: ilmoitusten tallennus use caseissa (sääntö 27), `NotificationTexts` (fi/en), `SendPendingNotifications`, `ListNotifications`, `SetLanguage`, `SetNotificationPreference`.
- [x] 3. Infrastructure: taulu ja migraatio `Ilmoitukset`; `SmtpEmailSender` piilokopioilla; asetukset `Pelihuone:Ilmoitukset`.
- [x] 4. API: `SendNotificationsFilter`, `GET /api/v1/ilmoitukset`, `POST /api/v1/ilmoitukset/laheta`, `PUT /api/v1/oma/kieli`, `PUT /api/v1/oma/ilmoitukset`. rajapinta.md.
- [x] 5. `Api.Tests`: `Spec011IlmoituksetTests` kriteerit 1–17; `RecordingEmailSender` osaa epäonnistua.

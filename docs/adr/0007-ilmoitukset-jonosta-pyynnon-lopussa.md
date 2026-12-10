# ADR 0007: Ilmoitukset jonosta saman pyynnön lopussa

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-07

## Konteksti

Asiakkaan mukaan ilmoitukset lähetetään sähköpostilla (X4). Uudesta tapahtumasta ilmoitetaan kaikille, ja perutun varauksen varaaja saa ilmoituksen (E1). Arkkitehtuuri.md kieltää taustaprosessit (kielto 7). Ensimmäisessä versiossa use case palauttaa, kenelle pitäisi ilmoittaa, mutta ei lähetä mitään (kielto 12).

Lähetyksen pitää olla luotettava: muutos ei saa jäädä tekemättä, jos SMTP ei vastaa, eikä ilmoitus saa kadota, jos lähetys epäonnistuu.

## Päätös

1. **Jono samassa yksikössä.** Use case, joka tuottaa ilmoituksen, tallentaa sen (`Notification`) samassa yksikössä (`IUnitOfWork`) kuin muutoksen. Ilmoitus on olemassa vain, jos muutos tallentui. Use case ei lähetä sähköpostia.
2. **Lähetys saman pyynnön lopussa.** Kun use case on onnistunut ja tallentanut, API kutsuu use casea `SendPendingNotifications` ennen vastausta. Se lähettää jonossa odottavat ilmoitukset ja merkitsee ne lähetetyiksi tai epäonnistuneiksi. Taustaprosessia ei ole (kielto 7 pysyy).
3. **Epäonnistunut jää jonoon.** Epäonnistunut ilmoitus lähetetään uudelleen seuraavan ilmoituksia tuottavan pyynnön lopussa tai kun admin pyytää sitä (`POST /api/v1/ilmoitukset/laheta`). Yritysten enimmäismäärä on asetus, ja sen jälkeen ilmoitus jää tilaan *epäonnistunut* adminin nähtäväksi.
4. **Suuri joukko piilokopioina.** Saman sisällön ja kielen ilmoitukset lähetetään yhtenä viestinä piilokopioina enintään asetuksen kokoisina ryhminä, jotta pyyntö ei veny satojen SMTP-yhteyksien mittaiseksi. Yhden pyynnön lähetysmäärä on rajattu asetuksella. Loput lähtevät seuraavassa pyynnössä.
5. **Vastaanottajan osoite haetaan lähetyshetkellä** käyttäjästä. Ilmoitus tallentaa vain käyttäjän tunnisteen, lajin, kielen ja sisällön, ei osoitetta (kielto 8).
6. **Kieli:** ilmoitus kirjoitetaan vastaanottajan kielellä (`User.Language`, suomi tai englanti).

## Seuraukset

- Kielto 12 muuttuu: "Älä lähetä sähköpostia use casesta. Tallenna ilmoitus jonoon samassa yksikössä; lähetys on `SendPendingNotifications`-use casen tehtävä."
- Testeissä `RecordingEmailSender` näkee lähetetyt viestit heti vastauksen jälkeen, koska lähetys tapahtuu ennen vastausta.
- Pyynnön kesto kasvaa lähetyksen verran. Raja ja piilokopioryhmät pitävät keston kohtuullisena.
- Jos SMTP ei vastaa, muutos onnistuu silti, ja admin näkee jonossa odottavat ja epäonnistuneet ilmoitukset.

## Harkitut vaihtoehdot

- **Taustapalvelu (`BackgroundService`) lähettää jonosta.** Luotettavampi ajoitus, mutta kumoaa kiellon 7 ja vaatii ajastimen testaamisen.
- **Lähetys suoraan use casessa.** Hylätty: SMTP-virhe joko kaataisi muutoksen tai hukkaisi ilmoituksen.

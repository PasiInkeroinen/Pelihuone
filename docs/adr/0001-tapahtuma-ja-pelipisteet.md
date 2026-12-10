# ADR 0001: Tapahtuma ja pelipisteet

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-03

## Konteksti

Tilaus vaatii kahta asiaa: samaa pelipistettä ei saa antaa kahdelle samaan aikaan, eikä tapahtuman aikana ole yksittäisvarauksia (tilaus, säännöt 1 ja 2). Tapahtuma varaa aina koko huoneen (E2), ja se on etusijalla: sen ajalle osuvat varaukset perutaan (E1).

Huoneessa on 6 PC:tä, Switch, PS5 ja yksi TV. Asiakas vastasi X1:ssä, että konsolit muodostavat yhden konsolipisteen. [arkkitehtuuri.md](../../arkkitehtuuri.md) puolestaan vaatii, että PS5 ja Switch TV:llä eivät ole varattuina samaan aikaan mutta Switch käsikonsolina on. Arkkitehtuuri.md ohittaa tilauksen.

Ratkaistavaksi jää kaksi kysymystä: miten tapahtuma esitetään, ja ovatko konsolit yksi vai kaksi pelipistettä.

## Päätös

1. **Tapahtuma on oma käsitteensä** (`RoomEvent`). Se kuuluu pelihuoneelle eikä yhdellekään pelipisteelle. Se ei ole varaus jokaiselle pisteelle. Sääntö 15 tarkistaa varauksen tapahtumia vasten, ja sääntö 18 peruu tapahtuman luonnissa sen ajalle osuvat alkamattomat varaukset syyllä _tapahtuma_.
2. **PS5 ja Switch ovat erillisiä pelipisteitä** (`PS5`, `SWITCH`), ja pisteitä on yhteensä 8. Yhteinen TV ei ole pelipiste vaan sääntö 17: PS5-varaus ja TV-tilassa oleva Switch-varaus eivät ole päällekkäin. Switch-varauksella on käyttötapa, TV tai käsikonsoli (sääntö 7).

## Seuraukset

- Tapahtuman luonti on yksi kirjoitus ja varausten peruminen samassa yksikössä. Pisteiden lisääminen ei muuta tapahtumaa.
- Kun piste lisätään tai poistetaan, kaikki tapahtumat koskevat sitä automaattisesti.
- Saatavuus lasketaan kolmesta lähteestä: varaukset, tapahtumat ja aukioloaika.
- Kaksi käyttäjää voi pelata samaan aikaan konsoleilla, jos Switch on käsikonsolina. Tämä on tilauksen X10-vastausta laajempi.
- Jos asiakas pysyy konsolipisteen kannalla, `PS5` poistetaan käytöstä ja `SWITCH` pakotetaan TV-tilaan. Koodimuutosta ei tarvita, mutta tämä ADR korvataan.

## Harkitut vaihtoehdot

- **Tapahtuma varauksina jokaiselle pisteelle.** Hylätty: uusi piste jäisi tapahtuman ulkopuolelle, ja tapahtuman peruminen tarkoittaisi kahdeksaa perumista.
- **Yksi konsolipiste** (tilaus X1). Hylätty, koska arkkitehtuuri.md vaatii käsikonsolitilaa.
- **TV pelipisteenä, konsolit sen lisävarusteina.** Hylätty: käsikonsolina pelaava Switch varaisi turhaan TV:n.


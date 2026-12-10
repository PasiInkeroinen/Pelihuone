# ADR 0004: Ensimmäisen version rajaus

- **Tila:** Korvattu ([ADR 0005](0005-toinen-versio-kaikki-lisavaatimukset.md), 2026-12-07)
- **Päivämäärä:** 2026-12-03

## Konteksti

Lisävaatimukset (tilaus, Lisävaatimukset) laajentavat tilausta selvästi: ilmoitukset sähköpostilla, web- ja mobiilikäyttöliittymä, Xamkin värit, teemat, kaksi kieltä, käyttöastetilastot ja pohjapiirros. Kysymys X9 ("mikä on pakollista ensimmäisessä versiossa") on auki. [arkkitehtuuri.md](../../arkkitehtuuri.md) listaa nämä ei-tavoitteiksi.

## Päätös

Ensimmäinen versio on **backend**, joka toteuttaa tilauksen viisi ehdotonta sääntöä ja niitä tukevat säännöt 1–25 ([domain.md](../domain.md)). Siitä rajataan pois:

| Lisävaatimus | Tässä versiossa |
|--------------|-----------------|
| Ilmoitukset (E1, X4) | Use case palauttaa, kenelle pitäisi ilmoittaa. Ei lähetystä. |
| Käyttöliittymä, värit, teemat, kielet (L3) | Ei. API on valmis käyttöliittymälle. |
| Käyttöastetilastot (X8) | Ei. Käytetty aika on saatavilla käyttäjäkohtaisesti. |
| Pohjapiirros, kuvat | Pisteellä on sijainti, mutta tiedostoja ei tallenneta. |
| Pelilista, toivelista, vikailmoitus, säännöt, Discord-linkki | Kyllä, tallennettavana sisältönä. |

## Seuraukset

- Ilmoitukset voi lisätä myöhemmin lukemalla use casen paluuarvon. Sääntöihin ei tarvitse koskea.
- Asiakkaalle kerrotaan, että ensimmäinen versio ei vielä korvaa Discord-kanavan ilmoituksia.

## Harkitut vaihtoehdot

- **Kaikki lisävaatimukset kerralla.** Hylätty: käyttöliittymä ja ilmoitukset kaksinkertaistaisivat työn ennen kuin säännöt on todistettu.

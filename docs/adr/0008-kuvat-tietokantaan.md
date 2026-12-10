# ADR 0008: Kuvat tietokantaan

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-07

## Konteksti

Tilaus pyytää kuvan tilasta ja pohjapiirroksen koneiden sijoittelusta (Tieto tilasta). Ensimmäinen versio tallensi vain pisteen sijainnin ruudukossa (`Position`), ei tiedostoja (ADR 0004). Tallennus on tähän asti ollut yksi SQLite-tiedosto (arkkitehtuuri.md, Teknologiat: "yksi tiedosto, ei palvelinta").

## Päätös

1. Kuvat (`RoomImage`) tallennetaan SQLiteen tavuina sisältötyypin, lajin (*kuva tilasta* tai *pohjapiirros*), kuvatekstin ja lisäyshetken kanssa.
2. Sallitut tyypit ovat JPEG, PNG ja WebP, ja tyyppi tarkistetaan tiedoston alusta, ei pelkästä nimestä. Enimmäiskoko ja kuvien enimmäismäärä ovat asetuksia (kielto 9).
3. Pohjapiirroksia on enintään yksi; uusi korvaa vanhan. Kuvia tilasta voi olla useita.
4. Kuva jaetaan omasta reitistään (`GET /api/v1/kuvat/{id}`) välimuistiotsakkeiden kanssa. Listaus palauttaa vain tiedot, ei tavuja.
5. Huonekartta piirretään käyttöliittymässä pelipisteiden sijainneista. Pohjapiirros on sen taustakuva, jos sellainen on.

## Seuraukset

- Varmuuskopio on edelleen yksi tiedosto.
- Tietokanta kasvaa kuvien verran. Raja pitää kasvun pienenä: muutama kuva, enintään asetuksen kokoisia.
- Kuvaa ei muokata eikä pienennetä palvelimella (ei kuvakirjastoa, kielto 13). Admin lataa sopivan kokoisen kuvan.

## Harkitut vaihtoehdot

- **Tiedostot levylle, tietokantaan viite.** Hylätty: varmuuskopioon tulisi kaksi asiaa, ja tiedostot ja viitteet voivat erkaantua.

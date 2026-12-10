# Spec 013: Kuvat tilasta ja pohjapiirros

## Tarina

Vierailijana haluan nähdä kuvan tilasta ja pohjapiirroksen, jossa koneet ovat, jotta löydän paikalle ja tiedän, mikä kone on mikä. Adminina haluan ladata ja vaihtaa kuvat itse.

## Säännöt

| Sääntö | Paikka |
|--------|--------|
| 30 JPEG, PNG tai WebP tiedoston alusta; enintään 5 Mt; kuvateksti enintään 200 merkkiä; kuvia tilasta enintään 10; yksi pohjapiirros | `RoomImage.Create` (Domain), `UploadImage` (Application) |
| 20 Admin lataa ja poistaa, kuka tahansa katsoo | `UploadImage`, `RemoveImage` (Application) |

Kuvat tallennetaan SQLiteen ([ADR 0008](../docs/adr/0008-kuvat-tietokantaan.md)). Huonekartta piirretään käyttöliittymässä pisteiden sijainneista (spec 007) pohjapiirroksen päälle (spec 010).

## Lähtötila

Kuten spec 001:ssä. Kuvia ei ole. Testikuvat ovat pieniä kelvollisia PNG- ja JPEG-tiedostoja, jotka testi luo tavuina.

## Hyväksymiskriteerit

- [x] 1. 900: `POST /api/v1/kuvat` (multipart: `tiedosto`, `laji: "tila"`, `kuvateksti: "Pelihuone ovelta"`). → 201: `id`, `laji`, `kuvateksti`, `tyyppi` `image/png`, `koko` tavuina, `lisatty`.
- [x] 2. `GET /api/v1/kuvat` vierailijana. → 200, lista ilman tavuja. `GET /api/v1/kuvat/{id}`. → 200, `Content-Type: image/png`, samat tavut, `Cache-Control` ja `ETag`.
- [x] 3. Kaksi pohjapiirrosta (`laji: "pohjapiirros"`) peräkkäin. → Listassa on vain uusin, ja vanhan osoite palauttaa 404.
- [x] 4. Tekstitiedosto nimellä `kuva.png`. → 422 `virheellinen-kuva`.
- [x] 5. Yli 5 Mt kuva. → 422 `kuva-liian-suuri`. Asetus 1 Mt hylkää 2 Mt kuvan ilman uudelleenkäännöstä (kielto 9).
- [x] 6. 11. kuva tilasta. → 409 `kuvia-liikaa`. Pohjapiirros ei kuulu rajaan.
- [x] 7. Kuvateksti 201 merkkiä. → 422 `virheellinen-arvo`. Laji `logo`. → 400 `virheellinen-pyynto`.
- [x] 8. 900: `DELETE /api/v1/kuvat/{id}`. → 204, ja kuva palauttaa 404. Tuntematon tunniste. → 404 `ei-loydy`.
- [x] 9. 123 lataa tai poistaa kuvan. → 403 `ei-oikeutta`.
- [x] 10. `GET /api/v1/kuvat?laji=pohjapiirros` palauttaa vain pohjapiirroksen.
- [x] 11. **Tietosuoja:** vastauksissa ei ole sähköpostia, koodia eikä tiivistettä.

Ajetaan myös Domain-testeinä: kriteerit 4, 5 ja 7.

## Ei-tavoitteet

- Kuvan rajaus, pienennys tai muunnos palvelimella (ei kuvakirjastoa, kielto 13).
- Kuvat peleistä, tiedotteista tai käyttäjistä.
- Huonekartan ruudukon koko asetuksena: käyttöliittymä päättelee sen pisteiden suurimmista koordinaateista.

## Tehtävät

- [x] 1. Domain: `RoomImage`, `ImageKind`; tyypin tunnistus tiedoston alusta.
- [x] 2. Application: `UploadImage`, `RemoveImage`, `ListImages`, `GetImage`; asetukset koolle ja määrälle.
- [x] 3. Infrastructure: taulu ja migraatio `Kuvat` (`BLOB`).
- [x] 4. API: `GET /api/v1/kuvat`, `GET /api/v1/kuvat/{id}`, `POST /api/v1/kuvat`, `DELETE /api/v1/kuvat/{id}`. Pyynnön koon raja. rajapinta.md.
- [x] 5. Testit: `RoomImageTests`, `UploadImageTests`, `Spec013KuvatTests` kriteerit 1–11.

# ADR 0006: Käyttöliittymä Reactilla

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-07
- **Tarkennettu:** [ADR 0010](0010-aikaisin-alku-rajapinnasta.md) (kohta 4: rajapinnan varatuksi ilmoittamaa aikaa ja aikaisinta alkua aiempaa aikaa ei tarjota, ja varauksen ja tapahtuman painikkeet tulevat rajapinnan `toiminnot`-kentästä)

## Konteksti

Tilaus vaatii web- ja mobiilinäkymän Xamkin värein, vaalean ja tumman teeman sekä suomen ja englannin (L3, Käyttöliittymä). Backendin rajapinta on valmis ([rajapinta.md](../rajapinta.md)). Ulkoasu suunnitellaan Google Stitchillä, joka tuottaa HTML:ää ja Tailwind CSS:ää ja tarjoaa MCP-palvelimen koodausagentille ([stitch-kehote.md](../stitch-kehote.md)).

## Päätös

1. **Tekniikka:** Vite, React, TypeScript (`strict`), Tailwind CSS ja React Router. Testit: Vitest, React Testing Library ja jsdom. Rajapinnan tyypit generoidaan OpenAPI-kuvauksesta (`openapi-typescript`). Muita npm-paketteja ei lisätä (kielto 13 koskee myös npm:ää).
2. **Paikka:** kansio `web/` repon juuressa. Se on oma kokonaisuutensa eikä viittaa .NET-projekteihin. Ainoa rajapinta on HTTP.
3. **Yksi osoite:** `npm run build` kääntää käyttöliittymän kansioon `src/Pelihuone.Api/wwwroot/`, ja API jakaa sen samasta osoitteesta: staattiset tiedostot ja paluu `index.html`:ään muille kuin `/api`-poluille. Kehityksessä Viten proxy ohjaa `/api`-pyynnöt API:lle. CORS:ia ei tarvita.
4. **Säännöt eivät siirry käyttöliittymään.** Käyttöliittymä näyttää, mitä rajapinta palauttaa, ja kertoo hylkäyksen syyn. Se voi estää selvästi rikkinäisen syötteen (tyhjä kenttä), mutta päällekkäisyys, kiintiö, aukioloaika ja muut säännöt tarkistetaan vain backendissä.
5. **Kielet:** suomi ja englanti omina sanakirjoinaan (`web/src/i18n/fi.ts`, `en.ts`), ei kirjastoa. Molemmissa on samat avaimet, ja kääntäjä valvoo sen tyypillä. Virheen teksti haetaan `syy`-tunnuksella, ja rajapinnan suomenkielinen `viesti` on varateksti. Kirjautuneen kieli tallennetaan backendiin (`PUT /api/v1/oma/kieli`), jotta ilmoitus lähtee samalla kielellä (spec 011). Vierailijalle kieli muistetaan selaimessa.
6. **Teemat:** vaalea, tumma ja järjestelmän mukainen. Värit ovat CSS-muuttujina design-tokeneita, ja Xamkin värit ovat vain token-tiedostossa. Valinta muistetaan selaimessa.
7. **Istunto:** istuntotunniste säilytetään selaimen `localStorage`-muistissa, koska laiteistunto on tarkoitettu pysymään (ADR 0003). XSS-riskiä pienennetään: sisältö (säännöt, tiedotteet, kuvaukset) näytetään tekstinä eikä HTML:nä (`dangerouslySetInnerHTML` on kielletty), ja API lähettää Content-Security-Policy-otsakkeen.
8. **Mobiili** on samaa sovellusta kapealla näytöllä (responsiivinen). Natiivisovellusta ei tehdä.

## Seuraukset

- Arkkitehtuuri saa käyttöliittymän osan, Teknologiat-rivit, kansion `web/`, konventiot, kiellot 14 ja 15 ja testitason. Ne ovat [docs/arkkitehtuuri.md](../arkkitehtuuri.md):ssä; juuren tiedosto pysyy annettuna ([ADR 0011](0011-annettu-arkkitehtuuri-ennallaan.md)).
- Tarkistuksiin tulevat `npm run tarkista` (tyypit), `npm test` ja `npm run muotoile:tarkista` sekä `dotnet`-komennot.
- Käännetty `wwwroot/` ja `node_modules/` eivät ole repossa.
- Stitchin generoima koodi on lähtökohta, ei valmis koodi: kovakoodattu data vaihdetaan rajapintakutsuihin, tekstit sanakirjoihin ja värit tokeneihin.

## Harkitut vaihtoehdot

- **Blazor.** Pitäisi kaiken .NETissä, mutta Stitchin Tailwind-tuloste ja React-ekosysteemi sopivat Reactiin suoraan. Käyttäjä valitsi Reactin.
- **Next.js.** Palvelinrenderöinti ja oma palvelin ovat tarpeettomia, kun API jakaa staattiset tiedostot.
- **i18n-kirjasto (react-i18next).** Kaksi kieltä ja kiinteä avainjoukko eivät tarvitse kirjastoa.
- **TanStack Query.** Välimuisti ja uudelleenhaku olisivat hyödyllisiä, mutta näkymiä on vähän, ja pieni oma `fetch`-kääre riittää.
- **Playwright E2E -testit.** Hylätty tässä versiossa: kriteerit testataan komponentteina käsin kirjoitettua fake-rajapintaa vasten, ja backendin kriteerit ovat jo API-testeinä.

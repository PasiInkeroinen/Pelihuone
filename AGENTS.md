# AGENTS.md

Ohjeet agenteille ja kehittäjille, jotka työskentelevät tässä repossa.

Pelihuone on kampuksen pelihuoneen varausjärjestelmä: backend (.NET 10, ASP.NET Core, EF Core ja SQLite) ja React-käyttöliittymä (`web/`). Opiskelija varaa pelipisteen, admin järjestää koko huoneen varaavan tapahtuman, ja kuka tahansa näkee, mikä on vapaana.

## Lue ensin

1. **[arkkitehtuuri.md](arkkitehtuuri.md)** (juuressa): annettu arkkitehtuuri.
2. **[docs/arkkitehtuuri.md](docs/arkkitehtuuri.md)**: mitä annetusta on muutettu (ADR 0005–0010) ja kaikki voimassa olevat kiellot 1–15. Taulukko kertoo, mikä juuren osio on ennallaan, täydennetty tai korvattu.
3. **[docs/domain.md](docs/domain.md)**: sanasto ja säännöt 1–31 paikkoineen.
4. **Spec, jota työ koskee** ([specs/](specs/)), ja ADR:t, joihin se viittaa ([docs/adr/](docs/adr/)).

Tarvittaessa:

| Kun tarvitset | Lue |
|---------------|-----|
| rajapinnan reitit, kentät ja virheet | [docs/rajapinta.md](docs/rajapinta.md) |
| mitä asiakas tilasi | [docs/tilaus.md](docs/tilaus.md) |
| mitä huoneessa nähtiin, avoimet kysymykset ja tehdyt oletukset | [docs/havainnot.md](docs/havainnot.md) |
| työtapa, commit-viestit ja mitä repoon ei tallenneta | [docs/versiohallinta.md](docs/versiohallinta.md) |
| käyttöliittymän ulkoasu | [docs/stitch-kehote.md](docs/stitch-kehote.md) |

**Ristiriidassa** etusija on tässä järjestyksessä:

1. docs/arkkitehtuuri.md niissä osioissa, jotka sen taulukko nimeää muuttuneiksi
2. juuren arkkitehtuuri.md
3. muut dokumentit

## Älä muokkaa

- **Juuren arkkitehtuuri.md:tä.** Se on annettu. Kun annettu ei enää päde, kirjoita ADR ja päivitä docs/arkkitehtuuri.md ([ADR 0011](docs/adr/0011-annettu-arkkitehtuuri-ennallaan.md)).
- **Tiedostoa `kysymyksia vastauksia.txt`.** Se on asiakasvierailun alkuperäinen muistiinpano, ja tilaus.md ja havainnot.md perustuvat siihen.
- **Generoituja tiedostoja käsin:**
  - `web/src/api/schema.ts`: generoi komennolla `npm run api-tyypit`
  - `web/src/theme/fonts.css`: generoi skriptillä `web/scripts/fontit.ps1`
  - `src/Pelihuone.Infrastructure/Persistence/Migrations/`: uusi migraatio komennolla `dotnet ef migrations add` (ks. Käynnistys)
- **Salaisuuksia repoon.** Suola, ensimmäiset adminit ja SMTP-salasana ovat `dotnet user-secrets`-palvelussa, Stitchin avain ympäristömuuttujassa `STITCH_API_KEY` (docs/versiohallinta.md, Mitä ei repoon).

## Työskentelysäännöt

- **Spec ennen koodia.** Jokaisella muutoksella on spec kansiossa `specs/`. Jokainen kriteeri on testi, ja testattu kriteeri merkitään specissä `[x]`.
- **Nimet** tulevat domain.md:n Koodissa-sarakkeesta.
- **Kiellot 1–15** (docs/arkkitehtuuri.md, Kiellot) ovat voimassa koko koodissa.
- **Merkittävä päätös** kirjataan uutena ADR:nä kansioon `docs/adr/`.

## Pysähtymisen paikat

Pysähdy ja kysy, tai kirjaa kysymys tiedostoon `docs/havainnot.md`, ennen kuin

- lisäät NuGet- tai npm-paketin, jota juuren tai docs/arkkitehtuuri.md:n Teknologiat-taulukko ei nimeä
- lisäät projektin tai kansion, jota docs/arkkitehtuuri.md:n Kansiorakenne ei nimeä
- toteutat (!)-merkityn säännön (tällä hetkellä niitä ei ole)
- teet päätöksen, jota mikään spec, ADR tai domain.md ei kata
- muutat rajapinnan kenttää tavalla, joka rikkoo version (docs/rajapinta.md, Versio)
- huomaat, että dokumentit ovat ristiriidassa eikä yllä oleva etusijajärjestys ratkaise asiaa.

## Käynnistys

Tiivisteen suola ja ensimmäiset adminit ovat salaisuuksia:

```
dotnet user-secrets --project src/Pelihuone.Api set "Pelihuone:HashSalt" "<vähintään 16 merkkiä>"
dotnet user-secrets --project src/Pelihuone.Api set "Pelihuone:Huone:InitialAdmins:0" "<adminin osoite>"
dotnet run --project src/Pelihuone.Api
```

- **Tietokanta:** käynnistys ajaa migraatiot ja luo pelihuoneen ja pelipisteet `appsettings.json`:n osiosta `Pelihuone:Huone`, jos niitä ei vielä ole. Demodataa ei luoda.
- **Testikäyttäjät:** kehitysympäristössä (`dotnet run`, profiili `http`) kirjautumisnäkymässä on Testiopiskelija, Testiopiskelija 2 ja Testiadmin. Ne kirjautuvat ilman sähköpostikoodia ja määritellään tiedostossa `appsettings.Development.json`. Muussa ympäristössä niitä ei ole ([spec 015](specs/015-testikayttajat.md), [ADR 0009](docs/adr/0009-testikayttajat-kehitykseen.md)).
- **Esimerkkidata** (pelit, tiedotteet, tapahtumat, varaukset, pohjapiirros …) käynnissä olevaan API:in: `cd web && npm run testidata`. Uusi ajo ei luo kaksoiskappaleita.
- **Uusi migraatio:** `dotnet ef migrations add <Nimi> -p src/Pelihuone.Infrastructure -s src/Pelihuone.Infrastructure -o Persistence/Migrations`

Käyttöliittymä kehityksessä, kun API on käynnissä osoitteessa `http://localhost:5011`:

```
cd web
npm ci
npm run api-tyypit     # generoi src/api/schema.ts API:n OpenAPI-kuvauksesta
npm run dev            # Vite; /api ohjataan API:lle
npm run build          # kääntää käyttöliittymän kansioon src/Pelihuone.Api/wwwroot/, josta API jakaa sen
```

## Tarkistukset

Työ on valmis, kun kaikki nämä menevät läpi:

| Komento | Tulos |
|---------|-------|
| `dotnet build` | `0 Warning(s) 0 Error(s)` |
| `dotnet test` | kaikki läpi; mahdolliset ohitetut testit nimeävät (!)-säännön |
| `dotnet format --verify-no-changes` | ei muutoksia |
| `cd web && npm run tarkista` | ei tyyppivirheitä |
| `npm test` | kaikki läpi |
| `npm run muotoile:tarkista` | ei muutoksia |

- Windowsissa aja `npm test` PowerShellissä tai cmd:ssä. Git Bashin polku `/d/...` saa Vitestin lataamaan itsensä kahdesti, ja testit kaatuvat virheeseen "failed to find the runner".
- Specin jokainen kriteeri on testinä ja merkitty `[x]`.
- Kriteerit voi ajaa käsin HTTP:llä samoilla pyynnöillä kuin `Api.Tests` (tunnukset 123, 456, 900, PC-4).

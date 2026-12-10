# Arkkitehtuuri – muutokset annettuun

Juuren **[arkkitehtuuri.md](../arkkitehtuuri.md)** on annettu arkkitehtuuri, eikä sitä muokata ([ADR 0011](adr/0011-annettu-arkkitehtuuri-ennallaan.md)). Se kuvaa ensimmäisen version: backendin ilman käyttöliittymää ja ilmoituksia. Asiakas päätti, että toinen versio toteuttaa kaikki lisävaatimukset kerralla ([ADR 0005](adr/0005-toinen-versio-kaikki-lisavaatimukset.md)). Tämä tiedosto kertoo, mitkä annetun kohdat ovat sen vuoksi muuttuneet ja millä päätöksellä.

## Näin luet nämä kaksi tiedostoa

1. Lue juuren arkkitehtuuri.md.
2. Katso alla olevasta taulukosta, onko osio muuttunut:
   - **ennallaan:** juuren teksti on voimassa sellaisenaan.
   - **täydennetty:** juuren teksti on voimassa, ja tämän tiedoston samanniminen osio lisää siihen tai tarkentaa sitä.
   - **korvattu:** juuren teksti ei ole voimassa. Tämän tiedoston osio korvaa sen kokonaan.
3. Ristiriidassa järjestys on: tämä tiedosto (vain taulukossa nimetyissä osioissa), sitten juuren arkkitehtuuri.md ja sitten muut dokumentit.

| Juuren osio | Tila | Mitä muuttui | Päätös |
|-------------|------|--------------|--------|
| [Osat](#osat) | korvattu | Viides osa on käyttöliittymä `web/`. Säännöt ovat nyt 1–31. | ADR 0005, 0006 |
| [Teknologiat](#teknologiat) | täydennetty | Kuvat sekä käyttöliittymän alusta, kirjastot ja testit. | ADR 0006, 0008 |
| [Kansiorakenne](#kansiorakenne) | korvattu | Rakenne vastaa nykyistä koodia. | ADR 0005–0009 |
| [Suunta](#suunta) | täydennetty | Käyttöliittymä puhuu vain HTTP:tä. | ADR 0006 |
| [Konventiot](#konventiot) | täydennetty | Tilat ilman check-iniä, use casen metodi, DTO:t ja käyttöliittymä. | ADR 0005, 0006 |
| [Kiellot](#kiellot) | täydennetty | Kiellot 6, 7, 11, 12 ja 13 muutettu, kiellot 14 ja 15 uusia. | ADR 0005, 0006, 0007, 0010 |
| [Elinkaari](#elinkaari) | täydennetty | Ilmoitukset lähetetään pyynnön lopussa. | ADR 0007 |
| [Varauksen tilat ja varaa-use casen kulku](#varauksen-tilat) | täydennetty | Tilakaavio korvattu (ei check-iniä). Sekvenssikaavio ennallaan. | ADR 0005 |
| [Testit](#testit) | täydennetty | Käyttöliittymän testit, ilmoitus- ja sanakirjatesti, komennot. | ADR 0006, 0007 |
| [Ei-tavoitteet](#ei-tavoitteet) | korvattu | Käyttöliittymä, ilmoitukset, käyttöaste ja kuvat ovat nyt tavoitteita. | ADR 0005–0008 |
| [Valmis](#valmis) | täydennetty | Lopetus etuajassa, ilmoitukset, käyttöaste ja käyttöliittymä. | ADR 0005 |

Uusi muutos annettuun tehdään aina samalla tavalla: ensin ADR, sitten rivi tähän taulukkoon ja osion teksti alle.

## Osat

*Korvattu.* Neljä .NET-projektia testeineen ja selainkäyttöliittymä. Ei enempää.

| Osa | Saa tehdä |
|-----|-----------|
| **Domain** | Käsitteet, arvot ja säännöt, joiden Paikka on Domainissa (1–13, 30, 31; [domain.md](domain.md)). Tallennuksen rajapinnat (mitä tarvitaan, ei miten). Kellon rajapinta. Sähköpostin lähetyksen ja tiivistyksen rajapinnat. Ei viittauksia mihinkään. |
| **Application** | Use caset: yhden tekemisen kulku ja säännöt, joiden Paikka on Applicationissa (14–29). Lasketut näkymät: saatavuus, käytetty aika, käyttöaste. Ilmoitusten jono ja lähetys (ADR 0007). Sääntövirhe on paluuarvo. |
| **Infrastructure** | Tallennuksen toteutus (EF Core, SQLite), myös kuvat (ADR 0008). Kello. Sähköpostin lähetys. Kirjautumiskoodin tiiviste ja satunnaisuus. |
| **API** | HTTP sisään ja ulos: reitit, DTO:t, statuskoodit, istunnon tunnistus pyynnöstä, ilmoitusten lähetys pyynnön lopussa, käyttöliittymän staattiset tiedostot. Ei sääntöjä. |
| **Web** (`web/`) | Käyttöliittymä Reactilla: näkymät, kielet, teemat, rajapintakutsut. Näyttää, mitä rajapinta palauttaa, ja kertoo hylkäyksen syyn. Ei sääntöjä (kielto 14). |

Testiprojektit: `Domain.Tests` (säännöt 1–13 ilman mitään muuta), `Application.Tests` (use caset muistitallennuksella ja kiinteällä kellolla) ja `Api.Tests` (hyväksymiskriteerit HTTP:llä SQLitea vasten). Käyttöliittymän testit ovat kansiossa `web/tests/` (Vitest).

## Teknologiat

*Täydennetty.* Juuren taulukko on voimassa. Näillä riveillä on päätös:

| Tarve | Valinta | Miksi juuri tämä |
|-------|---------|------------------|
| Kuvat | SQLite `BLOB`, tyyppi tiedoston alusta (JPEG, PNG, WebP) | Yksi varmuuskopioitava tiedosto; ei kuvakirjastoa (ADR 0008). |
| Käyttöliittymän alusta | Node.js 26 LTS (`web/package.json`: `engines.node` `>=26`), npm, versiot kiinnitetty tarkasti (ei `^`) | Sama asennus jokaisella koneella. Node 26 on LTS huhtikuuhun 2029; Node 22 päättyy jo huhtikuussa 2027. |
| Käyttöliittymä | Vite, React, TypeScript (`strict`), React Router | Stitchin malli siirtyy Reactiin suoraan (ADR 0006). |
| Tyylit | Tailwind CSS, värit CSS-muuttujina (design-tokenit), tumma teema luokalla | Stitch tuottaa Tailwindia; Xamkin värit ovat yhdessä tiedostossa. |
| Kielet | Omat sanakirjat `fi.ts` ja `en.ts`, sama avaintyyppi | Kaksi kieltä ei tarvitse kirjastoa; kääntäjä valvoo puuttuvan käännöksen. |
| Rajapinnan tyypit | `openapi-typescript` (kehitysriippuvuus) API:n `/openapi/v1.json`-kuvauksesta | Kenttien nimet eivät mene ristiin backendin kanssa. |
| Käyttöliittymän testit | Vitest, React Testing Library, jsdom; fake-rajapinta käsin | Ei mock-kirjastoa (sama periaate kuin `Application.Tests`). |
| Muotoilu (web) | Prettier | Vastaa `dotnet format`ia. |

Käyttöliittymän `tsconfig.json`: `strict`, `noUnusedLocals`, `noUnusedParameters` ja `noUncheckedIndexedAccess`. Tyyppivirhe kaataa käännöksen.

Paketti, jota juuren tai tämän taulukon rivi ei nimeä, on pysähtymisen paikka (kielto 13).

## Kansiorakenne

*Korvattu.* Juuren rakenne on ensimmäisen version suunnitelma. Tämä on nykyinen rakenne.

```
Pelihuone.sln
global.json
Directory.Build.props
.editorconfig    (koodityyli ja muotoilu; myös Prettier lukee sen)
.gitattributes   (rivinvaihdot kuten .editorconfig)
.gitignore       (mitä ei repoon: docs/versiohallinta.md)
.mcp.json        (Stitchin MCP-palvelin; avain ympäristömuuttujasta STITCH_API_KEY, ei repossa)
AGENTS.md        (agentin ohje: mitä luetaan ensin, mihin ei kosketa, miten tarkistetaan)
arkkitehtuuri.md (annettu arkkitehtuuri; ei muokata)
kysymyksia vastauksia.txt   (asiakasvierailun muistiinpanot; tilaus.md:n ja havainnot.md:n lähde; ei muokata)
docs/            (tilaus, havainnot, domain, arkkitehtuurin muutokset, rajapinta, versiohallinta, Stitch-kehote)
  adr/           (päätökset NNNN-aihe.md)
  images/        (vierailun kuvat huoneesta; tällä hetkellä tyhjä)
specs/           (NNN-verbi-kohde.md)
src/
  Pelihuone.Domain/
    Rooms/        GameRoom.cs  GamingStation.cs  Platform.cs  StationStatus.cs  SwitchMode.cs  Position.cs
                  OpeningHours.cs  OpeningException.cs  BookingPolicy.cs
    Bookings/     Booking.cs  BookingStatus.cs (tallennettu)  BookingState.cs (laskettu, StatusAt)
                  CancellationReason.cs  TimeSlot.cs
    Events/       RoomEvent.cs
    Users/        User.cs  Role.cs  Language.cs  Email.cs  LoginCode.cs  DeviceSession.cs  Suspension.cs
    Catalog/      Game.cs  Installation.cs  GameRequest.cs  FaultReport.cs  NewsPost.cs  RoomGuidelines.cs
                  RoomImage.cs  ImageKind.cs
    Notifications/ Notification.cs  NotificationKind.cs  NotificationStatus.cs
    Shared/       Result.cs  Result{T}.cs  RuleViolation.cs  RuleCodes.cs (syy-tunnukset)  DetailFormat.cs  IClock.cs
    Ports/        IBookingRepository.cs  IRoomRepository.cs  IRoomEventRepository.cs  IUserRepository.cs
                  ISessionRepository.cs  ILoginCodeRepository.cs  ISuspensionRepository.cs  ICatalogRepository.cs
                  INotificationRepository.cs  ISystemSettings.cs  IEmailSender.cs  ICodeHasher.cs  IUnitOfWork.cs
  Pelihuone.Application/
                  (use case <Verbi><Kohde>.cs, sen pyyntö <Verbi><Kohde>Command.cs tai ...Query.cs ja vastauksen
                   tyypit, esim. BookingView.cs, BookingAction.cs (sallitut toiminnot, ADR 0010) tai OrganizedRoomEvent.cs,
                   ovat samassa kansiossa, kukin omassa tiedostossaan)
    Bookings/     BookStation.cs  CancelBooking.cs  MoveBooking.cs  ExtendBooking.cs  EndBookingEarly.cs
                  GetBooking.cs  ListOwnBookings.cs
                  BookingRules.cs (säännöt 14–17 ja 19, yhteiset varaukselle, siirrolle ja pidennykselle)
                  BookingAccess.cs (sääntö 21)
    Availability/ GetAvailabilityNow.cs  GetAvailabilityForDay.cs  GetUsedTime.cs
    Events/       OrganizeRoomEvent.cs  CancelRoomEvent.cs  ListRoomEvents.cs  GetRoomEvent.cs
    Auth/         RequestLoginCode.cs  LoginWithCode.cs  Logout.cs  AuthenticateSession.cs  GetOwnAccount.cs
                  SetDisplayName.cs  AcceptGuidelines.cs  SetLanguage.cs  SetNotificationPreference.cs
                  ListTestAccounts.cs  SignInAsTestAccount.cs  TestAccounts.cs   (testikäyttäjät, spec 015)
    Rooms/        AddStation.cs  MoveStation.cs  SetStationStatus.cs  RemoveStation.cs  ListStations.cs
    Access/       Suspend.cs  LiftSuspension.cs  ListSuspensions.cs  AssignRole.cs  FindUsers.cs
    Settings/     SetOpeningHours.cs  SetOpeningException.cs  RemoveOpeningException.cs  SetBookingPolicy.cs  GetSettings.cs
    Content/      ReportFault.cs  RequestGame.cs  PublishNews.cs  UpdateGuidelines.cs  UploadImage.cs  ...
    Notifications/ NotificationOutbox.cs  SendPendingNotifications.cs  ListNotifications.cs  NotificationTexts.cs
    Statistics/   GetUsage.cs
    Shared/       ICurrentUser.cs  Page.cs  Paging.cs  Permissions.cs (sääntö 20)
                  ConflictException.cs  UnitOfWorkExtensions.cs (ADR 0002)
  Pelihuone.Infrastructure/
    Persistence/  PelihuoneDbContext.cs  PelihuoneDbContextFactory.cs (dotnet ef)  Migrations/  Repositories/
                  EfUnitOfWork.cs  RoomImageContent.cs  *Converter.cs (aukioloajat, sijainti ja hetket sarakkeiksi)
                  DatabaseInitializer.cs  RoomSetup.cs (migraatiot ja alkuasetukset konfiguraatiosta; ei demodataa)
    Time/         SystemClock.cs
    Auth/         Sha256CodeHasher.cs  SmtpEmailSender.cs  SmtpSettings.cs
                  ConfiguredSystemSettings.cs (ISystemSettings konfiguraatiosta)
  Pelihuone.Api/
    Controllers/  BookingsController.cs  AvailabilityController.cs  RoomEventsController.cs  AuthController.cs  ...
                  TestAccountsController.cs (testikäyttäjät vain kehitysympäristössä, spec 015)
    Contracts/    (pyyntö- ja vastaus-DTO:t reiteittäin, rajapinta.md:n kentät: <Reitti>Request, <Reitti>Response
                   ja sisäkkäiset <Käsite>Dto)
                  Wire.cs (rajapinnan sanat ja muodot: tilat, alustat, käyttötavat, roolit, toiminnot, hetket ja päivät)
    Auth/         SessionAuthenticationHandler.cs  HttpCurrentUser.cs (ICurrentUser pyynnön istunnosta)
    Errors/       RuleViolationMapper.cs   (syy → statuskoodi + viesti)
                  ConflictExceptionHandler.cs   (tietokannan varmistus → 409 paallekkainen-varaus, ADR 0002)
    Notifications/ SendNotificationsFilter.cs  SendNotificationsAttribute.cs   (lähetys pyynnön lopussa, ADR 0007)
    Properties/   launchSettings.json (profiili http, portti 5011)
    wwwroot/      (käännetty käyttöliittymä, ei repossa)
    sahkopostit/  (kehitysympäristön sähköpostit .eml-tiedostoina, Pelihuone:Smtp:PickupDirectory; ei repossa)
    Program.cs    appsettings.json  appsettings.Development.json (testikäyttäjät, sähköpostikansio)
tests/
  Pelihuone.Domain.Tests/        (yksi tiedosto per entiteetti tai arvo)
                                 ArchitectureTests.cs  Fixture.cs (spec 001:n lähtötila)
  Pelihuone.Application.Tests/   Fakes/ (InMemory*Repository, FixedClock, RecordingEmailSender …) + yksi tiedosto per testattava use case
                                 ArchitectureTests.cs  TestWorld.cs (spec 001:n lähtötila)  TestScope.cs (yhden pyynnön use caset)  Time.cs
  Pelihuone.Api.Tests/           (yksi tiedosto per spec: Spec001VaraaPelipisteTests.cs …)
                                 SpecTestBase.cs  PelihuoneApiFactory.cs  ApiClient.cs  TestClock.cs  TestSystemSettings.cs  Times.cs
                                 CriterionAttribute.cs  CriterionOrderer.cs (kriteerit numerojärjestyksessä)
                                 Privacy.cs  LogCapture.cs  RecordingHandler.cs (tietosuojatesti)  RecordingEmailSender.cs
web/
  package.json  package-lock.json  vite.config.ts  tsconfig.json  index.html  .prettierrc  .prettierignore
  design/         (Stitchin vienti lähtökohdaksi; ei käännetä)
  public/         favicon.svg  fonts/ (itse jaetut fontit ja kuvakefontin osajoukko; lisenssit fonts/LICENSE.md)
  scripts/        fontit.ps1 (lataa fonttien osajoukot kansioon public/fonts/ ja generoi src/theme/fonts.css)
                  testidata.ts  testidata.mjs (npm run testidata: esimerkkidata rajapinnan kautta, spec 015)
  src/
    api/          client.ts  session.tsx  errors.ts  schema.ts (generoitu OpenAPI:sta; ei muokata käsin)
                  useLoad.ts  usePaged.ts  useSubmit.ts (haku, sivutus ja lomakkeen lähetys client.ts:n kautta)
                  storage.ts (selaimen muisti kielelle ja teemalle)
    i18n/         fi.ts  en.ts  index.tsx  format.ts (päivät, kellonajat ja kestot; aikavyöhyke Europe/Helsinki)
    theme/        tokens.css  theme.tsx  fonts.css (generoitu: scripts/fontit.ps1)
    components/   (yhteiset osat, yksi vietävä komponentti tiedostoa kohden: AppShell, StationCard, DayTimeline …
                   ja niiden apurit: daySlots.ts, fieldControl.ts, navigation.ts, iconNames.ts, useMediaQuery.ts)
    views/        public/  student/  admin/   (yksi tiedosto per näkymä)
    App.tsx  main.tsx  routes.tsx
  tests/          FakeApi.ts  render.tsx  setup.ts  viewport.ts
                  + specin kriteerit: spec<NNN>-<alue>.test.ts(x) (iso spec jaetaan alueittain: spec010-opiskelija.test.tsx …)
```

Alikansio on vain ryhmittely; namespace seuraa kansiota (`Pelihuone.Domain.Bookings`). Uusi kansio tai projekti on pysähtymisen paikka. Käyttöliittymässä sama koskee kansioita `web/src/`:n alla.

## Suunta

*Täydennetty.* Juuren neljä riippuvuuskieltoa ovat voimassa. Käyttöliittymä on niiden ulkopuolella: `web/` ei viittaa .NET-projekteihin, ja sen ainoa yhteys on HTTP (`/api/v1`) ja OpenAPI:sta generoidut tyypit. Sääntöjen numerot ovat nyt Applicationissa 14–29 ja Domainissa 1–13, 30 ja 31.

```mermaid
flowchart LR
    API["Pelihuone.Api<br/>controllerit, DTO:t, koodit"] --> APP["Pelihuone.Application<br/>use caset, säännöt 14–29"]
    APP --> DOM["Pelihuone.Domain<br/>käsitteet, säännöt 1–13, 30, 31, portit"]
    INF["Pelihuone.Infrastructure<br/>EF Core, SQLite, kello, SMTP"] --> APP
    INF --> DOM
    API -. "composition root" .-> INF
    WEB["web/<br/>React, kielet, teemat"] -. "HTTP /api/v1" .-> API
```

## Konventiot

*Täydennetty.* Juuren konventiot ovat voimassa näillä muutoksilla:

- **Tilat** *(korvaa juuren kohdan)*: tallennettu tila on `BookingStatus` (`Active`, `Cancelled`). Laskettu tila on `BookingState` (`Active`, `Cancelled`, `Ended`), jonka antaa `booking.StatusAt(now)`, eikä sitä tallenneta. Check-iniä ja raukeamista ei ole (sääntö 10 poistettu, C4).
- **Use case** *(tarkennus)*: metodi on `Task<Result<T>> Execute(<Verbi><Kohde>Command, CancellationToken)`. Nimi on `Execute` ilman `Async`-päätettä (poikkeus Perustan nimeämisohjeeseen). Pyyntö on `record`-tyyppi `...Command` tai `...Query` omassa tiedostossaan use casen vieressä.
- **DTO:t** *(tarkennus)*: sisäkkäinen tyyppi, jota käytetään sekä pyynnössä että vastauksessa, on `<Käsite>Dto` (`BookingPolicyDto`, `PositionDto`). Kentät ovat rajapinnan sanoja ja muotoja, ja muunnos niihin ja niistä tehdään tiedostossa `Contracts/Wire.cs`.
- **Käyttöliittymä** *(uusi)*: komponentti on funktio, nimi PascalCase, ja tiedostossa on yksi vietävä komponentti (`StationCard.tsx`). Ei `any`-tyyppiä. Rajapinnan tyypit tulevat vain generoidusta `schema.ts`:stä, ja kutsut kulkevat vain `api/client.ts`:n kautta. Näkyvä teksti tulee vain sanakirjasta (`t("varaa.otsikko")`), ei suoraan JSX:ään. Värit vain tokeneina (`bg-surface`, `text-primary`), ei heksakoodeina komponenteissa. Hetki näytetään pelihuoneen aikavyöhykkeessä (Europe/Helsinki), ei selaimen.
- **Käyttöliittymän testit** *(uusi)* ovat kriteerejä: `describe("spec 010")` ja `it("kriteeri 4: …")` samoilla tunnuksilla kuin spec (123, 456, 900, PC-4).

## Kiellot

*Täydennetty.* Koodi ja dokumentit viittaavat kieltoihin numerolla (esim. "kielto 14"), joten tässä ovat kaikki voimassa olevat kiellot. Merkintä kertoo, onko sanamuoto annettu vai muutettu.

1. *(annettu)* Älä tarkista päällekkäisyyttä, tapahtumaa, päiväkiintiötä tai TV:tä controllerissa. Niillä on Paikka `domain.md`:ssä (säännöt 14–17), ja se on use case.
2. *(annettu)* Älä tarkista aikavälin muotoa, kestoa tai aukioloaikaa use casessa tai controllerissa. Ne ovat Aikavälin, Varauksen ja Pelihuoneen omaa dataa (säännöt 1–4).
3. *(annettu)* Älä vie EF Corea, SQLiten nimeä tai `DbContext`iä Domainiin tai Applicationiin.
4. *(annettu)* Älä anna API:n ohittaa use casea ja kutsua tallennusta suoraan.
5. *(annettu)* Älä kutsu järjestelmän kelloa (`DateTime.Now`, `DateTimeOffset.UtcNow`) Domainissa tai Applicationissa. Nyt-hetki tulee `IClock`-rajapinnan kautta, jonka toteutus on Infrastructuressa. Testissä kello on kiinteä ja siirrettävä.
6. *(muutettu, ADR 0005: raukeamista ei ole)* Älä tallenna saatavuutta, käytettyä aikaa, päättynyt-tilaa tai käyttöastetta. Ne lasketaan joka kysymyksellä (`domain.md`, Lasketut näkymät). Päättynyt varaus on tietokannassa `Active`; `StatusAt(now)` kertoo totuuden.
7. *(muutettu, ADR 0005 ja 0007)* Älä aja taustaprosessia, ajastinta tai `BackgroundService`-palvelua estojen päättymiselle, istuntojen vanhenemiselle tai ilmoitusten lähetykselle. Kaikki lasketaan `now`-parametrista, ja ilmoitukset lähtevät pyynnön lopussa (ADR 0007).
8. *(annettu)* Älä tallenna kirjautumiskoodia selväkielisenä. Vain tiiviste. Älä palauta koodia, tiivistettä tai sähköpostiosoitetta missään vastauksessa tai lokissa; käyttäjä näkyy tunnisteena ja näyttönimenä.
9. *(annettu)* Älä kirjoita lukuja 30 min, 4 h, 60 pv, 24 h, 10 min, 15 min tai 7–21 koodiin. Ne ovat Varausasetuksia ja Aukioloaikoja, jotka luetaan Pelihuoneesta ja annetaan säännöille parametrina. Oletusarvot ovat vain `appsettings.json`:ssa ja testien kiinteistöissä.
10. *(annettu)* Älä nimeä tapahtumaa `Event`iksi. Se on `RoomEvent` (`domain.md`, Sanasto).
11. *(muutettu, ADR 0005: säännöt 10, 11 ja 16 on ratkaistu, joten luettelo on poistettu)* Älä toteuta (!)-merkittyä sääntöä ennen kuin merkki on poistettu `domain.md`:stä. Kirjoita sen testi, mutta merkitse se ohitettavaksi (`[Fact(Skip = "odottaa asiakkaan vahvistusta")]`). Tällä hetkellä (!)-merkittyjä sääntöjä ei ole.
12. *(muutettu, ADR 0007)* Älä lähetä sähköpostia use casesta. Kirjautumiskoodin lähettää `RequestLoginCode`; muut ilmoitukset use case tallentaa jonoon samassa yksikössä, ja ne lähettää `SendPendingNotifications` pyynnön lopussa. Discord-viestejä ei lähetetä.
13. *(muutettu, ADR 0006: myös npm)* Älä lisää NuGet- tai npm-pakettia, jota juuren tai tämän tiedoston Teknologiat-taulukko ei nimeä. Ei MediatR:ää, AutoMapperia, FluentValidationia, Serilogia eikä Moqia; käyttöliittymässä ei tilanhallinta-, lomake-, i18n-, päivämäärä- eikä mock-kirjastoa.
14. *(uusi, ADR 0006 ja 0010)* Älä tarkista sääntöä käyttöliittymässä (päällekkäisyys, kiintiö, aukioloaika, kesto, roolit). Käyttöliittymä lähettää pyynnön ja näyttää rajapinnan vastauksen. Se saa vain
    - estää tyhjän pakollisen kentän
    - piilottaa toiminnon, johon roolilla ei ole oikeutta
    - jättää tarjoamatta ajan, jonka rajapinta on ilmoittanut varatuksi tai joka on ennen rajapinnan antamaa aikaisinta alkua (`aikaisinAlku`)
    - piilottaa varauksen tai tapahtuman toiminnon, jota rajapinta ei ole antanut (`toiminnot`).

    Selaimen kello ei rajaa valintaa eikä päätä painikkeista. Se saa vain piirtää nykyhetken viivan ja ryhmitellä omat varaukset.
15. *(uusi, ADR 0006)* Älä näytä käyttäjän tai adminin kirjoittamaa sisältöä HTML:nä (`dangerouslySetInnerHTML`, `innerHTML`). Säännöt, tiedotteet ja kuvaukset ovat tekstiä; rivinvaihdot säilyvät.

## Elinkaari

*Täydennetty.* Juuren teksti on voimassa. Lisäksi ilmoitukset ([ADR 0007](adr/0007-ilmoitukset-jonosta-pyynnon-lopussa.md)):

- Use case tallentaa ilmoituksen jonoon samassa yksikössä kuin muutoksen. Ilmoitus on olemassa vain, jos muutos tallentui.
- API lähettää jonon saman pyynnön lopussa ennen vastausta (`SendNotificationsFilter` kutsuu `SendPendingNotifications`-use casea). Taustapalvelua ei ole (kielto 7).
- Epäonnistunut ilmoitus jää jonoon. Se lähetetään uudelleen seuraavan ilmoituksia tuottavan pyynnön lopussa tai kun admin pyytää sitä (`POST /api/v1/ilmoitukset/laheta`). Yritysten enimmäismäärä on asetus, ja sen jälkeen ilmoitus jää tilaan *epäonnistunut* (sääntö 28).

## Varauksen tilat

*Täydennetty.* Tämä tilakaavio korvaa juuren tilakaavion. Juuren varaa-use casen sekvenssikaavio on voimassa.

```mermaid
stateDiagram-v2
    [*] --> Active : Varaa (säännöt 1–7, 14–17, 19)
    Active --> Cancelled : Peru ennen alkua (9)<br/>syy: varaaja / admin / tapahtuma / esto
    Active --> Active : Lopeta etuajassa (11)<br/>loppu siirtyy lopetukseen
    Active --> Ended : laskettu, now ≥ loppu
    note right of Ended : ei tallenneta
```

Tietokantaan kirjoitetaan vain `Active` ja `Cancelled`. Etuajassa lopetettu varaus on `Active`, jonka loppu on siirretty ja lopetushetki kirjattu. *Päättynyt* on `booking.StatusAt(now)`-metodin tulos. Check-iniä ja raukeamista ei ole (sääntö 10 poistettu, C4, ADR 0005).

## Testit

*Täydennetty.* Juuren kolme tasoa ovat voimassa. Neljäs taso on käyttöliittymän testit, ja API-testit todistavat lisäksi lähetetyt ilmoitukset (`RecordingEmailSender`). Käyttöliittymän specin (010) kriteerit ovat kansiossa `web/tests/`.

| Taso | Projekti | Mitä todistaa | Mitä ei saa olla |
|------|----------|---------------|------------------|
| **Käyttöliittymän testit** | `web/tests/` (Vitest) | Spec 010:n kriteerit: näkymä näyttää rajapinnan vastauksen, lähettää oikean pyynnön, kertoo hylkäyksen syyn molemmilla kielillä, teema vaihtuu, kapea näyttö saa mobiilivalikon, sanakirjoissa on samat avaimet. Käsin kirjoitettu `FakeApi` vastaa kuten `rajapinta.md` kuvaa. | Ei oikeaa backendiä, ei mock-kirjastoa, ei tilannekuvatestejä (snapshot). |

Pakollisiin testeihin lisätään:

- **Ilmoitustesti** API-tasolla: muutos, joka tuottaa ilmoituksen, näkyy `RecordingEmailSender`issa ennen vastausta. Epäonnistunut SMTP ei kaada muutosta, ja ilmoitus jää jonoon (ADR 0007). Viestin sisällössä ei ole sähköpostiosoitetta eikä koodia.
- **Sanakirjatesti** käyttöliittymässä: `fi.ts`:llä ja `en.ts`:llä on samat avaimet, ja jokaisella rajapinnan `syy`-tunnuksella (`RuleCodes`) on käännös molemmilla kielillä.

Ohitettuja testejä ei tällä hetkellä ole, koska (!)-merkittyjä sääntöjä ei ole (kielto 11). Juuren "mitä ei testata" -listaan lisätään Tailwindin luokkien ulkoasu pikseleinä.

Komennot ja mitä niiden pitää tulostaa (korvaa juuren listan):

```
dotnet build                                     →  Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test tests/Pelihuone.Domain.Tests          →  Passed!, kesto alle 2 s
dotnet test                                      →  Passed! kaikki kolme projektia; mahdolliset Skipped-rivit nimeävät (!)-säännön
dotnet test --filter "FullyQualifiedName~Spec001" →  spec 001:n kriteerit järjestyksessä 1…50
dotnet format --verify-no-changes                →  ei muutoksia
cd web && npm ci                                 →  riippuvuudet package-lock.json:n mukaan
npm run tarkista                                 →  tsc --noEmit ilman virheitä
npm test                                         →  Vitest: kaikki läpi
npm run muotoile:tarkista                        →  Prettier: ei muutoksia
npm run build                                    →  käännös kansioon src/Pelihuone.Api/wwwroot/
```

## Ei-tavoitteet

*Korvattu.* Koottu specien ei-tavoitteista. Agentti ei rakenna näitä, vaikka ne tuntuisivat luontevilta:

- Ei Discord-viestejä, push-ilmoituksia eikä tekstiviestejä. Ilmoitukset ovat sähköposteja (ADR 0007).
- Ei HTML-editoria, ei muita kieliä kuin suomi ja englanti, ei muita teemoja kuin vaalea ja tumma. Ei natiivia mobiilisovellusta; mobiilinäkymä on sama sovellus kapealla näytöllä.
- Ei palvelinrenderöintiä eikä erillistä käyttöliittymäpalvelinta: API jakaa käännetyt tiedostot (ADR 0006).
- Ei CQRS:ää, ei domain-eventtejä, ei bounded contexteja, ei MediatR:ää.
- Ei pilveä, ei Dockeria, ei CI:tä, ei reverse proxya.
- Ei toista pelihuonetta tässä versiossa. Jokainen sääntö kulkee silti Pelihuoneen kautta.
- Ei salasanoja, ei OAuthia, ei JWT-kirjastoa: istuntotunniste on satunnainen merkkijono, jonka Infrastructure tallentaa.
- Ei taustaprosesseja.
- Ei naapurihakua eikä pelisuodatusta saatavuudessa. Ei kuvien muokkausta eikä pienennystä palvelimella.
- Ei check-iniä eikä raukeamista (sääntö 10 poistettu, C4).
- Ei lautapelejä, Steam Deckiä, fyysisiä pelikopioita, tallennustilan laskentaa.
- Ei automaattista jäähyä, ei toiveiden äänestystä, ei vikailmoituksen käsittelytilaa, ei toimintolokia, ei tilastojen vientiä tiedostoon.
- Käynnistys ei lisää demodataa. Pelipisteet, asetukset ja ensimmäinen pääkäyttäjä tulevat konfiguraatiosta tai API:n kautta. Kehityksen esimerkkidata syötetään rajapinnan kautta erikseen (`npm run testidata`, spec 015).

## Valmis

*Täydennetty.* Juuren kohdat ovat voimassa, paitsi viimeinen (ohitetut testit), jonka korvaa tämän listan viimeinen kohta. Lisäksi:

- Käynnissä olevan varauksen voi lopettaa etuajassa, ja piste vapautuu muille.
- Kun admin järjestää tapahtuman, perutut varaajat ja muut käyttäjät saavat sähköpostin omalla kielellään. Jos SMTP ei vastaa, tapahtuma syntyy silti ja ilmoitukset odottavat jonossa.
- Admin näkee käyttöasteen pisteittäin ja päivittäin, ja luku lasketaan varauksista eikä tallennu.
- Opiskelija varaa puhelimella ja tietokoneella samalla sovelluksella, suomeksi tai englanniksi, vaalealla tai tummalla teemalla. Käyttöliittymä kertoo hylkäyksen syyn valitulla kielellä.
- `dotnet build` tulostaa `0 Warning(s)`, `dotnet test` ja `npm test` menevät läpi, ja `npm run tarkista` ei löydä tyyppivirheitä.

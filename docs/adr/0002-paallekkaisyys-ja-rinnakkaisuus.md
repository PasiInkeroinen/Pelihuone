# ADR 0002: Päällekkäisyys ja rinnakkaisuus

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-03
- **Päivitetty:** 2026-12-10: check-in poistettiin ([ADR 0005](0005-toinen-versio-kaikki-lisavaatimukset.md)), joten voimassa oleva varaus on aina `Active`.

## Konteksti

Sääntö 14 on use casessa (`BookStation`): se lukee pisteen voimassa olevat varaukset ja hylkää päällekkäisen. Jos kaksi pyyntöä samalle pisteelle ja välille tulee yhtä aikaa, kumpikin voi lukea tilan ennen kuin toinen on kirjoittanut. Silloin molemmat onnistuvat, ja tämä on juuri tilauksen ongelma "sama kone luvattu kahdelle".

## Päätös

1. **Tarkistus ja tallennus tehdään samassa yksikössä** (`IUnitOfWork`, SQLiten kirjoitustransaktio). Use case aloittaa yksikön `BeginAsync()`-metodilla *ennen* tarkistuksia, kutsuu `CommitAsync()`-metodia kerran ja päättää yksikön aina `RollbackAsync()`-metodilla. Infrastructure toteuttaa aloituksen kirjoitustransaktiona (`BEGIN IMMEDIATE`). SQLite sallii vain yhden kirjoittajan kerrallaan, joten toinen pyyntö odottaa ja näkee ensimmäisen varauksen.
2. **Tietokannassa on varmistuksena uniikki-indeksi** (pelipiste, alku) voimassa oleville varauksille, eli tila ei ole *peruttu* (`WHERE Status <> 2`). Indeksin rikkominen muutetaan sääntövirheeksi `paallekkainen-varaus` (409).
3. Indeksi **ei korvaa** sääntöä 14. Se vartioi vain samaa alkuhetkeä, kun taas osittaisen päällekkäisyyden tunnistaa sääntö.

## Seuraukset

- Rinnakkaisuustesti ajetaan kahdesti: use case -tasolla ja `Api.Tests`-projektissa SQLitea vasten (spec 001, kriteeri 42).
- Kun data myöhemmin siirtyy toiseen tallennukseen (tilauksen reunaehto), uusi toteutus tarvitsee vastaavan yksikön. Portti `IUnitOfWork` pysyy ennallaan.
- Indeksin ehto käyttää tilan lukuarvoa, joten `BookingStatus.Cancelled` pitää arvonsa 2, vaikka check-inin arvo 1 poistettiin (ADR 0005).

## Harkitut vaihtoehdot

- **Pelkkä indeksi.** Hylätty: osittaisia päällekkäisyyksiä ei voi ilmaista uniikki-indeksinä.
- **Sovellustason lukko (`lock`, `SemaphoreSlim`).** Hylätty: toimii vain yhdessä prosessissa eikä vartioi tietokantaa.
- **Optimistinen samanaikaisuus versiokentällä pisteelle.** Toimiva, mutta tarpeeton, kun SQLite sarjallistaa kirjoitukset.

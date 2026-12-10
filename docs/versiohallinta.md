# Versiohallinta

Git. Yksi repo, jossa ovat dokumentit, specit, koodi ja testit.

## Haarat

- `main` on aina käännettävä, ja sen testit menevät läpi (`dotnet build` → `0 Warning(s)`, `dotnet test` → Passed).
- Jokainen spec tehdään omassa haarassaan: `spec/001-varaa-pelipiste`, `spec/002-jarjesta-tapahtuma`.
- Dokumenttimuutos ilman koodia tehdään haarassa `docs/<aihe>`, esim. `docs/domain-saannot`.
- Haara yhdistetään `main`-haaraan pull requestilla, kun specin hyväksymiskriteerit ovat testeinä ja läpi. Yhdistämisen jälkeen haara poistetaan.
- `main`-haaraan ei pushata suoraan eikä historiaa kirjoiteta uudelleen (`--force`).

## Spec ennen koodia

1. Spec kirjoitetaan kansioon `specs/` (`NNN-verbi-kohde.md`) ja yhdistetään ensin, tai se on haaran ensimmäinen commit.
2. Specin säännöt viittaavat [domain.md](domain.md):n numeroihin. Jos sääntöä ei ole, domain.md päivitetään samassa haarassa.
3. Jokainen hyväksymiskriteeri saa testin ennen toteutusta (testi on punainen, sitten vihreä).
4. Jos toteutuksessa tulee vastaan päätös, jota spec tai ADR ei kata, työ pysähtyy (AGENTS.md, Pysähtymisen paikat). Päätös kirjataan uutena ADR:nä tai kysymyksenä [havainnot.md](havainnot.md):hen.
5. Valmis kriteeri merkitään specissä `[x]`.

## Commit-viestit

Suomeksi, asiakkaan sanoin. Ensimmäinen rivi on enintään 72 merkkiä, imperatiivissa, ja siinä on specin numero hakasulkeissa:

```
[001] Hylkää päällekkäinen varaus samalla pelipisteellä

Sääntö 14 BookStation-use caseen. Tarkistus ja tallennus samassa
yksikössä (ADR 0002). Kattaa kriteerit 2 ja 42.
```

- Yksi asia per commit: sääntö ja sen testi samassa commitissa.
- Dokumenttimuutos: `[docs] …`. ADR: `[adr 0005] …`.
- `dotnet format` ajetaan ennen committia.

## Mitä ei repoon

- `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`, `TestResults/`
- `web/node_modules/` ja käännetty käyttöliittymä `src/Pelihuone.Api/wwwroot/`. `web/package-lock.json` on repossa, jotta `npm ci` asentaa samat versiot.
- SQLite-tiedostot (`*.db`, `*.db-shm`, `*.db-wal`)
- Salaisuudet: SMTP-salasana, tiivisteen suola ja ensimmäisten adminien osoitteet. Ne ovat `dotnet user-secrets`-palvelussa, eivät `appsettings*.json`-tiedostoissa.
- Oikeat sähköpostiosoitteet, kirjautumiskoodit tai tiivisteet testeissä tai esimerkeissä. Käytä keksittyjä osoitteita (`opiskelija123@example.test`).
- Demodata (arkkitehtuuri.md, Ei-tavoitteet).
- Kuvat tilasta, jotka eivät ole kansiossa `docs/images/`.

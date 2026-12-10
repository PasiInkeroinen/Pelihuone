# ADR 0003: Kirjautuminen sähköpostikoodilla

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-03

## Konteksti

Tilauksessa opiskelija tunnistetaan Xamk-tunnuksella (T1). Kampuksen kirjautumispalvelun käyttöön ei ole sovittu mitään, ja [arkkitehtuuri.md](../../arkkitehtuuri.md) kieltää salasanat, OAuthin ja JWT-kirjaston. Arkkitehtuuri.md:n mukaan kirjautuminen tehdään sähköpostiin lähetettävällä koodilla.

## Päätös

1. Käyttäjä pyytää koodia sähköpostiosoitteella. Osoitteen domainin on oltava **sallittujen domainien** listalla (asetus, esim. Xamkin domain). Näin vain Xamkin käyttäjät pääsevät sisään.
2. Koodi on 6 numeroa, ja se luodaan `RandomNumberGenerator`-luokalla. Se on kertakäyttöinen ja voimassa asetuksen verran (oletus 10 min). Tallennetaan vain SHA-256-tiiviste suolan kanssa.
3. Oikea koodi luo **laiteistunnon**: 32 satunnaista tavua base64url-muodossa. Pyynnöt tunnistetaan otsakkeesta `Authorization: Bearer <istuntotunniste>`. Istunto vanhenee käyttämättömänä (oletus 24 h), ja vanheneminen lasketaan `now`-hetkestä.
4. Liian tiheät koodipyynnöt samalle osoitteelle hylätään tunnuksella `liian-monta-pyyntoa` (429). Raja ja yritysten enimmäismäärä ovat asetuksia. Uusi koodi mitätöi osoitteen aiemmat koodit, joten kelpaavia koodeja on aina enintään yksi; koodin hyväksyminen ei riipu luontihetkien järjestyksestä.
4b. Koodi lähetetään vasta, kun se on tallennettu. Kehityksessä `SmtpEmailSender` kirjoittaa viestit kansioon (`Pelihuone:Smtp:PickupDirectory`) eikä lokiin.
5. Ensimmäiset adminit luetaan konfiguraatiosta (sähköpostiosoitteet). Muut adminit nimittää admin.

## Seuraukset

- Kirjautumiskoodi on ainoa sähköposti, jonka järjestelmä lähettää.
- Sähköpostiosoite, koodi ja tiiviste eivät näy missään vastauksessa eivätkä lokissa (kielto 8). Käyttäjä näkyy tunnisteena ja näyttönimenä.
- Kun kampuksen SSO joskus otetaan käyttöön, se korvaa käyttäytymiset `RequestLoginCode` ja `LoginWithCode`. Istunto ja roolit pysyvät ennallaan.

## Harkitut vaihtoehdot

- **Xamkin SSO (OIDC).** Hylätty tässä versiossa: siitä ei ole sopimusta, ja kirjastoja ei saa lisätä (kielto 13).
- **Salasanat.** Arkkitehtuuri.md kieltää ne.

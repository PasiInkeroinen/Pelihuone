# ADR 0010: Aikaisin alku ja sallitut toiminnot rajapinnasta, ei selaimen kellosta

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-10
- **Tarkentaa:** [ADR 0006](0006-kayttoliittyma-reactilla.md) (kohta 4) ja kiellon 14 ([docs/arkkitehtuuri.md](../arkkitehtuuri.md#kiellot))

## Konteksti

Kielto 14 ja ADR 0006 kieltävät sääntöjen tarkistuksen käyttöliittymässä. Käyttöliittymä saa estää vain tyhjän pakollisen kentän ja piilottaa toiminnon, johon roolilla ei ole oikeutta. Spec 010:n kriteeri 48 (tuntiruudukko, 2026-12-08) vaatii kuitenkin, että varattu, tapahtuman tai huollon peittämä tai mennyt tunti ei ole valittavissa ja että kuluvasta tunnista valitaan nykyhetkestä aikayksikköön pyöristäen. Ristiriitaa ei ratkaistu, kun kriteeri tehtiin.

Käyttöliittymä teki kolmea eri asiaa:

1. **Varattu, tapahtuman tai huollon peittämä aika** tulee rajapinnan vastauksesta (`varatut`, `tapahtumat`, `tila`). Käyttöliittymä ei päätä mitään, vaan jättää tarjoamatta sen, minkä backend on jo ilmoittanut varatuksi.
2. **Aikaisin valittava hetki** laskettiin selaimen kellosta ja aikayksiköstä (`earliestStart(Date.now(), aikayksikkö)`). Laskenta toisti säännöt 1 ja 4 sekä avoimen kysymyksen Y5 oletuksen ("kesken alkaneeseen aikayksikköön ei voi varata") käyttöliittymässä. Selaimen kello voi poiketa palvelimen kellosta, ja ennen asetusten latautumista käytettiin kovakoodattua 15 minuutin aikayksikköä (kielto 9).
3. **Varauksen ja tapahtuman painikkeet** valittiin selaimen kellon mukaan. Alkamattomalla varauksella oli peru-, siirrä- ja pidennä-painikkeet ja käynnissä olevalla lopeta-painike (`hasStarted` ja `isRunning`, `BookingActions.tsx`). Tulevalla tapahtumalla oli peru-painike (`AdminEventsView.tsx`). Tämä toisti säännöt 9, 11, 12 ja 13 käyttöliittymässä. Kun kellot poikkeavat toisistaan, painike voi näkyä, vaikka backend hylkää toiminnon, tai puuttua, vaikka backend sallisi sen.

## Päätös

1. Käyttöliittymä saa jättää tarjoamatta ajan, jonka rajapinta on ilmoittanut varatuksi, tapahtuman peittämäksi tai huollossa olevan pisteen ajaksi. Tämä on rajapinnan vastauksen näyttämistä, ei sääntö. Backend tarkistaa varauksen silti, ja hylkäyksen syy näytetään (spec 010 kriteeri 26).
2. Aikaisimman alun päättää backend. Päivän saatavuus (`GET /api/v1/saatavuus?paiva=`) palauttaa kentän `aikaisinAlku`: palvelimen nyt-hetki pyöristettynä ylöspäin aikayksikön rajalle. Sen laskee `BookingPolicy.EarliestStart(now)` säännön 4 tarkistuksen (`BookingPolicy.CheckWindow`) vieressä, joten säännöt 1 ja 4 ja Y5:n oletus ovat yhdessä paikassa.
3. Käyttöliittymä ei käytä selaimen kelloa eikä aikayksikköä valinnan rajana. Aikayksikkö (`GET asetukset`) on vain ±-painikkeiden askel, ja painikkeet ovat pois käytöstä, kunnes asetukset on haettu. Selaimen kello piirtää vain nykyhetken viivan ruudukkoon (spec 010 kriteeri 12).
4. Kieltoon 14 lisätään kaksi sallittua asiaa. Käyttöliittymä saa jättää tarjoamatta ajan, jonka rajapinta on ilmoittanut varatuksi tai joka on ennen rajapinnan antamaa aikaisinta alkua. Se saa myös piilottaa toiminnon, jota rajapinta ei ole antanut (`toiminnot`).
5. Sallitut toiminnot päättää backend. Varaus-vastauksessa ja Tapahtuma-vastauksessa on kenttä `toiminnot`: toiminnot, jotka pyytäjä voi tehdä nyt.
   - Varauksella toiminnot ovat `peru`, `siirra` ja `pidenna` ennen alkua (säännöt 9 ja 12) sekä `lopeta`, kun varaus on käynnissä (sääntö 11). Varaus-vastaus annetaan vain varaajalle ja adminille (sääntö 21).
   - Tapahtumalla toiminto on `peru` ennen alkua (sääntö 13) ja vain adminille (sääntö 20).
   - Toiminnot lasketaan samoilla Domain-tarkistuksilla, joita toiminnot itse käyttävät (`Booking.CanChange`, `Booking.CanEndEarly` ja `RoomEvent.CanCancel`). Siksi lista ja toiminnon tarkistus eivät voi erota toisistaan.
6. Käyttöliittymä näyttää varauksen ja tapahtuman painikkeet vain `toiminnot`-kentän mukaan. Selaimen kello saa vain esittää: se piirtää nykyhetken viivan (spec 010 kriteeri 12) ja ryhmittelee omat varaukset käynnissä oleviin ja tuleviin (kriteeri 27).
7. `toiminnot` ei ennakoi sääntöjä, jotka riippuvat pyynnön sisällöstä tai pyytäjän tilasta. Uuden välin säännöt (1–7 ja 14–17) ja esto (19) tarkistetaan pyynnön yhteydessä, ja hylkäys näytetään.

## Seuraukset

- Jos asiakas vastaa Y5:een toisin, muutos tehdään vain Domainiin (`BookingPolicy.EarliestStart`), ja käyttöliittymä seuraa rajapintaa. Sama koskee sääntöjä 9, 11, 12 ja 13: muutos Domainiin näkyy painikkeissa ilman käyttöliittymän muutosta.
- Rajapintaan tulee uudet kentät (`aikaisinAlku`, `toiminnot`). Lisäys ei muuta versiota ([rajapinta.md](../rajapinta.md), Versio).
- Selaimen ja palvelimen kellon ero ei enää piilota hetkeä tai toimintoa, jonka backend hyväksyisi.
- `aikaisinAlku` ja `toiminnot` vanhenevat, jos näkymä on pitkään auki. Käyttöliittymä voi silloin tarjota hetken, joka on jo mennyt, tai peru-painikkeen varaukselle, joka on jo alkanut. Backend hylkää pyynnön syyllä `menneisyydessa` tai `jo-alkanut`, ja syy näytetään. Sama koskee väliä, jonka joku muu varaa sillä välin.

## Harkitut vaihtoehdot

- **Tarkennetaan vain kieltoa 14, ja kellolaskenta jää käyttöliittymään.** Hylätty: Y5:n oletus ja säännöt 1 ja 4 olisivat kahdessa paikassa, ja selaimen kello voisi piilottaa sallitun hetken.
- **Noudatetaan kieltoa 14 kirjaimellisesti: kaikki aukioloajan tunnit ovat valittavissa.** Hylätty: käyttöliittymä tarjoaisi aikoja, joiden se tietää olevan varattuja, ja käyttäjä saisi hylkäyksen sen sijaan, että näkisi vapaat ajat.
- **Rajapinta antaa palvelimen kellon tai tilan `kaynnissa`, ja käyttöliittymä päättelee siitä painikkeet.** Hylätty: säännöt 9, 11, 12 ja 13 olisivat yhä käyttöliittymässä, eikä tila kerro, saako pyytäjän rooli perua tapahtuman (sääntö 20).
- **Kaikki painikkeet näkyvät aina, ja backend hylkää.** Hylätty: alkaneella varauksella olisi peru-painike, joka aina epäonnistuu (spec 010 kriteeri 28).

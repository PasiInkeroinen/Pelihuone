# ADR 0005: Toinen versio: kaikki lisävaatimukset kerralla

- **Tila:** Hyväksytty
- **Päivämäärä:** 2026-12-07
- **Korvaa:** [ADR 0004](0004-ensimmaisen-version-rajaus.md)

## Konteksti

Ensimmäinen versio (ADR 0004) on backend, joka toteuttaa säännöt 1–26, ja sen kriteerit ovat testeinä (specit 001, 002 ja 004–009). ADR 0004 rajasi lisävaatimukset pois ja hylkäsi vaihtoehdon "kaikki lisävaatimukset kerralla", koska säännöt piti ensin todistaa.

Säännöt on nyt todistettu. Tilaaja vastasi kysymykseen X9 ("mikä on pakollista ensimmäisessä versiossa"): kaikki lisävaatimukset tehdään kerralla. Perustelu: teemat, kaksi kieltä ja ilmoitukset vaikuttavat jokaiseen näkymään ja moneen use caseen. Niiden lisääminen jälkikäteen muuttaisi samoja tiedostoja kahdesti.

## Päätös

Toinen versio toteuttaa kaikki tilauksen lisävaatimukset:

| Lisävaatimus | Toteutus | Spec / ADR |
|--------------|----------|------------|
| Käyttöliittymä: Xamkin värit, vaalea ja tumma teema, suomi ja englanti, web- ja mobiilinäkymä (L3) | React-käyttöliittymä kaikille rooleille, responsiivinen | spec 010, [ADR 0006](0006-kayttoliittyma-reactilla.md) |
| Ilmoitukset sähköpostilla (E1, X4) | Jono samassa yksikössä, lähetys saman pyynnön lopussa | spec 011, [ADR 0007](0007-ilmoitukset-jonosta-pyynnon-lopussa.md) |
| Käyttöastetilastot (X8) | Laskettu näkymä adminille, ei tallenneta (kielto 6) | spec 012 |
| Kuva tilasta ja pohjapiirros | Kuvat SQLiteen, huonekartta pelipisteiden sijainneista | spec 013, [ADR 0008](0008-kuvat-tietokantaan.md) |
| Lopetus etuajassa (C3) | Sääntö 11 vahvistettu, (!) poistettu | spec 003 |
| Hallinnan täydennykset, joita käyttöliittymä tarvitsee | Käyttäjähaku, estolista, pelin muokkaus ja poisto, tiedotteen poisto, varauksen tunniste adminille | spec 014 |

Säännöt 10, 11 ja 16 ratkaistaan asiakkaan vastausten C3 ja C4 mukaan:

- **Sääntö 10 (check-in ja raukeaminen) poistetaan.** C4: "Jos varaaja ei saavu, ei tapahdu mitään. Varaus pysyy voimassa."
- **Sääntö 11 (lopetus etuajassa) vahvistetaan.** C3: "Varauksen voi lopettaa kesken, ja piste vapautuu."
- **Sääntö 16:** etuajassa lopetettu varaus kuluttaa kiintiötä alusta lopetukseen. Rauennutta tilaa ei ole.

## Seuraukset

- Juuren arkkitehtuuri.md:n Osat, Teknologiat, Kansiorakenne, kiellot 6, 7, 11 ja 12, tilakaavio sekä Ei-tavoitteet eivät enää päde sellaisinaan. Voimassa oleva teksti on [docs/arkkitehtuuri.md](../arkkitehtuuri.md):ssä; juuren tiedosto pysyy annettuna ([ADR 0011](0011-annettu-arkkitehtuuri-ennallaan.md)).
- **Rajapinta v1 muuttuu taaksepäin yhteensopimattomasti kahdessa kohdassa:** asetusten kenttä `armoaika` sekä varauksen tilat `kirjauduttu` ja `rauennut` poistetaan, koska sääntöä 10 ei ole. Versiota ei nosteta, koska v1:tä ei ole julkaistu eikä sillä ole asiakkaita ([rajapinta.md](../rajapinta.md), Versio). Julkaisun jälkeen sama muutos vaatisi v2:n.
- Tapahtuma ja perutut varaukset tuottavat nyt sähköpostin, joten tapahtuman järjestäminen näkyy kaikille käyttäjille. Ensimmäisen version lupaus "use case palauttaa, kenelle pitäisi ilmoittaa" säilyy: lista tallennetaan jonoon.
- Tietosuojakielto 8 koskee myös käyttöliittymää, ilmoituksia ja tilastoja. Sähköpostiosoite on vain vastaanottajakentässä, ei viestin sisällössä eikä lokissa.
- Toinen kampus (L2), naapurihaku ja pelisuodatus eivät kuulu lisävaatimuksiin, ja ne pysyvät ei-tavoitteina.

## Harkitut vaihtoehdot

- **Lisävaatimukset vaiheittain** (ensin käyttöliittymä, sitten ilmoitukset ja tilastot). Hylätty: teemat, kielet ja ilmoitukset koskevat kaikkia näkymiä, joten jokainen vaihe avaisi samat tiedostot uudelleen.
- **Sääntö 10 spec 003:n mukaan (check-in ja raukeaminen).** Hylätty: se on ristiriidassa asiakkaan vastauksen C4 kanssa.

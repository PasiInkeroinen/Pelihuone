namespace Pelihuone.Domain.Shared;

/// <summary>
/// Sääntövirheiden tunnukset (domain.md, Invariantit; rajapinta.md, Statuskoodit).
/// </summary>
public static class RuleCodes
{
    /// <summary>Sääntö 1: aikaväli on väärin päin, tyhjä tai ei aikayksikön rajalla.</summary>
    public const string InvalidTimeSlot = "virheellinen-aikavali";

    /// <summary>Sääntö 2: tila on suljettu osan aikavälistä.</summary>
    public const string Closed = "suljettu";

    /// <summary>Sääntö 3: varaus on lyhyempi kuin vähimmäiskesto.</summary>
    public const string TooShort = "liian-lyhyt";

    /// <summary>Sääntö 3: varaus on pidempi kuin enimmäiskesto.</summary>
    public const string TooLong = "liian-pitka";

    /// <summary>Sääntö 4: aikaväli alkaa ennen nyt-hetkeä.</summary>
    public const string InThePast = "menneisyydessa";

    /// <summary>Sääntö 4: aikaväli alkaa varaushorisontin jälkeen.</summary>
    public const string TooFarAhead = "liian-kaukana";

    /// <summary>Sääntö 5: varausasetukset eivät ole johdonmukaiset.</summary>
    public const string InvalidSettings = "virheelliset-asetukset";

    /// <summary>Sääntö 6: pelipiste ei ole käytössä.</summary>
    public const string StationNotInUse = "piste-ei-kaytossa";

    /// <summary>Sääntö 7: käyttötapa puuttuu tai ei sovi alustalle.</summary>
    public const string InvalidMode = "virheellinen-kayttotapa";

    /// <summary>Säännöt 9 ja 12: varaus tai tapahtuma on jo alkanut.</summary>
    public const string AlreadyStarted = "jo-alkanut";

    /// <summary>Sääntö 9: varaus tai tapahtuma on jo peruttu.</summary>
    public const string AlreadyCancelled = "jo-peruttu";

    /// <summary>Sääntö 11: varaus ei ole käynnissä, joten sitä ei voi lopettaa etuajassa.</summary>
    public const string NotInProgress = "ei-kaynnissa";

    /// <summary>Sääntö 11: varaus on jo lopetettu etuajassa, joten sitä ei lopeteta uudelleen.</summary>
    public const string AlreadyEnded = "jo-lopetettu";

    /// <summary>Arvo on rikki, esim. tyhjä nimi tai tunnus.</summary>
    public const string InvalidValue = "virheellinen-arvo";

    /// <summary>Varausta, tapahtumaa tai pelipistettä ei ole.</summary>
    public const string NotFound = "ei-loydy";

    /// <summary>Sääntö 20: toiminto vaatii kirjautumisen.</summary>
    public const string AuthenticationRequired = "kirjautuminen-puuttuu";

    /// <summary>Sääntö 14: pelipisteellä on jo päällekkäinen varaus.</summary>
    public const string OverlappingBooking = "paallekkainen-varaus";

    /// <summary>Sääntö 15: tapahtuma on aikavälin aikana.</summary>
    public const string RoomEventInProgress = "tapahtuma-kaynnissa";

    /// <summary>Sääntö 16: päiväkiintiö on täynnä.</summary>
    public const string DailyQuotaFull = "paivakiintio-taynna";

    /// <summary>Sääntö 17: yhteinen TV on varattu.</summary>
    public const string TvTaken = "tv-varattu";

    /// <summary>Sääntö 18: aikavälillä on jo tapahtuma.</summary>
    public const string OverlappingRoomEvent = "paallekkainen-tapahtuma";

    /// <summary>Sääntö 18: tapahtuman ajalle osuu jo alkanut varaus.</summary>
    public const string StartedBookingDuringRoomEvent = "alkanut-varaus-tapahtuman-ajalla";

    /// <summary>Sääntö 19: käyttäjä on estetty.</summary>
    public const string UserSuspended = "kayttaja-estetty";

    /// <summary>Säännöt 20 ja 21: roolilla ei ole oikeutta.</summary>
    public const string Forbidden = "ei-oikeutta";

    /// <summary>Sääntö 22: sähköpostin domain ei ole sallittujen listalla.</summary>
    public const string DomainNotAllowed = "domain-ei-sallittu";

    /// <summary>Sääntö 22: kirjautumiskoodi on väärä, vanhentunut, käytetty tai mitätöity.</summary>
    public const string InvalidCode = "koodi-virheellinen";

    /// <summary>Sääntö 22: kirjautumiskoodia on pyydetty liian tiheään.</summary>
    public const string TooManyRequests = "liian-monta-pyyntoa";

    /// <summary>Sääntö 23: laiteistunto on vanhentunut tai päättynyt.</summary>
    public const string SessionExpired = "istunto-vanhentunut";

    /// <summary>Sääntö 26: pelipisteen tunnus on jo käytössä.</summary>
    public const string StationCodeTaken = "tunnus-kaytossa";

    /// <summary>Sääntö 26: pisteellä on tulevia voimassa olevia varauksia.</summary>
    public const string StationHasBookings = "pisteella-varauksia";

    /// <summary>Sääntö 30: tiedosto ei ole JPEG, PNG eikä WebP.</summary>
    public const string InvalidImage = "virheellinen-kuva";

    /// <summary>Sääntö 30: kuva on suurempi kuin enimmäiskoko.</summary>
    public const string ImageTooLarge = "kuva-liian-suuri";

    /// <summary>Sääntö 30: kuvia tilasta on jo enimmäismäärä.</summary>
    public const string TooManyImages = "kuvia-liikaa";

    /// <summary>Sääntö 24: käyttäjällä ei ole näyttönimeä.</summary>
    public const string DisplayNameMissing = "nayttonimi-puuttuu";

    /// <summary>Sääntö 24: käyttäjä ei ole hyväksynyt voimassa olevia huoneen sääntöjä.</summary>
    public const string GuidelinesNotAccepted = "saannot-hyvaksymatta";
}

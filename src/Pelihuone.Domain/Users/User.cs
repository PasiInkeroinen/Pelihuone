using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Users;

/// <summary>
/// Käyttäjä: kirjautunut henkilö. Muille näkyy vain tunniste ja näyttönimi (sääntö 25).
/// </summary>
public sealed class User
{
    private User(Guid id, Email email, Role role, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        Role = role;
        CreatedAt = createdAt;
        Language = Language.Finnish;
        WantsEventNotifications = true;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private User()
    {
        Email = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Sähköpostiosoite. Ei palauteta missään vastauksessa (kielto 8).</summary>
    public Email Email { get; private set; }

    /// <summary>Näyttönimi tai <c>null</c>, jos käyttäjä ei ole asettanut sitä (sääntö 24).</summary>
    public string? DisplayName { get; private set; }

    /// <summary>Rooli.</summary>
    public Role Role { get; private set; }

    /// <summary>Hyväksytyn huoneen sääntöjen versio tai <c>null</c> (sääntö 24).</summary>
    public int? AcceptedGuidelinesVersion { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Kieli, jolla ilmoitukset lähetetään (sääntö 31).</summary>
    public Language Language { get; private set; }

    /// <summary>Haluaako käyttäjä ilmoituksen uusista ja perutuista tapahtumista (sääntö 27).</summary>
    public bool WantsEventNotifications { get; private set; }

    /// <summary>
    /// Luo käyttäjän ensimmäisellä kirjautumisella. Vierailija ei ole käyttäjä.
    /// </summary>
    /// <param name="email">Sähköpostiosoite.</param>
    /// <param name="role">Opiskelija tai admin.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Käyttäjä tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<User> Create(Email email, Role role, DateTimeOffset now)
    {
        if (role == Role.Visitor)
        {
            return Result<User>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Kirjautuneen käyttäjän rooli on opiskelija tai admin."));
        }

        return Result<User>.Ok(new User(Guid.NewGuid(), email, role, now));
    }

    /// <summary>
    /// Asettaa näyttönimen (sääntö 24).
    /// </summary>
    /// <param name="displayName">Näyttönimi, 2–40 merkkiä, ei sähköpostiosoite.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result SetDisplayName(string displayName)
    {
        string trimmed = (displayName ?? string.Empty).Trim();

        // @-merkki kielletään, jotta näyttönimeksi ei voi kirjoittaa sähköpostiosoitetta (kielto 8).
        if (trimmed.Length is < 2 or > 40 || trimmed.Contains('@'))
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, "Näyttönimi on 2–40 merkkiä eikä siinä ole @-merkkiä."));
        }

        DisplayName = trimmed;
        return Result.Ok();
    }

    /// <summary>
    /// Kirjaa huoneen sääntöjen hyväksynnän (sääntö 24).
    /// </summary>
    /// <param name="version">Hyväksytty versio, vähintään 1.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result AcceptGuidelines(int version)
    {
        if (version < 1)
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, "Sääntöjen versio alkaa 1:stä."));
        }

        AcceptedGuidelinesVersion = version;
        return Result.Ok();
    }

    /// <summary>
    /// Kertoo, onko käyttäjä hyväksynyt voimassa olevat säännöt tai uudemmat (sääntö 24).
    /// </summary>
    /// <param name="currentVersion">Voimassa oleva versio.</param>
    /// <returns>Tosi, jos hyväksytty versio on vähintään voimassa oleva.</returns>
    public bool HasAcceptedGuidelines(int currentVersion) =>
        AcceptedGuidelinesVersion is not null && AcceptedGuidelinesVersion.Value >= currentVersion;

    /// <summary>
    /// Vaihtaa roolin (sääntö 23). Vierailijaksi ei voi vaihtaa.
    /// </summary>
    /// <param name="role">Opiskelija tai admin.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result AssignRole(Role role)
    {
        if (role == Role.Visitor)
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, "Kirjautuneen käyttäjän rooli on opiskelija tai admin."));
        }

        Role = role;
        return Result.Ok();
    }

    /// <summary>
    /// Vaihtaa ilmoitusten kielen. Toteuttaa säännön 31: suomi tai englanti.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result SetLanguage(Language language)
    {
        if (!Enum.IsDefined(language))
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, "Kieli on suomi tai englanti."));
        }

        Language = language;
        return Result.Ok();
    }

    /// <summary>
    /// Kytkee tapahtumailmoitukset päälle tai pois (sääntö 27). Omaa varausta koskeva ilmoitus tulee aina.
    /// </summary>
    /// <param name="wanted">Halutaanko ilmoitukset.</param>
    public void SetEventNotifications(bool wanted) => WantsEventNotifications = wanted;
}

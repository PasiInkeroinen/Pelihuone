namespace Pelihuone.Domain.Users;

/// <summary>
/// Käyttäjän rooli (sääntö 20). Tilauksen "henkilökunta" on admin.
/// </summary>
public enum Role
{
    /// <summary>Kirjautumaton: näkee saatavuuden ja tilan tiedot.</summary>
    Visitor,

    /// <summary>Opiskelija: varaa pelipisteitä itselleen.</summary>
    Student,

    /// <summary>Admin: järjestää tapahtumat ja hallinnoi pisteitä, asetuksia, estoja ja rooleja.</summary>
    Admin,
}

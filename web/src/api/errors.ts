import { ApiError } from "./client";

/**
 * Rajapinnan hylkäysten `syy`-tunnukset (rajapinta.md, Statuskoodit; domain.md). Jokaisella on käännös molemmissa sanakirjoissa
 * avaimella `virhe.<syy>` (spec 010 kriteeri 5).
 */
export const ruleCodes = [
    "virheellinen-pyynto",
    "kirjautuminen-puuttuu",
    "istunto-vanhentunut",
    "koodi-virheellinen",
    "ei-oikeutta",
    "kayttaja-estetty",
    "domain-ei-sallittu",
    "ei-loydy",
    "paallekkainen-varaus",
    "tapahtuma-kaynnissa",
    "paivakiintio-taynna",
    "tv-varattu",
    "paallekkainen-tapahtuma",
    "alkanut-varaus-tapahtuman-ajalla",
    "jo-alkanut",
    "jo-peruttu",
    "tunnus-kaytossa",
    "pisteella-varauksia",
    "ei-kaynnissa",
    "jo-lopetettu",
    "kuvia-liikaa",
    "virheellinen-aikavali",
    "suljettu",
    "liian-lyhyt",
    "liian-pitka",
    "menneisyydessa",
    "liian-kaukana",
    "virheelliset-asetukset",
    "piste-ei-kaytossa",
    "virheellinen-kayttotapa",
    "nayttonimi-puuttuu",
    "saannot-hyvaksymatta",
    "virheellinen-arvo",
    "virheellinen-kuva",
    "kuva-liian-suuri",
    "liian-monta-pyyntoa",
] as const;

/** Käännös hylkäykselle. */
export interface ErrorText {
    key: string;
    params?: Record<string, string | number>;
    fallback?: string;
}

/**
 * Valitsee hylkäyksen tekstin: `syy`-tunnuksen käännös, tuntemattomalle syylle rajapinnan `viesti` (kriteeri 6),
 * verkko- ja palvelinvirheelle yleinen teksti (kriteeri 8). 429:ssä odotusaika otsakkeesta `Retry-After` (kriteeri 20).
 * @param error Kiinni otettu virhe.
 * @param known Onko sanakirjassa avain.
 */
export function errorText(error: unknown, known: (key: string) => boolean): ErrorText {
    if (!(error instanceof ApiError)) return { key: "virhe.yleinen" };
    if (error.syy === "liian-monta-pyyntoa" && error.retryAfterSeconds !== null) {
        return { key: "virhe.liian-monta-pyyntoa-odota", params: { minuutit: Math.max(1, Math.ceil(error.retryAfterSeconds / 60)) } };
    }

    const key = `virhe.${error.syy}`;
    if (known(key)) return { key };
    if (error.viesti.length > 0 && error.status > 0 && error.status < 500) return { key: "virhe.yleinen", fallback: error.viesti };
    return { key: "virhe.yleinen" };
}

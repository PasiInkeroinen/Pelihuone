/**
 * Käsin kirjoitettu rajapinta testeille (docs/arkkitehtuuri.md, Testit; ei mock-kirjastoa). Vastaa kuten docs/rajapinta.md kuvaa.
 * Lähtötila vastaa spec 001:tä: ma 11.1.2027 klo 8.00 (Europe/Helsinki), pisteet PC-1…PC-6, PS5 ja SWITCH, aukiolo ma–pe 7–16,
 * käyttäjät 123 (Pelaaja 123), 456 (ei näyttönimeä, säännöt hyväksymättä) ja admin 900.
 * Säännöt tarkistaa backend, joten testi pakottaa hylkäyksen `reject`-metodilla.
 */

/** Tallennettu pyyntö. */
export interface RecordedRequest {
    method: string;
    path: string;
    body: unknown;
    authorization: string | null;
}

interface User {
    id: string;
    sahkoposti: string;
    nayttonimi: string | null;
    rooli: "opiskelija" | "admin";
    hyvaksytty: number | null;
    kieli: "fi" | "en";
    tapahtumailmoitukset: boolean;
}

interface Booking {
    id: string;
    pelipiste: string;
    alku: number;
    loppu: number;
    kayttotapa: string | null;
    tila: "voimassa" | "peruttu";
    kayttaja: string;
    perumisenSyy: string | null;
    lopetettu: number | null;
}

interface RoomEvent {
    id: string;
    nimi: string;
    kuvaus: string;
    alku: number;
    loppu: number;
    jarjestaja: string;
}

interface Station {
    tunnus: string;
    alusta: string;
    tila: "kaytossa" | "huollossa";
    sijainti: { x: number; y: number } | null;
}

interface Override {
    method: string;
    path: string;
    status: number;
    syy?: string;
    viesti?: string;
    headers?: Record<string, string>;
    network?: boolean;
}

type Json = Record<string, unknown>;
type Handler = (request: Context) => Response | Promise<Response>;

interface Context {
    method: string;
    path: string;
    query: URLSearchParams;
    params: string[];
    body: unknown;
    user: User | null;
    tokenState: "none" | "valid" | "expired";
}

/** Hetki pelihuoneen talviajassa (+02:00); testien päivät ovat tammikuussa. */
export const local = (day: string, clock: string) => Date.parse(`${day}T${clock}:00+02:00`);
const iso = (ms: number) => new Date(ms).toISOString().replace(".000Z", "Z");
const minute = 60_000;

/** Testien nyt-hetki: ma 11.1.2027 klo 8.00 Helsingin aikaa. */
export const START = local("2027-01-11", "08:00");

export const USER_123 = "00000000-0000-0000-0000-000000000123";
export const USER_456 = "00000000-0000-0000-0000-000000000456";
export const USER_900 = "00000000-0000-0000-0000-000000000900";

const weekdayKeys = ["sunnuntai", "maanantai", "tiistai", "keskiviikko", "torstai", "perjantai", "lauantai"];

/** Kenttä, jolla ei ole arvoa, jätetään vastauksesta pois kuten oikeassa rajapinnassa (rajapinta.md, Kentät). */
function json(status: number, body?: unknown, headers: Record<string, string> = {}): Response {
    return new Response(body === undefined ? null : JSON.stringify(body, (_key, value: unknown) => (value === null ? undefined : value)), {
        status,
        headers: { "Content-Type": "application/json", ...headers },
    });
}

function error(status: number, syy: string, viesti = "", tiedot: Json = {}): Response {
    return json(status, { syy, viesti, tiedot });
}

export class FakeApi {
    readonly requests: RecordedRequest[] = [];
    private readonly overrides: Override[] = [];
    private nextId = 1;

    users: User[] = [
        {
            id: USER_123,
            sahkoposti: "pelaaja123@edu.xamk.fi",
            nayttonimi: "Pelaaja 123",
            rooli: "opiskelija",
            hyvaksytty: 1,
            kieli: "fi",
            tapahtumailmoitukset: true,
        },
        {
            id: USER_456,
            sahkoposti: "opiskelija456@edu.xamk.fi",
            nayttonimi: null,
            rooli: "opiskelija",
            hyvaksytty: null,
            kieli: "fi",
            tapahtumailmoitukset: true,
        },
        {
            id: USER_900,
            sahkoposti: "admin900@xamk.fi",
            nayttonimi: "Admin 900",
            rooli: "admin",
            hyvaksytty: 1,
            kieli: "fi",
            tapahtumailmoitukset: true,
        },
    ];
    sessions = new Map<string, string>([
        ["istunto-123", USER_123],
        ["istunto-456", USER_456],
        ["istunto-900", USER_900],
    ]);
    expiredSessions = new Set<string>();

    stations: Station[] = [
        { tunnus: "PC-1", alusta: "pc", tila: "kaytossa", sijainti: { x: 0, y: 0 } },
        { tunnus: "PC-2", alusta: "pc", tila: "kaytossa", sijainti: { x: 1, y: 0 } },
        { tunnus: "PC-3", alusta: "pc", tila: "kaytossa", sijainti: { x: 2, y: 0 } },
        { tunnus: "PC-4", alusta: "pc", tila: "kaytossa", sijainti: { x: 3, y: 0 } },
        { tunnus: "PC-5", alusta: "pc", tila: "kaytossa", sijainti: { x: 0, y: 1 } },
        { tunnus: "PC-6", alusta: "pc", tila: "kaytossa", sijainti: { x: 1, y: 1 } },
        { tunnus: "PS5", alusta: "ps5", tila: "kaytossa", sijainti: { x: 3, y: 2 } },
        { tunnus: "SWITCH", alusta: "switch", tila: "kaytossa", sijainti: null },
    ];
    bookings: Booking[] = [];
    events: RoomEvent[] = [];
    aukioloajat: Record<string, { aukeaa: string; sulkeutuu: string }> = Object.fromEntries(
        ["maanantai", "tiistai", "keskiviikko", "torstai", "perjantai"].map((day) => [day, { aukeaa: "07:00", sulkeutuu: "16:00" }]),
    );
    poikkeuspaivat: { paiva: string; aukeaa?: string; sulkeutuu?: string }[] = [];
    varausasetukset = { aikayksikko: 15, vahimmaiskesto: 30, enimmaiskesto: 240, paivakiintio: 240, varaushorisonttiPaivina: 60 };
    /** Päivän saatavuuden `aikaisinAlku`; `null` laskee sen kuten backend: nyt pyöristettynä ylöspäin aikayksikköön (ADR 0010). */
    aikaisinAlku: number | null = null;
    /** Palvelimen kello, kun se poikkeaa selaimen kellosta; `null` on selaimen kello. Siitä lasketaan `tila`, `toiminnot` ja `aikaisinAlku`. */
    serverNow: number | null = null;
    saannot: { versio: number; teksti: string; sijainti: string | null; discord: string | null } | null = {
        versio: 1,
        teksti: "1. Varaa piste etukäteen.\n2. Pidä tila siistinä.",
        sijainti: "D-rakennus, 1. kerros",
        discord: "https://discord.gg/pelihuone",
    };
    games: Json[] = [];
    gameRequests: Json[] = [];
    faultReports: Json[] = [];
    news: Json[] = [];
    images: Json[] = [];
    suspensions: { id: string; kayttaja: string; alku: number; loppu: number; syy: string }[] = [];
    /** Kehitysympäristön testikäyttäjät (spec 015); tyhjä lista = reitit vastaavat 404 kuten tuotannossa. */
    testAccounts: { tunnus: string; nayttonimi: string; rooli: "opiskelija" | "admin" }[] = [];
    notifications: {
        id: string;
        laji: string;
        tila: string;
        yritykset: number;
        luotu: string;
        aihe: string;
        vastaanottaja: string | null;
    }[] = [];

    /** Selaimen fetch-korvike. */
    readonly fetch: typeof fetch = async (input, init) => {
        const url = new URL(typeof input === "string" ? input : input instanceof URL ? input.href : input.url, "http://localhost");
        const method = (init?.method ?? "GET").toUpperCase();
        const headers = new Headers(init?.headers);
        let body: unknown = undefined;
        if (init?.body instanceof FormData) body = init.body;
        else if (typeof init?.body === "string") body = JSON.parse(init.body);
        this.requests.push({ method, path: url.pathname + url.search, body, authorization: headers.get("Authorization") });

        const override = this.overrides.find((item) => item.method === method && (url.pathname + url.search).startsWith(item.path));
        if (override) {
            this.overrides.splice(this.overrides.indexOf(override), 1);
            if (override.network) throw new TypeError("Failed to fetch");
            return json(
                override.status,
                override.syy ? { syy: override.syy, viesti: override.viesti ?? "", tiedot: {} } : undefined,
                override.headers,
            );
        }

        const token = headers.get("Authorization")?.replace(/^Bearer /, "") ?? null;
        const tokenState = token === null ? "none" : this.expiredSessions.has(token) || !this.sessions.has(token) ? "expired" : "valid";
        const user = tokenState === "valid" ? (this.users.find((item) => item.id === this.sessions.get(token!)) ?? null) : null;

        for (const [routeMethod, pattern, access, handler] of this.routes()) {
            if (routeMethod !== method) continue;
            const match = pattern.exec(url.pathname);
            if (!match) continue;
            if (access !== "V" && user === null)
                return error(401, tokenState === "expired" ? "istunto-vanhentunut" : "kirjautuminen-puuttuu");
            if (access === "A" && user?.rooli !== "admin") return error(403, "ei-oikeutta");
            return handler({
                method,
                path: url.pathname,
                query: url.searchParams,
                params: match.slice(1).map(decodeURIComponent),
                body,
                user,
                tokenState,
            });
        }

        return error(404, "ei-loydy", `Reittiä ${method} ${url.pathname} ei ole.`);
    };

    /** Seuraava osuva pyyntö hylätään annetulla syyllä. */
    reject(
        method: string,
        path: string,
        status: number,
        syy: string,
        options: { viesti?: string; headers?: Record<string, string> } = {},
    ): void {
        this.overrides.push({ method, path, status, syy, ...options });
    }

    /** Seuraava osuva pyyntö palauttaa pelkän statuksen (esim. 500). */
    fail(method: string, path: string, status: number): void {
        this.overrides.push({ method, path, status });
    }

    /** Seuraava osuva pyyntö ei saa yhteyttä. */
    failNetwork(method: string, path: string): void {
        this.overrides.push({ method, path, status: 0, network: true });
    }

    /** Pyynnöt metodin ja polun mukaan; kyselyosa saa jatkua (`/api/v1/tiedotteet?sivu=2` osuu myös `&koko=10`:een). */
    calls(method: string, path: string): RecordedRequest[] {
        return this.requests.filter(
            (request) =>
                request.method === method &&
                (request.path === path || request.path.startsWith(`${path}?`) || (path.includes("?") && request.path.startsWith(path))),
        );
    }

    /** Lisää varauksen suoraan tilaan. */
    addBooking(pelipiste: string, user: string, alku: number, loppu: number, kayttotapa: string | null = null): Booking {
        const booking: Booking = {
            id: this.id(),
            pelipiste,
            alku,
            loppu,
            kayttotapa,
            tila: "voimassa",
            kayttaja: user,
            perumisenSyy: null,
            lopetettu: null,
        };
        this.bookings.push(booking);
        return booking;
    }

    /** Lisää tapahtuman suoraan tilaan. */
    addEvent(nimi: string, alku: number, loppu: number, kuvaus = ""): RoomEvent {
        const event = { id: this.id(), nimi, kuvaus, alku, loppu, jarjestaja: USER_900 };
        this.events.push(event);
        return event;
    }

    /** Lisää tiedotteen; uusin ensin. */
    addNews(otsikko: string, teksti: string, julkaistu: number): void {
        this.news.push({ id: this.id(), otsikko, teksti, julkaistu: iso(julkaistu) });
    }

    private id(): string {
        return `00000000-0000-0000-0001-${(this.nextId++).toString().padStart(12, "0")}`;
    }

    private now(): number {
        return this.serverNow ?? Date.now();
    }

    private name(id: string): string | null {
        return this.users.find((user) => user.id === id)?.nayttonimi ?? null;
    }

    private account(user: User): Json {
        return {
            id: user.id,
            nayttonimi: user.nayttonimi,
            rooli: user.rooli,
            hyvaksyttySaantoversio: user.hyvaksytty,
            voimassaOlevaSaantoversio: this.saannot?.versio ?? null,
            kieli: user.kieli,
            tapahtumailmoitukset: user.tapahtumailmoitukset,
        };
    }

    private bookingJson(booking: Booking): Json {
        const now = this.now();
        const tila = booking.tila === "peruttu" ? "peruttu" : booking.loppu <= now ? "paattynyt" : "voimassa";
        // Kuten backend (ADR 0010): ennen alkua peru, siirrä ja pidennä (säännöt 9 ja 12), käynnissä lopeta, jos ei jo lopetettu (sääntö 11).
        const toiminnot =
            tila !== "voimassa" ? [] : now < booking.alku ? ["peru", "siirra", "pidenna"] : booking.lopetettu === null ? ["lopeta"] : [];
        return {
            id: booking.id,
            pelipiste: booking.pelipiste,
            alku: iso(booking.alku),
            loppu: iso(booking.loppu),
            kayttotapa: booking.kayttotapa,
            tila,
            varaaja: { id: booking.kayttaja, nayttonimi: this.name(booking.kayttaja) },
            perumisenSyy: booking.perumisenSyy,
            lopetettu: booking.lopetettu === null ? null : iso(booking.lopetettu),
            toiminnot,
        };
    }

    private eventJson(event: RoomEvent, user: User | null): Json {
        return {
            id: event.id,
            nimi: event.nimi,
            kuvaus: event.kuvaus,
            alku: iso(event.alku),
            loppu: iso(event.loppu),
            jarjestaja: this.name(event.jarjestaja),
            // Kuten backend (ADR 0010): vain admin peruu, ja vain ennen alkua (säännöt 13 ja 20).
            toiminnot: user?.rooli === "admin" && this.now() < event.alku ? ["peru"] : [],
        };
    }

    private page(items: unknown[], query: URLSearchParams): Response {
        const sivu = Number(query.get("sivu") ?? 1);
        const koko = Number(query.get("koko") ?? 20);
        return json(200, { kohteet: items.slice((sivu - 1) * koko, sivu * koko), sivu, koko, yhteensa: items.length });
    }

    /** Päivän aukiolo hetkinä tai null, jos suljettu. */
    private opening(day: string): { opens: number; closes: number } | null {
        const exception = this.poikkeuspaivat.find((item) => item.paiva === day);
        if (exception)
            return exception.aukeaa && exception.sulkeutuu
                ? { opens: local(day, exception.aukeaa), closes: local(day, exception.sulkeutuu) }
                : null;
        const weekday = weekdayKeys[new Date(`${day}T12:00:00Z`).getUTCDay()]!;
        const hours = this.aukioloajat[weekday];
        return hours ? { opens: local(day, hours.aukeaa), closes: local(day, hours.sulkeutuu) } : null;
    }

    private today(): string {
        return new Date(this.now() + 2 * 60 * minute).toISOString().slice(0, 10);
    }

    private earliestStart(): number {
        const unit = this.varausasetukset.aikayksikko * minute;
        return this.aikaisinAlku ?? Math.ceil(this.now() / unit) * unit;
    }

    private active(): Booking[] {
        return this.bookings.filter((booking) => booking.tila === "voimassa");
    }

    private availabilityNow(user: User | null): Json[] {
        const now = this.now();
        const opening = this.opening(this.today());
        const open = opening !== null && now >= opening.opens && now < opening.closes;
        const event = this.events.find((item) => item.alku <= now && now < item.loppu);

        return this.stations.map((station) => {
            const base = {
                pelipiste: station.tunnus,
                alusta: station.alusta,
                tila: station.tila,
                vapaa: false,
                vapaaAsti: null,
                varattuAsti: null,
                nayttonimi: null,
                tapahtuma: null,
            };
            if (!open || station.tila !== "kaytossa") return base;
            if (event) return { ...base, varattuAsti: iso(event.loppu), tapahtuma: event.nimi };
            const blocking = this.active().filter((booking) => booking.pelipiste === station.tunnus && booking.loppu > now);
            const current = blocking.find((booking) => booking.alku <= now);
            if (current) return { ...base, varattuAsti: iso(current.loppu), nayttonimi: user ? this.name(current.kayttaja) : null };
            const next = Math.min(
                opening.closes,
                ...blocking.map((booking) => booking.alku),
                ...this.events.filter((item) => item.alku > now).map((item) => item.alku),
            );
            return { ...base, vapaa: true, vapaaAsti: iso(next) };
        });
    }

    private availabilityForDay(day: string, user: User | null): Json {
        const opening = this.opening(day);
        const start = local(day, "00:00");
        const end = start + 24 * 60 * minute;
        const overlaps = (item: { alku: number; loppu: number }) => item.alku < end && item.loppu > start;
        return {
            paiva: day,
            ...(opening ? { aukeaa: iso(opening.opens), sulkeutuu: iso(opening.closes) } : {}),
            aikaisinAlku: iso(this.earliestStart()),
            pelipisteet: this.stations.map((station) => ({
                pelipiste: station.tunnus,
                alusta: station.alusta,
                tila: station.tila,
                varatut: this.active()
                    .filter((booking) => booking.pelipiste === station.tunnus && overlaps(booking))
                    .sort((a, b) => a.alku - b.alku)
                    .map((booking) => ({
                        alku: iso(booking.alku),
                        loppu: iso(booking.loppu),
                        nayttonimi: user ? this.name(booking.kayttaja) : null,
                        tv: booking.kayttotapa === "tv",
                        varaus: user && (user.rooli === "admin" || user.id === booking.kayttaja) ? booking.id : null,
                    })),
            })),
            tapahtumat: this.events.filter(overlaps).map((event) => this.eventJson(event, user)),
        };
    }

    private cancelBookings(predicate: (booking: Booking) => boolean, reason: string): Json[] {
        const now = this.now();
        return this.active()
            .filter((booking) => booking.alku > now && predicate(booking))
            .map((booking) => {
                booking.tila = "peruttu";
                booking.perumisenSyy = reason;
                return {
                    id: booking.id,
                    pelipiste: booking.pelipiste,
                    alku: iso(booking.alku),
                    loppu: iso(booking.loppu),
                    varaaja: booking.kayttaja,
                };
            });
    }

    /** Rajapinta vaatii pelille nimen ja jokaiselle asennukselle alustan ja palvelun (400 muuten). */
    private validGame(game: Json): boolean {
        const installations = Array.isArray(game.asennukset) ? (game.asennukset as Json[]) : [];
        return (
            typeof game.nimi === "string" &&
            installations.every((item) => typeof item.alusta === "string" && typeof item.palvelu === "string" && item.palvelu !== "")
        );
    }

    private settingsJson(): Json {
        return {
            aukioloajat: this.aukioloajat,
            poikkeuspaivat: this.poikkeuspaivat.map((item) => ({
                paiva: item.paiva,
                aukeaa: item.aukeaa ?? null,
                sulkeutuu: item.sulkeutuu ?? null,
            })),
            varausasetukset: this.varausasetukset,
        };
    }

    private findBooking(context: Context): Booking | Response {
        const booking = this.bookings.find((item) => item.id === context.params[0]);
        if (!booking) return error(404, "ei-loydy");
        if (context.user?.rooli !== "admin" && booking.kayttaja !== context.user?.id) return error(403, "ei-oikeutta");
        return booking;
    }

    private routes(): [string, RegExp, "V" | "O" | "A", Handler][] {
        const body = (context: Context) => (context.body ?? {}) as Json;
        const text = (value: unknown) => (typeof value === "string" ? value : "");

        return [
            // Kirjautuminen ja oma tili (spec 005, 011).
            [
                "POST",
                /^\/api\/v1\/kirjautuminen\/koodi$/,
                "V",
                (c) => {
                    const email = text(body(c).sahkoposti);
                    if (!/@(edu\.)?xamk\.fi$/.test(email)) return error(403, "domain-ei-sallittu", "Osoitteen domain ei ole sallittu.");
                    return json(202, { viesti: "Jos osoite on sallittu, koodi on lähetetty.", voimassaMinuutteina: 10 });
                },
            ],
            [
                "POST",
                /^\/api\/v1\/kirjautuminen$/,
                "V",
                (c) => {
                    const user = this.users.find((item) => item.sahkoposti === text(body(c).sahkoposti));
                    if (!user || text(body(c).koodi) !== "123456") return error(401, "koodi-virheellinen", "Koodi on väärä.");
                    const token = `istunto-uusi-${this.nextId++}`;
                    this.sessions.set(token, user.id);
                    return json(200, { istunto: token, kayttaja: { id: user.id, nayttonimi: user.nayttonimi, rooli: user.rooli } });
                },
            ],
            [
                "POST",
                /^\/api\/v1\/uloskirjautuminen$/,
                "O",
                (c) => {
                    for (const [token, id] of this.sessions) if (id === c.user!.id) this.sessions.delete(token);
                    return json(204);
                },
            ],
            ["GET", /^\/api\/v1\/oma$/, "O", (c) => json(200, this.account(c.user!))],
            [
                "PUT",
                /^\/api\/v1\/oma\/nayttonimi$/,
                "O",
                (c) => {
                    const name = text(body(c).nayttonimi).trim();
                    if (name === "") return error(422, "virheellinen-arvo", "Näyttönimi puuttuu.");
                    c.user!.nayttonimi = name;
                    return json(200, this.account(c.user!));
                },
            ],
            [
                "PUT",
                /^\/api\/v1\/oma\/kieli$/,
                "O",
                (c) => {
                    c.user!.kieli = body(c).kieli === "en" ? "en" : "fi";
                    return json(200, this.account(c.user!));
                },
            ],
            [
                "PUT",
                /^\/api\/v1\/oma\/ilmoitukset$/,
                "O",
                (c) => {
                    c.user!.tapahtumailmoitukset = body(c).tapahtumat === true;
                    return json(200, this.account(c.user!));
                },
            ],
            [
                "POST",
                /^\/api\/v1\/oma\/saannot-hyvaksytty$/,
                "O",
                (c) => {
                    c.user!.hyvaksytty = this.saannot?.versio ?? null;
                    return json(200, this.account(c.user!));
                },
            ],

            // Testikäyttäjät (spec 015).
            [
                "GET",
                /^\/api\/v1\/kehitys\/testikayttajat$/,
                "V",
                () =>
                    this.testAccounts.length > 0
                        ? json(200, this.testAccounts)
                        : error(404, "ei-loydy", "Testikäyttäjät eivät ole käytössä."),
            ],
            [
                "POST",
                /^\/api\/v1\/kehitys\/kirjautuminen$/,
                "V",
                (c) => {
                    const account = this.testAccounts.find((item) => item.tunnus === text(body(c).tunnus));
                    if (!account) return error(404, "ei-loydy", "Testikäyttäjää ei ole.");
                    const email = `${account.tunnus}@testikayttaja.invalid`;
                    let user = this.users.find((item) => item.sahkoposti === email);
                    if (!user) {
                        user = {
                            id: this.id(),
                            sahkoposti: email,
                            nayttonimi: account.nayttonimi,
                            rooli: account.rooli,
                            hyvaksytty: this.saannot?.versio ?? null,
                            kieli: "fi",
                            tapahtumailmoitukset: true,
                        };
                        this.users.push(user);
                    }
                    user.rooli = account.rooli;
                    const token = `istunto-testi-${this.nextId++}`;
                    this.sessions.set(token, user.id);
                    return json(200, { istunto: token, kayttaja: { id: user.id, nayttonimi: user.nayttonimi, rooli: user.rooli } });
                },
            ],

            // Saatavuus (spec 006).
            ["GET", /^\/api\/v1\/saatavuus\/nyt$/, "V", (c) => json(200, this.availabilityNow(c.user))],
            ["GET", /^\/api\/v1\/saatavuus$/, "V", (c) => json(200, this.availabilityForDay(c.query.get("paiva") ?? this.today(), c.user))],
            [
                "GET",
                /^\/api\/v1\/kaytetty-aika$/,
                "O",
                (c) => {
                    const day = c.query.get("paiva") ?? this.today();
                    const start = local(day, "00:00");
                    const used = this.active()
                        .filter(
                            (booking) =>
                                booking.kayttaja === c.user!.id && booking.alku >= start && booking.alku < start + 24 * 60 * minute,
                        )
                        .reduce((sum, booking) => sum + (booking.loppu - booking.alku) / minute, 0);
                    const quota = this.varausasetukset.paivakiintio;
                    return json(200, { paiva: day, kaytetty: used, kiintio: quota, jaljella: Math.max(0, quota - used) });
                },
            ],

            // Varaukset (spec 001, 003, 004, 014).
            [
                "POST",
                /^\/api\/v1\/varaukset$/,
                "O",
                (c) => {
                    const request = body(c);
                    const booking = this.addBooking(
                        text(request.pelipiste),
                        c.user!.id,
                        Date.parse(text(request.alku)),
                        Date.parse(text(request.loppu)),
                        typeof request.kayttotapa === "string" ? request.kayttotapa : null,
                    );
                    return json(201, this.bookingJson(booking), { Location: `/api/v1/varaukset/${booking.id}` });
                },
            ],
            [
                "GET",
                /^\/api\/v1\/varaukset\/omat$/,
                "O",
                (c) =>
                    this.page(
                        this.active()
                            .filter((booking) => booking.kayttaja === c.user!.id && booking.loppu > this.now())
                            .sort((a, b) => a.alku - b.alku)
                            .map((booking) => this.bookingJson(booking)),
                        c.query,
                    ),
            ],
            [
                "GET",
                /^\/api\/v1\/varaukset\/([^/]+)$/,
                "O",
                (c) => {
                    const booking = this.findBooking(c);
                    return booking instanceof Response ? booking : json(200, this.bookingJson(booking));
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/varaukset\/([^/]+)$/,
                "O",
                (c) => {
                    const booking = this.findBooking(c);
                    if (booking instanceof Response) return booking;
                    booking.tila = "peruttu";
                    booking.perumisenSyy = c.user!.rooli === "admin" && booking.kayttaja !== c.user!.id ? "admin" : "varaaja";
                    return json(204);
                },
            ],
            [
                "PATCH",
                /^\/api\/v1\/varaukset\/([^/]+)$/,
                "O",
                (c) => {
                    const booking = this.findBooking(c);
                    if (booking instanceof Response) return booking;
                    const request = body(c);
                    if (typeof request.pelipiste === "string") booking.pelipiste = request.pelipiste;
                    if (typeof request.alku === "string") booking.alku = Date.parse(request.alku);
                    if (typeof request.loppu === "string") booking.loppu = Date.parse(request.loppu);
                    if (typeof request.kayttotapa === "string") booking.kayttotapa = request.kayttotapa;
                    return json(200, this.bookingJson(booking));
                },
            ],
            [
                "POST",
                /^\/api\/v1\/varaukset\/([^/]+)\/lopetus$/,
                "O",
                (c) => {
                    const booking = this.findBooking(c);
                    if (booking instanceof Response) return booking;
                    const now = this.now();
                    if (booking.lopetettu !== null) return error(409, "jo-lopetettu");
                    if (!(booking.alku <= now && now < booking.loppu)) return error(409, "ei-kaynnissa");
                    // Loppu siirretään aikayksikön rajalle ylöspäin (spec 003).
                    const unit = this.varausasetukset.aikayksikko * minute;
                    booking.lopetettu = now;
                    booking.loppu = Math.ceil(now / unit) * unit;
                    return json(200, this.bookingJson(booking));
                },
            ],

            // Tapahtumat (spec 002).
            [
                "GET",
                /^\/api\/v1\/tapahtumat$/,
                "V",
                (c) => {
                    const from = local(c.query.get("alkaen") ?? this.today(), "00:00");
                    return this.page(
                        this.events
                            .filter((event) => event.loppu > from)
                            .sort((a, b) => a.alku - b.alku)
                            .map((event) => this.eventJson(event, c.user)),
                        c.query,
                    );
                },
            ],
            [
                "POST",
                /^\/api\/v1\/tapahtumat$/,
                "A",
                (c) => {
                    const request = body(c);
                    const event = this.addEvent(
                        text(request.nimi),
                        Date.parse(text(request.alku)),
                        Date.parse(text(request.loppu)),
                        text(request.kuvaus),
                    );
                    event.jarjestaja = c.user!.id;
                    const cancelled = this.cancelBookings(
                        (booking) => booking.alku < event.loppu && booking.loppu > event.alku,
                        "tapahtuma",
                    );
                    return json(201, { ...this.eventJson(event, c.user), perututVaraukset: cancelled });
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/tapahtumat\/([^/]+)$/,
                "A",
                (c) => {
                    const index = this.events.findIndex((event) => event.id === c.params[0]);
                    if (index < 0) return error(404, "ei-loydy");
                    this.events.splice(index, 1);
                    return json(204);
                },
            ],

            // Pelipisteet (spec 007).
            ["GET", /^\/api\/v1\/pelipisteet$/, "V", () => json(200, this.stations)],
            [
                "POST",
                /^\/api\/v1\/pelipisteet$/,
                "A",
                (c) => {
                    const tunnus = text(body(c).tunnus);
                    if (this.stations.some((station) => station.tunnus === tunnus)) return error(409, "tunnus-kaytossa");
                    const station: Station = { tunnus, alusta: text(body(c).alusta), tila: "kaytossa", sijainti: null };
                    this.stations.push(station);
                    return json(201, station);
                },
            ],
            [
                "PATCH",
                /^\/api\/v1\/pelipisteet\/([^/]+)\/tila$/,
                "A",
                (c) => {
                    const station = this.stations.find((item) => item.tunnus === c.params[0]);
                    if (!station) return error(404, "ei-loydy");
                    station.tila = body(c).tila === "huollossa" ? "huollossa" : "kaytossa";
                    return json(200, station);
                },
            ],
            [
                "PATCH",
                /^\/api\/v1\/pelipisteet\/([^/]+)\/sijainti$/,
                "A",
                (c) => {
                    const station = this.stations.find((item) => item.tunnus === c.params[0]);
                    if (!station) return error(404, "ei-loydy");
                    station.sijainti = { x: Number(body(c).x), y: Number(body(c).y) };
                    return json(200, station);
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/pelipisteet\/([^/]+)$/,
                "A",
                (c) => {
                    const index = this.stations.findIndex((item) => item.tunnus === c.params[0]);
                    if (index < 0) return error(404, "ei-loydy");
                    if (this.active().some((booking) => booking.pelipiste === c.params[0] && booking.loppu > this.now()))
                        return error(409, "pisteella-varauksia");
                    this.stations.splice(index, 1);
                    return json(204);
                },
            ],

            // Asetukset, käyttäjät ja estot (spec 008, 014).
            ["GET", /^\/api\/v1\/asetukset$/, "V", () => json(200, this.settingsJson())],
            [
                "PUT",
                /^\/api\/v1\/asetukset\/aukioloajat$/,
                "A",
                (c) => {
                    const hours = body(c) as Record<string, { aukeaa: string; sulkeutuu: string }>;
                    if (Object.values(hours).some((item) => item.aukeaa >= item.sulkeutuu)) return error(422, "virheelliset-asetukset");
                    this.aukioloajat = hours;
                    return json(200, this.settingsJson());
                },
            ],
            [
                "PUT",
                /^\/api\/v1\/asetukset\/poikkeuspaivat\/([^/]+)$/,
                "A",
                (c) => {
                    const request = body(c);
                    this.poikkeuspaivat = this.poikkeuspaivat.filter((item) => item.paiva !== c.params[0]);
                    this.poikkeuspaivat.push({
                        paiva: c.params[0]!,
                        ...(typeof request.aukeaa === "string" ? { aukeaa: request.aukeaa, sulkeutuu: text(request.sulkeutuu) } : {}),
                    });
                    return json(200, this.settingsJson());
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/asetukset\/poikkeuspaivat\/([^/]+)$/,
                "A",
                (c) => {
                    this.poikkeuspaivat = this.poikkeuspaivat.filter((item) => item.paiva !== c.params[0]);
                    return json(204);
                },
            ],
            [
                "PUT",
                /^\/api\/v1\/asetukset\/varausasetukset$/,
                "A",
                (c) => {
                    const request = body(c) as typeof this.varausasetukset;
                    if (request.vahimmaiskesto > request.enimmaiskesto)
                        return error(422, "virheelliset-asetukset", "Vähimmäiskesto on pidempi kuin enimmäiskesto.");
                    this.varausasetukset = request;
                    return json(200, this.settingsJson());
                },
            ],
            [
                "GET",
                /^\/api\/v1\/kayttajat$/,
                "A",
                (c) => {
                    const haku = c.query.get("haku")?.toLowerCase();
                    const email = c.query.get("sahkoposti");
                    const found = this.users.filter((user) =>
                        email ? user.sahkoposti === email : haku ? (user.nayttonimi ?? "").toLowerCase().includes(haku) : true,
                    );
                    return this.page(
                        found.map((user) => ({
                            id: user.id,
                            nayttonimi: user.nayttonimi,
                            rooli: user.rooli,
                            estettyAsti: this.suspensions.find((item) => item.kayttaja === user.id && item.loppu > this.now())
                                ? iso(this.suspensions.find((item) => item.kayttaja === user.id)!.loppu)
                                : null,
                        })),
                        c.query,
                    );
                },
            ],
            [
                "PUT",
                /^\/api\/v1\/kayttajat\/([^/]+)\/rooli$/,
                "A",
                (c) => {
                    const user = this.users.find((item) => item.id === c.params[0]);
                    if (!user) return error(404, "ei-loydy");
                    user.rooli = body(c).rooli === "admin" ? "admin" : "opiskelija";
                    return json(200, this.account(user));
                },
            ],
            [
                "GET",
                /^\/api\/v1\/estot$/,
                "A",
                () =>
                    json(
                        200,
                        this.suspensions
                            .filter((item) => item.loppu > this.now())
                            .sort((a, b) => a.alku - b.alku)
                            .map((item) => ({
                                id: item.id,
                                kayttaja: { id: item.kayttaja, nayttonimi: this.name(item.kayttaja) },
                                alku: iso(item.alku),
                                loppu: iso(item.loppu),
                                syy: item.syy,
                            })),
                    ),
            ],
            [
                "POST",
                /^\/api\/v1\/estot$/,
                "A",
                (c) => {
                    const request = body(c);
                    const suspension = {
                        id: this.id(),
                        kayttaja: text(request.kayttaja),
                        alku: Date.parse(text(request.alku)),
                        loppu: Date.parse(text(request.loppu)),
                        syy: text(request.syy),
                    };
                    this.suspensions.push(suspension);
                    const cancelled = this.cancelBookings(
                        (booking) =>
                            booking.kayttaja === suspension.kayttaja && booking.alku < suspension.loppu && booking.loppu > suspension.alku,
                        "esto",
                    );
                    return json(201, {
                        ...suspension,
                        alku: iso(suspension.alku),
                        loppu: iso(suspension.loppu),
                        perututVaraukset: cancelled,
                    });
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/estot\/([^/]+)$/,
                "A",
                (c) => {
                    this.suspensions = this.suspensions.filter((item) => item.id !== c.params[0]);
                    return json(204);
                },
            ],

            // Sisältö (spec 009, 013, 014).
            ["GET", /^\/api\/v1\/saannot$/, "V", () => (this.saannot ? json(200, this.saannot) : error(404, "ei-loydy"))],
            [
                "PUT",
                /^\/api\/v1\/saannot$/,
                "A",
                (c) => {
                    const request = body(c);
                    this.saannot = {
                        versio: (this.saannot?.versio ?? 0) + 1,
                        teksti: text(request.teksti),
                        sijainti: typeof request.sijainti === "string" ? request.sijainti : null,
                        discord: typeof request.discord === "string" ? request.discord : null,
                    };
                    return json(200, this.saannot);
                },
            ],
            [
                "GET",
                /^\/api\/v1\/pelit$/,
                "V",
                () =>
                    json(
                        200,
                        [...this.games].sort((a, b) => text(a.nimi).localeCompare(text(b.nimi))),
                    ),
            ],
            [
                "POST",
                /^\/api\/v1\/pelit$/,
                "A",
                (c) => {
                    if (!this.validGame(body(c)))
                        return error(400, "virheellinen-pyynto", "Asennuksella on alusta (pc, ps5 tai switch) ja palvelu.");
                    const game = { ...body(c), id: this.id() };
                    this.games.push(game);
                    return json(201, game);
                },
            ],
            [
                "PUT",
                /^\/api\/v1\/pelit\/([^/]+)$/,
                "A",
                (c) => {
                    const index = this.games.findIndex((game) => game.id === c.params[0]);
                    if (index < 0) return error(404, "ei-loydy");
                    if (!this.validGame(body(c)))
                        return error(400, "virheellinen-pyynto", "Asennuksella on alusta (pc, ps5 tai switch) ja palvelu.");
                    this.games[index] = { ...body(c), id: c.params[0] };
                    return json(200, this.games[index]);
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/pelit\/([^/]+)$/,
                "A",
                (c) => {
                    this.games = this.games.filter((game) => game.id !== c.params[0]);
                    return json(204);
                },
            ],
            ["GET", /^\/api\/v1\/pelitoiveet$/, "O", (c) => this.page([...this.gameRequests].reverse(), c.query)],
            [
                "POST",
                /^\/api\/v1\/pelitoiveet$/,
                "O",
                (c) => {
                    const request = {
                        id: this.id(),
                        peli: text(body(c).peli),
                        perustelu: text(body(c).perustelu),
                        toivoja: c.user!.nayttonimi,
                        luotu: iso(this.now()),
                    };
                    this.gameRequests.push(request);
                    return json(201, request);
                },
            ],
            ["GET", /^\/api\/v1\/vikailmoitukset$/, "A", (c) => this.page([...this.faultReports].reverse(), c.query)],
            [
                "POST",
                /^\/api\/v1\/vikailmoitukset$/,
                "O",
                (c) => {
                    const report = {
                        id: this.id(),
                        pelipiste: text(body(c).pelipiste),
                        kuvaus: text(body(c).kuvaus),
                        ilmoittaja: c.user!.nayttonimi,
                        luotu: iso(this.now()),
                    };
                    this.faultReports.push(report);
                    return json(201, report);
                },
            ],
            [
                "GET",
                /^\/api\/v1\/tiedotteet$/,
                "V",
                (c) =>
                    this.page(
                        [...this.news].sort((a, b) => text(b.julkaistu).localeCompare(text(a.julkaistu))),
                        c.query,
                    ),
            ],
            [
                "POST",
                /^\/api\/v1\/tiedotteet$/,
                "A",
                (c) => {
                    const item = {
                        id: this.id(),
                        otsikko: text(body(c).otsikko),
                        teksti: text(body(c).teksti),
                        julkaistu: iso(this.now()),
                    };
                    this.news.push(item);
                    return json(201, item);
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/tiedotteet\/([^/]+)$/,
                "A",
                (c) => {
                    this.news = this.news.filter((item) => item.id !== c.params[0]);
                    return json(204);
                },
            ],
            [
                "GET",
                /^\/api\/v1\/kuvat$/,
                "V",
                (c) =>
                    json(
                        200,
                        this.images.filter((image) => !c.query.get("laji") || image.laji === c.query.get("laji")),
                    ),
            ],
            [
                "POST",
                /^\/api\/v1\/kuvat$/,
                "A",
                (c) => {
                    const form = c.body as FormData;
                    const file = form.get("tiedosto") as File | null;
                    if (!file || !["image/jpeg", "image/png", "image/webp"].includes(file.type))
                        return error(422, "virheellinen-kuva", "Tiedosto ei ole kuva.");
                    const laji = text(form.get("laji"));
                    if (laji === "pohjapiirros") this.images = this.images.filter((image) => image.laji !== "pohjapiirros");
                    const id = this.id();
                    const image = {
                        id,
                        laji,
                        kuvateksti: text(form.get("kuvateksti")),
                        tyyppi: file.type,
                        koko: file.size,
                        lisatty: iso(this.now()),
                        osoite: `/api/v1/kuvat/${id}`,
                    };
                    this.images.push(image);
                    return json(201, image);
                },
            ],
            [
                "DELETE",
                /^\/api\/v1\/kuvat\/([^/]+)$/,
                "A",
                (c) => {
                    this.images = this.images.filter((image) => image.id !== c.params[0]);
                    return json(204);
                },
            ],

            // Ilmoitukset ja käyttöaste (spec 011, 012).
            [
                "GET",
                /^\/api\/v1\/ilmoitukset$/,
                "A",
                (c) =>
                    this.page(
                        this.notifications.filter((item) => !c.query.get("tila") || item.tila === c.query.get("tila")),
                        c.query,
                    ),
            ],
            [
                "POST",
                /^\/api\/v1\/ilmoitukset\/laheta$/,
                "A",
                () => {
                    const waiting = this.notifications.filter((item) => item.tila !== "lahetetty");
                    for (const item of waiting) item.tila = "lahetetty";
                    return json(200, { lahetetty: waiting.length, epaonnistui: 0 });
                },
            ],
            [
                "GET",
                /^\/api\/v1\/kayttoaste$/,
                "A",
                (c) => {
                    const alku = c.query.get("alku")!;
                    const loppu = c.query.get("loppu")!;
                    const days: string[] = [];
                    for (
                        let day = alku;
                        day <= loppu;
                        day = new Date(Date.parse(`${day}T12:00:00Z`) + 24 * 60 * minute).toISOString().slice(0, 10)
                    )
                        days.push(day);
                    return json(200, {
                        alku,
                        loppu,
                        pisteet: this.stations.map((station, index) => ({
                            pelipiste: station.tunnus,
                            varattu: 60 * index,
                            aukiolo: 2700,
                            kayttoaste: Math.round((1000 * 60 * index) / 2700) / 10,
                        })),
                        paivat: days.map((day) =>
                            this.opening(day)
                                ? { paiva: day, varattu: 240, aukiolo: 4320, kayttoaste: 5.6 }
                                : { paiva: day, varattu: 0, aukiolo: 0, kayttoaste: null },
                        ),
                        varauksia: 12,
                        perutut: { varaaja: 3, admin: 1, tapahtuma: 2, esto: 0 },
                        tapahtumat: 120,
                    });
                },
            ],
        ];
    }
}

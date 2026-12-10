/**
 * Testidata kehitysympäristöön (spec 015 kriteerit 11–13, ADR 0009). Kirjautuu testikäyttäjinä ja kutsuu tavallisia reittejä,
 * joten backendin säännöt pätevät dataan. Toinen ajo ei luo kaksoiskappaleita: olemassa oleva kohde ohitetaan,
 * ja rajapinnan hylkäämä kohde kerrotaan tulosteessa.
 * Ajetaan komennolla `npm run testidata` (scripts/testidata.mjs); testit kutsuvat `seedTestData`-funktiota FakeApi:a vasten.
 */
import type { Schemas } from "../src/api/client.ts";
import { addDays, roomInstant, today, weekdayIndex } from "../src/i18n/format.ts";

/** Ajon asetukset. */
export interface SeedOptions {
    baseUrl: string;
    fetchFn: typeof fetch;
    log(line: string): void;
}

/** Mitä luotiin ja mitä ohitettiin. */
export interface SeedReport {
    created: string[];
    skipped: string[];
}

/** Rajapinnan hylkäys. */
class Rejected extends Error {
    status: number;
    syy: string;

    constructor(status: number, syy: string, message: string) {
        super(message);
        this.status = status;
        this.syy = syy;
    }
}

interface Client {
    get<T>(path: string): Promise<T>;
    send<T>(method: string, path: string, body?: unknown): Promise<T>;
}

type Page<T> = { kohteet: T[] };

function client(options: SeedOptions, token: string | null): Client {
    async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
        const headers: Record<string, string> = { Accept: "application/json" };
        if (token) headers.Authorization = `Bearer ${token}`;
        let payload: BodyInit | undefined;
        if (body instanceof FormData) payload = body;
        else if (body !== undefined) {
            headers["Content-Type"] = "application/json";
            payload = JSON.stringify(body);
        }

        const response = await options.fetchFn(new URL(path, options.baseUrl).href, { method, headers, body: payload });
        const text = await response.text();
        const parsed: unknown = text.length > 0 ? JSON.parse(text) : undefined;
        if (!response.ok) {
            const error = (parsed ?? {}) as { syy?: string; viesti?: string };
            throw new Rejected(response.status, error.syy ?? "tuntematon", error.viesti ?? "");
        }
        return parsed as T;
    }

    return { get: (path) => request("GET", path), send: (method, path, body) => request(method, path, body) };
}

// --- Data -------------------------------------------------------------------------------------------------------------

const rules = {
    teksti: [
        "1. Varaa pelipiste etukäteen pelihuoneen sovelluksella.",
        "2. Päivittäinen peliaika on rajattu; näet jäljellä olevan ajan omista varauksistasi.",
        "3. Pidä tila siistinä: ei ruokaa eikä avoimia juomia koneiden lähellä.",
        "4. Kirjaudu ulos omilta pelitileiltäsi vuoron lopussa.",
        "5. Ilmoita viasta heti vikailmoituksella.",
    ].join("\n"),
    sijainti: "Testikampus, D-rakennus, 1. kerros (huone D104).\nPääsy opiskelijakortilla aukioloaikoina. (Testidata)",
    discord: "https://discord.gg/pelihuone-testi",
};

const games = [
    { nimi: "Counter-Strike 2", kuvaus: "Joukkueräiskintä.", asennukset: [{ alusta: "pc", palvelu: "Steam", omaTili: true }] },
    { nimi: "Valorant", kuvaus: "Taktinen sankariräiskintä.", asennukset: [{ alusta: "pc", palvelu: "Riot Client", omaTili: true }] },
    {
        nimi: "EA Sports FC 25",
        kuvaus: "Jalkapalloa kaksin tai porukalla.",
        asennukset: [{ alusta: "ps5", palvelu: "PlayStation Store", omaTili: false }],
    },
    {
        nimi: "Mario Kart 8 Deluxe",
        kuvaus: "Turnausten vakiopeli.",
        asennukset: [{ alusta: "switch", palvelu: "Nintendo eShop", omaTili: false }],
    },
    {
        nimi: "Super Smash Bros. Ultimate",
        kuvaus: "Tappelupeli jopa kahdeksalle.",
        asennukset: [{ alusta: "switch", palvelu: "Nintendo eShop", omaTili: false }],
    },
    {
        nimi: "Rocket League",
        kuvaus: "Autopalloa.",
        asennukset: [
            { alusta: "pc", palvelu: "Epic Games", omaTili: true },
            { alusta: "ps5", palvelu: "PlayStation Store", omaTili: false },
        ],
    },
];

const news = [
    {
        otsikko: "Tervetuloa pelihuoneeseen!",
        teksti: "Pelihuone on avoinna arkisin. Varaa piste sovelluksesta.\nTämä tiedote on testidataa.",
    },
    { otsikko: "Uudet ohjaimet PS5:lle", teksti: "Pelihuoneeseen on hankittu kaksi uutta DualSense-ohjainta." },
    { otsikko: "PC-5 huollossa", teksti: "PC-5:n näytönohjainta vaihdetaan. Piste on poissa käytöstä, kunnes huolto on valmis." },
    { otsikko: "Joulun aukioloajat", teksti: "Pelihuone on suljettu jouluaattona.\nUudenvuodenaattona auki klo 9–12." },
];

/** Sijainti ruudukossa (sarake, rivi), joka vastaa pohjapiirroksen alueita. */
const positions: Record<string, [number, number]> = {
    "PC-1": [0, 0],
    "PC-2": [1, 0],
    "PC-3": [2, 0],
    "PC-4": [3, 0],
    "PC-5": [0, 1],
    "PC-6": [1, 1],
    PS5: [2, 2],
    SWITCH: [3, 2],
};

const maintenanceStation = "PC-5";

// --- Päivät -----------------------------------------------------------------------------------------------------------

/** Seuraava arkipäivä, joka on vähintään `minDays` päivän päässä tästä päivästä. */
function weekdayFrom(day: string, minDays: number): string {
    let candidate = addDays(day, minDays);
    while (weekdayIndex(candidate) >= 5) candidate = addDays(candidate, 1);
    return candidate;
}

/** Seuraava annettu kuukausi ja päivä tästä päivästä eteenpäin, esim. 12-24. */
function nextDate(day: string, monthDay: string): string {
    const year = Number(day.slice(0, 4));
    const candidate = `${year}-${monthDay}`;
    return candidate >= day ? candidate : `${year + 1}-${monthDay}`;
}

// --- Pohjapiirros (PNG ilman kirjastoja) ------------------------------------------------------------------------------

const crcTable = Array.from({ length: 256 }, (_, n) => {
    let c = n;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    return c >>> 0;
});

function crc32(bytes: Uint8Array): number {
    let crc = 0xffffffff;
    for (const byte of bytes) crc = crcTable[(crc ^ byte) & 0xff]! ^ (crc >>> 8);
    return (crc ^ 0xffffffff) >>> 0;
}

function concat(parts: Uint8Array[]): Uint8Array {
    const result = new Uint8Array(parts.reduce((sum, part) => sum + part.length, 0));
    let offset = 0;
    for (const part of parts) {
        result.set(part, offset);
        offset += part.length;
    }
    return result;
}

function uint32(value: number): Uint8Array {
    return new Uint8Array([(value >>> 24) & 0xff, (value >>> 16) & 0xff, (value >>> 8) & 0xff, value & 0xff]);
}

function chunk(type: string, data: Uint8Array): Uint8Array {
    const body = concat([new TextEncoder().encode(type), data]);
    return concat([uint32(data.length), body, uint32(crc32(body))]);
}

/** zlib-muoto pakkaamattomina lohkoina: kuva on pieni, eikä pakkausta tarvita. */
function zlibStored(data: Uint8Array): Uint8Array {
    const blocks: Uint8Array[] = [new Uint8Array([0x78, 0x01])];
    for (let offset = 0; offset < data.length || offset === 0; offset += 65535) {
        const part = data.subarray(offset, offset + 65535);
        const final = offset + 65535 >= data.length ? 1 : 0;
        blocks.push(new Uint8Array([final, part.length & 0xff, part.length >>> 8, ~part.length & 0xff, (~part.length >>> 8) & 0xff]), part);
        if (final) break;
    }
    let a = 1;
    let b = 0;
    for (const byte of data) {
        a = (a + byte) % 65521;
        b = (b + a) % 65521;
    }
    blocks.push(uint32(((b << 16) | a) >>> 0));
    return concat(blocks);
}

/**
 * Yksinkertainen pohjapiirros 4 × 3 ruudun kartalle: ikkunaseinä ylhäällä, PC-pöydät kahdella rivillä,
 * konsolinurkkaus ja TV oikeassa alakulmassa, ovi vasemmassa alakulmassa.
 */
export function floorPlanPng(width = 640, height = 360): Uint8Array {
    type Rgb = [number, number, number];
    const floor: Rgb = [236, 231, 220];
    const wall: Rgb = [74, 74, 82];
    const glass: Rgb = [156, 199, 224];
    const desk: Rgb = [201, 180, 138];
    const lounge: Rgb = [217, 210, 233];
    const tv: Rgb = [40, 40, 48];
    const inside = (x: number, y: number, x1: number, y1: number, x2: number, y2: number) => x >= x1 && x < x2 && y >= y1 && y < y2;

    const pixel = (x: number, y: number): Rgb => {
        const border = x < 8 || y < 8 || x >= width - 8 || y >= height - 8;
        if (border) {
            if (y < 8 && x >= 40 && x < width - 40) return glass;
            if (y >= height - 8 && x >= 30 && x < 110) return floor;
            return wall;
        }
        if (inside(x, y, 470, 254, 610, 264)) return tv;
        if (inside(x, y, 330, 250, width - 12, height - 12)) return lounge;
        if (inside(x, y, 20, 70, width - 20, 100)) return desk;
        if (inside(x, y, 20, 190, 300, 220)) return desk;
        return floor;
    };

    const raw = new Uint8Array(height * (1 + width * 3));
    for (let y = 0; y < height; y++) {
        const row = y * (1 + width * 3);
        raw[row] = 0;
        for (let x = 0; x < width; x++) raw.set(pixel(x, y), row + 1 + x * 3);
    }

    const header = concat([uint32(width), uint32(height), new Uint8Array([8, 2, 0, 0, 0])]);
    return concat([
        new Uint8Array([137, 80, 78, 71, 13, 10, 26, 10]),
        chunk("IHDR", header),
        chunk("IDAT", zlibStored(raw)),
        chunk("IEND", new Uint8Array()),
    ]);
}

// --- Ajo --------------------------------------------------------------------------------------------------------------

/**
 * Luo testidatan. Pysähtyy virheeseen ennen muutoksia, jos testikäyttäjiä ei ole (kriteeri 13).
 * @param options Rajapinnan osoite, fetch ja tulostus.
 */
export async function seedTestData(options: SeedOptions): Promise<SeedReport> {
    const report: SeedReport = { created: [], skipped: [] };
    const guest = client(options, null);

    let accounts: Schemas["TestAccountResponse"][];
    try {
        accounts = await guest.get("/api/v1/kehitys/testikayttajat");
    } catch (error) {
        if (error instanceof Rejected) {
            throw new Error(
                "Testikäyttäjät eivät ole käytössä. Käynnistä API kehitysympäristössä: dotnet run --project src/Pelihuone.Api",
                { cause: error },
            );
        }
        throw new Error(`Rajapinta ei vastaa osoitteessa ${options.baseUrl}. Onko API käynnissä?`, { cause: error });
    }

    const students = accounts.filter((account) => account.rooli === "opiskelija");
    const adminAccount = accounts.find((account) => account.rooli === "admin");
    if (students.length === 0 || !adminAccount) throw new Error("Testikäyttäjissä pitää olla vähintään yksi opiskelija ja yksi admin.");

    const signIn = async (key: string) => {
        const response = await guest.send<Schemas["LoginResponse"]>("POST", "/api/v1/kehitys/kirjautuminen", { tunnus: key });
        return { api: client(options, response.istunto), id: response.kayttaja.id, name: response.kayttaja.nayttonimi ?? key };
    };
    const admin = await signIn(adminAccount.tunnus);
    const student = await signIn(students[0]!.tunnus);
    const student2 = students[1] ? await signIn(students[1].tunnus) : null;

    /** Ajaa yhden luonnin; rajapinnan hylkäys kirjataan ohitetuksi eikä kaada ajoa (kriteeri 12). */
    const attempt = async (label: string, action: () => Promise<unknown>) => {
        try {
            await action();
            report.created.push(label);
            options.log(`+ ${label}`);
        } catch (error) {
            if (!(error instanceof Rejected)) throw error;
            report.skipped.push(`${label}: ${error.status} ${error.syy}`);
            options.log(`- ${label}: ohitettu (${error.status} ${error.syy})`);
        }
    };

    const day = today();
    const at = (date: string, clock: string) => roomInstant(date, clock);
    const w1 = weekdayFrom(day, 1);
    const w2 = weekdayFrom(w1, 1);
    const w3 = weekdayFrom(w2, 1);

    // Säännöt, jos niitä ei vielä ole, ja niiden hyväksyntä kaikille testikäyttäjille (sääntö 24).
    try {
        await admin.api.get("/api/v1/saannot");
    } catch (error) {
        if (!(error instanceof Rejected) || error.syy !== "ei-loydy") throw error;
        await attempt("säännöt", () => admin.api.send("PUT", "/api/v1/saannot", { versio: null, ...rules }));
    }
    for (const user of [admin, student, student2]) {
        if (!user) continue;
        const account = await user.api.get<Schemas["OwnAccountResponse"]>("/api/v1/oma");
        const current = account.voimassaOlevaSaantoversio;
        if (current != null && (account.hyvaksyttySaantoversio == null || Number(account.hyvaksyttySaantoversio) < Number(current))) {
            await attempt(`${user.name} hyväksyy säännöt`, () => user.api.send("POST", "/api/v1/oma/saannot-hyvaksytty"));
        }
    }

    // Pelit ja tiedotteet.
    const existingGames = new Set((await admin.api.get<Schemas["GameDto"][]>("/api/v1/pelit")).map((game) => game.nimi));
    for (const game of games.filter((item) => !existingGames.has(item.nimi))) {
        await attempt(`peli ${game.nimi}`, () => admin.api.send("POST", "/api/v1/pelit", { id: null, ...game }));
    }
    const existingNews = new Set(
        (await admin.api.get<Page<Schemas["NewsDto"]>>("/api/v1/tiedotteet?sivu=1&koko=100")).kohteet.map((item) => item.otsikko),
    );
    for (const item of news.filter((entry) => !existingNews.has(entry.otsikko))) {
        await attempt(`tiedote ${item.otsikko}`, () =>
            admin.api.send("POST", "/api/v1/tiedotteet", { id: null, ...item, julkaistu: null }),
        );
    }

    // Pisteet kartalle ja yksi huoltoon.
    const stations = await admin.api.get<Schemas["StationResponse"][]>("/api/v1/pelipisteet");
    for (const station of stations) {
        const target = positions[station.tunnus];
        if (!target) continue;
        if (station.sijainti && Number(station.sijainti.x) === target[0] && Number(station.sijainti.y) === target[1]) continue;
        await attempt(`${station.tunnus} kartalle (${target[0]}, ${target[1]})`, () =>
            admin.api.send("PATCH", `/api/v1/pelipisteet/${encodeURIComponent(station.tunnus)}/sijainti`, { x: target[0], y: target[1] }),
        );
    }
    if (stations.some((station) => station.tunnus === maintenanceStation && station.tila !== "huollossa")) {
        await attempt(`${maintenanceStation} huoltoon`, () =>
            admin.api.send("PATCH", `/api/v1/pelipisteet/${maintenanceStation}/tila`, { tila: "huollossa" }),
        );
    }

    // Pohjapiirros, jos sellaista ei ole.
    const floorPlans = await admin.api.get<Schemas["ImageResponse"][]>("/api/v1/kuvat?laji=pohjapiirros");
    if (floorPlans.length === 0) {
        const form = new FormData();
        form.append("tiedosto", new Blob([floorPlanPng() as BlobPart], { type: "image/png" }), "pohjapiirros.png");
        form.append("laji", "pohjapiirros");
        form.append("kuvateksti", "Pelihuone D104 (testipohjapiirros)");
        await attempt("pohjapiirros", () => admin.api.send("POST", "/api/v1/kuvat", form));
    }

    // Poikkeuspäivät.
    const settings = await admin.api.get<Schemas["SettingsResponse"]>("/api/v1/asetukset");
    const exceptions = new Set(settings.poikkeuspaivat.map((item) => item.paiva));
    const christmasEve = nextDate(day, "12-24");
    const newYearsEve = nextDate(day, "12-31");
    if (!exceptions.has(christmasEve)) {
        await attempt(`poikkeuspäivä ${christmasEve} suljettu`, () =>
            admin.api.send("PUT", `/api/v1/asetukset/poikkeuspaivat/${christmasEve}`, {}),
        );
    }
    if (!exceptions.has(newYearsEve)) {
        await attempt(`poikkeuspäivä ${newYearsEve} 9–12`, () =>
            admin.api.send("PUT", `/api/v1/asetukset/poikkeuspaivat/${newYearsEve}`, { aukeaa: "09:00", sulkeutuu: "12:00" }),
        );
    }

    // Varaukset tuleville arkipäiville. Tämän päivän varaus vain, jos siihen on vielä aikaa.
    type Plan = { user: typeof student; station: string; date: string; start: string; end: string; mode?: string };
    const bookingPlans: Plan[] = [
        { user: student, station: "PC-4", date: w1, start: "10:00", end: "11:30" },
        { user: student, station: "SWITCH", date: w2, start: "12:00", end: "13:00", mode: "kasikonsoli" },
        { user: student, station: "PS5", date: w3, start: "14:00", end: "15:00" },
        { user: admin, station: "PC-6", date: w1, start: "15:00", end: "16:00" },
    ];
    if (Date.now() < Date.parse(at(day, "12:00")))
        bookingPlans.push({ user: student, station: "PC-1", date: day, start: "13:00", end: "14:00" });
    if (student2) {
        bookingPlans.push(
            { user: student2, station: "PC-2", date: w1, start: "09:00", end: "10:30" },
            { user: student2, station: "PC-3", date: w1, start: "13:00", end: "14:00" },
            { user: student2, station: "PC-1", date: w2, start: "09:00", end: "10:30" },
        );
    }
    for (const plan of bookingPlans) {
        const own = await plan.user.api.get<Page<Schemas["BookingResponse"]>>("/api/v1/varaukset/omat?sivu=1&koko=100");
        const start = at(plan.date, plan.start);
        if (own.kohteet.some((booking) => booking.pelipiste === plan.station && Date.parse(booking.alku) === Date.parse(start))) continue;
        await attempt(`${plan.user.name}: ${plan.station} ${plan.date} ${plan.start}–${plan.end}`, () =>
            plan.user.api.send("POST", "/api/v1/varaukset", {
                pelipiste: plan.station,
                alku: start,
                loppu: at(plan.date, plan.end),
                kayttotapa: plan.mode ?? null,
            }),
        );
    }

    // Tulevat tapahtumat vähintään viikon päähän, jotta ne eivät peru yllä tehtyjä varauksia.
    const e1 = weekdayFrom(day, 7);
    const e2 = weekdayFrom(day, 14);
    const events = [
        {
            nimi: "Mario Kart -ilta",
            kuvaus: "Koko huone varattu turnaukselle. Tervetuloa pelaamaan tai seuraamaan.",
            date: e1,
            start: "13:00",
            end: "16:00",
        },
        { nimi: "CS2-opiskelijaturnaus", kuvaus: "Joukkueet ilmoittautuvat Discordissa.", date: e2, start: "12:00", end: "16:00" },
    ];
    const existingEvents = new Set(
        (await admin.api.get<Page<Schemas["RoomEventResponse"]>>(`/api/v1/tapahtumat?alkaen=${day}&sivu=1&koko=100`)).kohteet.map(
            (event) => event.nimi,
        ),
    );
    for (const event of events.filter((item) => !existingEvents.has(item.nimi))) {
        await attempt(`tapahtuma ${event.nimi} ${event.date}`, () =>
            admin.api.send("POST", "/api/v1/tapahtumat", {
                nimi: event.nimi,
                kuvaus: event.kuvaus,
                alku: at(event.date, event.start),
                loppu: at(event.date, event.end),
            }),
        );
    }

    // Pelitoiveet ja vikailmoitukset opiskelijoilta.
    const requests = [
        { user: student, peli: "Overcooked! All You Can Eat", perustelu: "Hauska nelinpeli Switchille taukojen ajaksi." },
        { user: student2 ?? student, peli: "Minecraft", perustelu: "Rakentamista porukalla PC:llä." },
    ];
    const existingRequests = new Set(
        (await student.api.get<Page<Schemas["GameRequestDto"]>>("/api/v1/pelitoiveet?sivu=1&koko=100")).kohteet.map((item) => item.peli),
    );
    for (const request of requests.filter((item) => !existingRequests.has(item.peli))) {
        await attempt(`pelitoive ${request.peli}`, () =>
            request.user.api.send("POST", "/api/v1/pelitoiveet", { peli: request.peli, perustelu: request.perustelu }),
        );
    }
    const faults = [
        { user: student, pelipiste: "PC-5", kuvaus: "Näytönohjaimen tuuletin pitää kovaa ääntä." },
        { user: student2 ?? student, pelipiste: "PS5", kuvaus: "Toisen ohjaimen L2-liipaisin takeltelee." },
    ];
    const existingFaults = new Set(
        (await admin.api.get<Page<Schemas["FaultReportDto"]>>("/api/v1/vikailmoitukset?sivu=1&koko=100")).kohteet.map(
            (item) => `${item.pelipiste}|${item.kuvaus}`,
        ),
    );
    for (const fault of faults.filter((item) => !existingFaults.has(`${item.pelipiste}|${item.kuvaus}`))) {
        await attempt(`vikailmoitus ${fault.pelipiste}`, () =>
            fault.user.api.send("POST", "/api/v1/vikailmoitukset", { pelipiste: fault.pelipiste, kuvaus: fault.kuvaus }),
        );
    }

    // Tuleva esto toiselle opiskelijalle, jotta hallinnan estolistassa on rivi. Esto ei koske lähipäivien varauksia.
    if (student2) {
        const suspensions = await admin.api.get<Schemas["ActiveSuspensionResponse"][]>("/api/v1/estot");
        if (!suspensions.some((item) => item.kayttaja.id === student2.id)) {
            const blocked = weekdayFrom(day, 21);
            await attempt(`esto ${student2.name} ${blocked}`, () =>
                admin.api.send("POST", "/api/v1/estot", {
                    kayttaja: student2.id,
                    alku: at(blocked, "00:00"),
                    loppu: at(addDays(blocked, 1), "00:00"),
                    syy: "Testiesto: tila jäi siivoamatta.",
                }),
            );
        }
    }

    return report;
}

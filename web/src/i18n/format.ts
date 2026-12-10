/** Kieli: suomi tai englanti (ADR 0006). */
export type Language = "fi" | "en";

/** Pelihuoneen aikavyöhyke. Hetki näytetään aina tässä, ei selaimen vyöhykkeessä (docs/arkkitehtuuri.md, Konventiot). */
export const ROOM_TIME_ZONE = "Europe/Helsinki";

const finnishWeekdays = ["su", "ma", "ti", "ke", "to", "pe", "la"];
const englishWeekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
const englishMonths = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

interface LocalParts {
    year: number;
    month: number;
    day: number;
    hour: number;
    minute: number;
    weekday: number;
}

const partsFormatter = new Intl.DateTimeFormat("en-US", {
    timeZone: ROOM_TIME_ZONE,
    hourCycle: "h23",
    year: "numeric",
    month: "numeric",
    day: "numeric",
    hour: "numeric",
    minute: "numeric",
    weekday: "short",
});

/** Hetken osat pelihuoneen ajassa. */
function localParts(instant: Date): LocalParts {
    const parts = Object.fromEntries(partsFormatter.formatToParts(instant).map((p) => [p.type, p.value]));
    return {
        year: Number(parts.year),
        month: Number(parts.month),
        day: Number(parts.day),
        hour: Number(parts.hour),
        minute: Number(parts.minute),
        weekday: englishWeekdays.indexOf(parts.weekday ?? "Sun"),
    };
}

const pad = (value: number) => value.toString().padStart(2, "0");

/** Kellonaika: suomeksi "10.00", englanniksi "10:00". */
export function formatTime(iso: string, language: Language): string {
    const { hour, minute } = localParts(new Date(iso));
    return language === "fi" ? `${hour}.${pad(minute)}` : `${pad(hour)}:${pad(minute)}`;
}

/** Päivä viikonpäivän kanssa: "ma 11.1.2027" tai "Mon 11 Jan 2027". */
export function formatDate(iso: string, language: Language): string {
    const p = localParts(new Date(iso));
    return language === "fi"
        ? `${finnishWeekdays[p.weekday]} ${p.day}.${p.month}.${p.year}`
        : `${englishWeekdays[p.weekday]} ${p.day} ${englishMonths[p.month - 1]} ${p.year}`;
}

/** Päivä merkkijonosta "2027-01-11" ilman aikavyöhykettä. */
export function formatDay(day: string, language: Language): string {
    const [year, month, date] = day.split("-").map(Number) as [number, number, number];
    const weekday = new Date(Date.UTC(year, month - 1, date)).getUTCDay();
    return language === "fi"
        ? `${finnishWeekdays[weekday]} ${date}.${month}.${year}`
        : `${englishWeekdays[weekday]} ${date} ${englishMonths[month - 1]} ${year}`;
}

/** Aikaväli: "10.00–11.00". */
export function formatSpan(startIso: string, endIso: string, language: Language): string {
    return `${formatTime(startIso, language)}–${formatTime(endIso, language)}`;
}

/** Kesto minuuteista: "1 h 30 min". */
export function formatMinutes(minutes: number): string {
    const hours = Math.floor(minutes / 60);
    const rest = minutes % 60;
    if (hours === 0) return `${rest} min`;
    return rest === 0 ? `${hours} h` : `${hours} h ${rest} min`;
}

/** Hetken päivä pelihuoneen ajassa muodossa "2027-01-11". */
export function roomDay(instant: Date): string {
    const p = localParts(instant);
    return `${p.year}-${pad(p.month)}-${pad(p.day)}`;
}

/** Hetken kellonaika pelihuoneen ajassa muodossa "10:00" (lomakkeen kenttä). */
export function roomClock(iso: string): string {
    const p = localParts(new Date(iso));
    return `${pad(p.hour)}:${pad(p.minute)}`;
}

/** Pelihuoneen tämä päivä muodossa "2027-01-11". */
export function today(): string {
    return roomDay(new Date());
}

/** Päivän viikonpäivä: 0 = maanantai … 6 = sunnuntai. */
export function weekdayIndex(day: string): number {
    const [year, month, date] = day.split("-").map(Number) as [number, number, number];
    return (new Date(Date.UTC(year, month - 1, date)).getUTCDay() + 6) % 7;
}

/** Lyhyt päivä ilman vuotta: "11.1." tai "11 Jan". */
export function formatShortDay(day: string, language: Language): string {
    const [, month, date] = day.split("-").map(Number) as [number, number, number];
    return language === "fi" ? `${date}.${month}.` : `${date} ${englishMonths[month - 1]}`;
}

/** Siirtää päivää: "2027-01-11" + 1 = "2027-01-12". */
export function addDays(day: string, days: number): string {
    const [year, month, date] = day.split("-").map(Number) as [number, number, number];
    const shifted = new Date(Date.UTC(year, month - 1, date + days));
    return `${shifted.getUTCFullYear()}-${pad(shifted.getUTCMonth() + 1)}-${pad(shifted.getUTCDate())}`;
}

/**
 * Pelihuoneen paikallinen päivä ja kellonaika hetkeksi aikavyöhykkeen kanssa, esim. "2027-01-11T10:00:00+02:00".
 * Rajapinta vaatii aikavyöhykkeen (rajapinta.md, Kentät), joten kesäaika ei arvaa.
 */
export function roomInstant(day: string, clock: string): string {
    const [year, month, date] = day.split("-").map(Number) as [number, number, number];
    const [hour, minute] = clock.split(":").map(Number) as [number, number];
    const wallClockAsUtc = Date.UTC(year, month - 1, date, hour, minute);
    const offsetAt = (instant: number) => {
        const p = localParts(new Date(instant));
        return (Date.UTC(p.year, p.month - 1, p.day, p.hour, p.minute) - instant) / 60000;
    };
    let offset = offsetAt(wallClockAsUtc);
    offset = offsetAt(wallClockAsUtc - offset * 60000);
    const sign = offset >= 0 ? "+" : "-";
    const absolute = Math.abs(offset);
    return `${day}T${pad(hour)}:${pad(minute)}:00${sign}${pad(Math.floor(absolute / 60))}:${pad(absolute % 60)}`;
}

/** Prosentti yhdellä desimaalilla: suomeksi "82,5 %", englanniksi "82.5%". */
export function formatPercent(value: number, language: Language): string {
    const fixed = value.toFixed(1);
    return language === "fi" ? `${fixed.replace(".", ",")} %` : `${fixed}%`;
}

/** Pelihuoneen kellonaika merkkijonosta "07:00": suomeksi "7.00", englanniksi "07:00". */
export function formatClock(clock: string, language: Language): string {
    const [hour, minute] = clock.split(":").map(Number) as [number, number];
    return language === "fi" ? `${hour}.${pad(minute)}` : `${pad(hour)}:${pad(minute)}`;
}

/** Hetki aikavyöhykkeen kanssa pelihuoneen ajassa, esim. "2027-01-11T10:00:00+02:00" (rajapinta.md, Kentät). */
export function roomInstantOf(instant: number): string {
    const date = new Date(instant);
    return roomInstant(roomDay(date), roomClock(date.toISOString()));
}

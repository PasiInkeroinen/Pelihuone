import type { Schemas } from "../api/client";

/**
 * Päivän tuntiruudukon laskenta (spec 010 kriteerit 12, 24, 47 ja 48). Kaikki ajat ovat millisekunteja (Date.parse).
 * Tämä on vain esitystä ja valinnan apua rajapinnan vastauksesta: varatut välit ja aikaisin alku (`aikaisinAlku`) tulevat rajapinnasta,
 * ja päällekkäisyyden, keston ja aukioloajan säännöt tarkistaa backend (kielto 14, ADR 0010). Selaimen kelloa ei käytetä valinnan rajana.
 */

type Day = Schemas["DayAvailabilityResponse"];
type StationDay = Schemas["StationDayResponse"];

/** Aikaväli. */
export interface Span {
    start: number;
    end: number;
}

/** Varattu väli tai tapahtuma pisteen rivillä. */
export interface Block extends Span {
    kind: "busy" | "event";
    name: string | null;
    bookingId: string | null;
}

/** Valittu väli yhdellä pisteellä. */
export interface Selection extends Span {
    station: string;
}

const hourMs = 60 * 60_000;

/** Tunnin lohkot avaamisesta sulkemiseen; viimeinen voi olla lyhyempi. */
export function hourSlots(opens: number, closes: number): Span[] {
    const slots: Span[] = [];
    for (let start = opens; start < closes; start += hourMs) slots.push({ start, end: Math.min(start + hourMs, closes) });
    return slots;
}

/** Pisteen varatut välit ja päivän tapahtumat alkuhetken mukaan. Tapahtuma varaa koko huoneen (sääntö 15). */
export function stationBlocks(station: StationDay, events: Day["tapahtumat"]): Block[] {
    return [
        ...station.varatut.map((slot) => ({
            kind: "busy" as const,
            start: Date.parse(slot.alku),
            end: Date.parse(slot.loppu),
            name: slot.nayttonimi ?? null,
            bookingId: slot.varaus ?? null,
        })),
        ...events.map((event) => ({
            kind: "event" as const,
            start: Date.parse(event.alku),
            end: Date.parse(event.loppu),
            name: event.nimi,
            bookingId: null,
        })),
    ].sort((a, b) => a.start - b.start);
}

/** Lohkon vapaat osat: lohko miinus varatut välit, ja vain hetkestä `notBefore` (rajapinnan `aikaisinAlku`) eteenpäin. */
export function freeParts(slot: Span, blocks: Block[], notBefore: number): Span[] {
    const parts: Span[] = [];
    let cursor = Math.max(slot.start, notBefore);
    for (const block of blocks) {
        if (block.end <= cursor || block.start >= slot.end) continue;
        if (block.start > cursor) parts.push({ start: cursor, end: Math.min(block.start, slot.end) });
        cursor = Math.max(cursor, block.end);
        if (cursor >= slot.end) break;
    }
    if (cursor < slot.end) parts.push({ start: cursor, end: slot.end });
    return parts;
}

/**
 * Lohkon napautus (kriteeri 24). Ensimmäinen napautus valitsee lohkon vapaan osan; viereinen lohko jatkaa väliä, jos vapaa aika jatkuu;
 * valinnan reunalohko lyhentää väliä, ja ainoan lohkon napautus poistaa valinnan. Muu lohko aloittaa uuden valinnan.
 * @returns Uusi valinta, `null` (ei valintaa) tai sama valinta, jos lohkossa ei ole vapaata aikaa.
 */
export function toggleSlot(current: Selection | null, station: string, slot: Span, blocks: Block[], notBefore: number): Selection | null {
    const parts = freeParts(slot, blocks, notBefore);
    if (parts.length === 0) return current;
    const fresh = { station, start: parts[0]!.start, end: parts[0]!.end };
    if (!current || current.station !== station) return fresh;

    const inside = slot.start < current.end && slot.end > current.start;
    if (inside) {
        const isFirst = slot.start <= current.start;
        const isLast = slot.end >= current.end;
        if (isFirst && isLast) return null;
        if (isFirst) return { ...current, start: slot.end };
        if (isLast) return { ...current, end: slot.start };
        return fresh;
    }

    const after = parts.find((part) => part.start === current.end);
    if (after) return { ...current, end: after.end };
    const before = [...parts].reverse().find((part) => part.end === current.start);
    if (before) return { ...current, start: before.start };
    return fresh;
}

/** Siirtää valinnan alkua tai loppua aikayksikön verran (kriteeri 47). Alku pysyy ennen loppua; muut rajat tarkistaa backend. */
export function nudge(selection: Selection, edge: "start" | "end", steps: number, unitMinutes: number): Selection {
    const next = { ...selection, [edge]: selection[edge] + steps * unitMinutes * 60_000 };
    return next.start < next.end ? next : selection;
}

/** Osuus rivin pituudesta prosentteina: sijainti ruudukossa. */
export function percent(value: number, from: number, to: number): number {
    return ((value - from) / (to - from)) * 100;
}

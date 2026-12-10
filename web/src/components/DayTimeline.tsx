import type { CSSProperties, ReactNode } from "react";
import { Link } from "react-router";
import type { Schemas } from "../api/client";
import { useI18n } from "../i18n";
import { roomClock } from "../i18n/format";
import { freeParts, hourSlots, percent, stationBlocks, type Block, type Selection, type Span } from "./daySlots";
import { Icon } from "./Icon";
import { platformIcon } from "./StationCard";

type Day = Schemas["DayAvailabilityResponse"];
type StationDay = Schemas["StationDayResponse"];
type SlotState = "free" | "partial" | "busy" | "past" | "maintenance";

interface DayTimelineProps {
    day: Day;
    /** Leveä näyttö: kaikki pisteet ruudukossa; kapea: yksi piste kerrallaan, tunnit allekkain (kriteeri 49). */
    wide: boolean;
    /** Kapealla näytöllä näytettävä piste. */
    station: string;
    onStationChange(code: string): void;
    selection: Selection | null;
    /** Lohkon napautus; puuttuu vierailijalta, jolloin lohkot eivät ole painikkeita. */
    onToggle?: (station: string, slot: Span, blocks: Block[]) => void;
    /** Aikaisin valittava hetki: nyt aikayksikköön pyöristettynä (kriteeri 48). */
    notBefore: number;
}

const stateStyles: Record<SlotState, string> = {
    free: "bg-free-container/50 hover:bg-free-container",
    partial: "bg-free-container/30 hover:bg-free-container",
    busy: "bg-surface-low",
    past: "bg-surface-container",
    maintenance: "bg-maintenance-container",
};

const blockStyles: Record<Block["kind"], string> = {
    busy: "bg-busy-container text-on-busy-container",
    event: "bg-secondary-container text-on-secondary-container",
};

const iso = (instant: number) => new Date(instant).toISOString();

function slotState(station: StationDay, slot: Span, blocks: Block[], notBefore: number): SlotState {
    if (station.tila === "huollossa") return "maintenance";
    const free = freeParts(slot, blocks, notBefore).reduce((sum, part) => sum + part.end - part.start, 0);
    if (free === 0) return slot.end <= notBefore ? "past" : "busy";
    return slot.start >= notBefore && free === slot.end - slot.start ? "free" : "partial";
}

function useSlotText() {
    const { t, span } = useI18n();
    const states: Record<SlotState, string> = {
        free: t("paiva.lohkoVapaa"),
        partial: t("paiva.lohkoOsittain"),
        busy: t("paiva.lohkoVarattu"),
        past: t("paiva.lohkoMennyt"),
        maintenance: t("paiva.lohkoHuollossa"),
    };
    return {
        state: (state: SlotState) => states[state],
        label: (station: string, slot: Span, state: SlotState) =>
            t("paiva.lohko", { piste: station, aika: span(iso(slot.start), iso(slot.end)), tila: states[state] }),
        block: (block: Block) => {
            const time = span(iso(block.start), iso(block.end));
            return block.kind === "event"
                ? t("paiva.tapahtumaVali", { aika: time, nimi: block.name ?? "" })
                : t("paiva.varattuVali", { aika: time }) + (block.name ? ` · ${block.name}` : "");
        },
        selected: (selection: Span) => t("paiva.valittu", { aika: span(iso(selection.start), iso(selection.end)) }),
    };
}

/**
 * Päivän tuntiruudukko (spec 010 kriteerit 12, 24, 47–49): tunnit otsakkeena ja viivoina, varatut välit, tapahtumat ja huolto oikeilla kohdillaan
 * sekä nykyhetki. Kirjautunut napauttaa vapaata tuntilohkoa; varaus, jonka tunnisteen rajapinta antaa (admin tai oma), avautuu (kriteeri 42).
 * Säännöt tarkistaa backend (kielto 14).
 */
export function DayTimeline(props: DayTimelineProps) {
    const { day } = props;
    if (!day.aukeaa || !day.sulkeutuu) return null;
    const opens = Date.parse(day.aukeaa);
    const closes = Date.parse(day.sulkeutuu);
    const slots = hourSlots(opens, closes);
    return props.wide ? <Grid {...props} opens={opens} closes={closes} slots={slots} /> : <List {...props} slots={slots} />;
}

function SlotCell({
    station,
    slot,
    state,
    blocks,
    selected,
    onToggle,
    className,
    children,
}: {
    station: string;
    slot: Span;
    state: SlotState;
    blocks: Block[];
    selected: boolean;
    onToggle?: DayTimelineProps["onToggle"];
    className: string;
    children?: ReactNode;
}) {
    const text = useSlotText();
    const base = `${className} ${stateStyles[state]}`;
    if (!onToggle) return <div className={base}>{children}</div>;
    // Valittu lohko on aina napautettavissa, jotta valintaa voi lyhentää; muuten vain lohko, jossa on vapaata aikaa (kriteeri 48).
    const enabled = selected || state === "free" || state === "partial";
    return (
        <button
            type="button"
            disabled={!enabled}
            aria-pressed={selected}
            aria-label={text.label(station, slot, state)}
            data-slot=""
            onClick={() => onToggle(station, slot, blocks)}
            className={`${base} transition-colors duration-[120ms] ease-state disabled:cursor-not-allowed`}
        >
            {children}
        </button>
    );
}

function BlockLabel({ block, className, style }: { block: Block; className: string; style: CSSProperties }) {
    const text = useSlotText();
    const classes = `${className} ${blockStyles[block.kind]} overflow-hidden truncate rounded-sm px-gutter-xs font-label text-label-sm`;
    if (block.bookingId) {
        return (
            <Link
                to={`/varaus/${block.bookingId}`}
                title={text.block(block)}
                style={style}
                className={`${classes} pointer-events-auto underline`}
            >
                {text.block(block)}
            </Link>
        );
    }
    return (
        <span title={text.block(block)} style={style} className={`${classes} pointer-events-none`}>
            {text.block(block)}
        </span>
    );
}

function Grid({
    day,
    selection,
    onToggle,
    notBefore,
    opens,
    closes,
    slots,
}: DayTimelineProps & { opens: number; closes: number; slots: Span[] }) {
    const { t } = useI18n();
    const text = useSlotText();
    const columns = slots.map((slot) => `${(slot.end - slot.start) / 60000}fr`).join(" ");
    const now = Date.now();
    const position = (from: number, to: number) => {
        const left = percent(Math.max(from, opens), opens, closes);
        return { left: `${left}%`, width: `${percent(Math.min(to, closes), opens, closes) - left}%` };
    };

    return (
        <div className="overflow-hidden rounded-md border border-outline-variant bg-surface-lowest">
            <div className="grid grid-cols-[7rem_1fr] border-b border-outline-variant" aria-hidden="true">
                <span />
                <div className="grid" style={{ gridTemplateColumns: columns }}>
                    {slots.map((slot) => (
                        <span
                            key={slot.start}
                            className="border-l border-outline-variant px-gutter-xs py-gutter-xs font-mono text-mono-md text-on-surface-muted"
                        >
                            {roomClock(iso(slot.start)).slice(0, 2)}
                        </span>
                    ))}
                </div>
            </div>
            <ul aria-label={t("paiva.ruudukko")}>
                {day.pelipisteet.map((station) => {
                    const blocks = stationBlocks(station, day.tapahtumat);
                    const selected = selection?.station === station.pelipiste ? selection : null;
                    return (
                        <li key={station.pelipiste} className="grid grid-cols-[7rem_1fr] border-b border-outline-variant last:border-b-0">
                            <span className="flex items-center gap-gutter-xs px-gutter-sm font-title text-title-md text-on-surface">
                                <Icon name={platformIcon(station.alusta)} className="text-primary" />
                                {station.pelipiste}
                            </span>
                            <div className="relative h-16">
                                <div className="grid h-full" style={{ gridTemplateColumns: columns }}>
                                    {slots.map((slot) => (
                                        <SlotCell
                                            key={slot.start}
                                            station={station.pelipiste}
                                            slot={slot}
                                            state={slotState(station, slot, blocks, notBefore)}
                                            blocks={blocks}
                                            selected={selected !== null && slot.start < selected.end && slot.end > selected.start}
                                            onToggle={onToggle}
                                            className="h-full border-l border-outline-variant"
                                        />
                                    ))}
                                </div>
                                {station.tila === "huollossa" ? (
                                    <span className="pointer-events-none absolute inset-x-1 inset-y-2 flex items-center px-gutter-sm font-label text-label-sm text-on-maintenance-container">
                                        {t("tila.maintenance")}
                                    </span>
                                ) : (
                                    blocks
                                        .filter((block) => block.end > opens && block.start < closes)
                                        .map((block) => (
                                            <BlockLabel
                                                key={`${block.kind}-${block.start}`}
                                                block={block}
                                                style={position(block.start, block.end)}
                                                className="absolute inset-y-2 flex items-center"
                                            />
                                        ))
                                )}
                                {selected && (
                                    <span
                                        style={position(selected.start, selected.end)}
                                        className="pointer-events-none absolute inset-y-1 flex items-end overflow-hidden rounded-sm border-2 border-primary bg-primary/10 px-gutter-xs pb-0.5 font-label text-label-sm text-on-surface"
                                    >
                                        {text.selected(selected)}
                                    </span>
                                )}
                                {now > opens && now < closes && (
                                    <span
                                        aria-hidden="true"
                                        style={{ left: `${percent(now, opens, closes)}%` }}
                                        className="pointer-events-none absolute inset-y-0 w-0.5 bg-danger"
                                    />
                                )}
                            </div>
                        </li>
                    );
                })}
            </ul>
        </div>
    );
}

function List({ day, station: code, onStationChange, selection, onToggle, notBefore, slots }: DayTimelineProps & { slots: Span[] }) {
    const { t, clock } = useI18n();
    const text = useSlotText();
    const station = day.pelipisteet.find((item) => item.pelipiste === code) ?? day.pelipisteet[0];
    if (!station) return null;
    const blocks = stationBlocks(station, day.tapahtumat);
    const selected = selection?.station === station.pelipiste ? selection : null;
    const now = Date.now();

    return (
        <div className="flex flex-col gap-gutter-md">
            <div role="group" aria-label={t("paiva.pelipiste")} className="flex flex-wrap gap-gutter-xs">
                {day.pelipisteet.map((item) => (
                    <button
                        key={item.pelipiste}
                        type="button"
                        aria-pressed={item.pelipiste === station.pelipiste}
                        onClick={() => onStationChange(item.pelipiste)}
                        className={`min-h-11 rounded-full border px-gutter-sm font-label text-label-lg ${item.pelipiste === station.pelipiste ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface"}`}
                    >
                        {item.pelipiste}
                    </button>
                ))}
            </div>
            <ul
                aria-label={t("paiva.tunnitPisteelle", { piste: station.pelipiste })}
                className="flex flex-col overflow-hidden rounded-md border border-outline-variant"
            >
                {slots.map((slot) => {
                    const state = slotState(station, slot, blocks, notBefore);
                    const inSlot = (from: number, to: number) => {
                        const top = percent(Math.max(from, slot.start), slot.start, slot.end);
                        return { top: `${top}%`, height: `${percent(Math.min(to, slot.end), slot.start, slot.end) - top}%` };
                    };
                    const isSelected = selected !== null && slot.start < selected.end && slot.end > selected.start;
                    return (
                        <li key={slot.start} className="grid grid-cols-[3.5rem_1fr] border-b border-outline-variant last:border-b-0">
                            <span className="px-gutter-sm py-gutter-xs font-mono text-mono-md text-on-surface-muted">
                                {clock(roomClock(iso(slot.start)))}
                            </span>
                            <div className="relative h-16 border-l border-outline-variant">
                                <SlotCell
                                    station={station.pelipiste}
                                    slot={slot}
                                    state={state}
                                    blocks={blocks}
                                    selected={isSelected}
                                    onToggle={onToggle}
                                    className="absolute inset-0 flex items-center justify-end px-gutter-sm text-right"
                                >
                                    <span className="font-label text-label-sm text-on-surface-muted">
                                        {isSelected ? t("paiva.valittuLyhyt") : text.state(state)}
                                    </span>
                                </SlotCell>
                                {state !== "maintenance" &&
                                    blocks
                                        .filter((block) => block.end > slot.start && block.start < slot.end)
                                        .map((block) => (
                                            <BlockLabel
                                                key={`${block.kind}-${block.start}`}
                                                block={block}
                                                style={inSlot(block.start, block.end)}
                                                className="absolute left-1 right-28 flex items-center"
                                            />
                                        ))}
                                {isSelected && (
                                    <span
                                        aria-hidden="true"
                                        style={inSlot(selected.start, selected.end)}
                                        className="pointer-events-none absolute inset-x-0 border-2 border-primary bg-primary/10"
                                    />
                                )}
                                {now > slot.start && now < slot.end && (
                                    <span
                                        aria-hidden="true"
                                        style={{ top: `${percent(now, slot.start, slot.end)}%` }}
                                        className="pointer-events-none absolute inset-x-0 h-0.5 bg-danger"
                                    />
                                )}
                            </div>
                        </li>
                    );
                })}
            </ul>
        </div>
    );
}

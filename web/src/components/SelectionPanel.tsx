import type { Ref } from "react";
import { Link, useLocation } from "react-router";
import type { Schemas } from "../api/client";
import { needsOnboarding, useSession } from "../api/session";
import { useLoad } from "../api/useLoad";
import { useSubmit } from "../api/useSubmit";
import { useI18n } from "../i18n";
import { formatMinutes, roomInstantOf } from "../i18n/format";
import { Button } from "./Button";
import { nudge, type Selection } from "./daySlots";
import { ErrorMessage } from "./ErrorMessage";
import { Icon } from "./Icon";
import { ModeField } from "./ModeField";

type Booking = Schemas["BookingResponse"];

interface SelectionPanelProps {
    selection: Selection;
    day: string;
    /** Valitun pisteen alusta: Switchille käyttötapa (kriteeri 25). */
    platform: string;
    mode: string;
    /** Aikayksikkö asetuksista (`GET asetukset`); `null`, kunnes asetukset on haettu, jolloin ±-painikkeet ovat pois käytöstä (ADR 0010). */
    unitMinutes: number | null;
    usedRound: number;
    onChange(next: Selection): void;
    onModeChange(mode: string): void;
    onClear(): void;
    onBooked(booking: Booking): void;
    /** Paneelin elementti: päivänäkymä vierittää valitun tunnin paneelin yläpuolelle. */
    panelRef?: Ref<HTMLElement>;
}

/**
 * Valitun välin paneeli (spec 010 kriteerit 24–26, 47): piste, päivä, väli, kesto ja kiintiöstä jäljellä oleva aika. Alkua ja loppua
 * siirretään aikayksikön verran; kellonaikaa ei kirjoiteta. Varaa lähettää pyynnön, ja hylkäys näytetään tässä valinnan säilyessä.
 * Paneeli on matala, jotta se peittää ruudukosta mahdollisimman vähän: leveällä näytöllä yksi rivi.
 * Säännöt (kesto, kiintiö, päällekkäisyys) tarkistaa backend (kielto 14).
 */
export function SelectionPanel(props: SelectionPanelProps) {
    const { selection, unitMinutes } = props;
    const { t, date, time } = useI18n();
    const { api, account } = useSession();
    const location = useLocation();
    const submit = useSubmit();
    const used = useLoad(
        (client) => client.get<Schemas["UsedTimeResponse"]>(`/api/v1/kaytetty-aika?paiva=${props.day}`),
        [props.day, props.usedRound],
    );
    const isSwitch = props.platform === "switch";
    const minutes = Math.round((selection.end - selection.start) / 60000);
    const start = new Date(selection.start).toISOString();
    const end = new Date(selection.end).toISOString();

    const book = async () => {
        const booking = await submit.run(() =>
            api.send<Booking>("POST", "/api/v1/varaukset", {
                pelipiste: selection.station,
                alku: roomInstantOf(selection.start),
                loppu: roomInstantOf(selection.end),
                kayttotapa: isSwitch ? props.mode : null,
            }),
        );
        if (booking) props.onBooked(booking);
    };

    const change = (next: Selection) => {
        submit.clear();
        props.onChange(next);
    };

    const details = [t("valinta.kesto", { kesto: formatMinutes(minutes) })];
    if (used.data) {
        details.push(
            t("valinta.kiintio", {
                jaljella: formatMinutes(Number(used.data.jaljella)),
                kiintio: formatMinutes(Number(used.data.kiintio)),
            }),
        );
    }

    return (
        <section
            ref={props.panelRef}
            aria-label={t("valinta.otsikko")}
            className="sticky bottom-20 z-20 flex flex-col gap-gutter-sm rounded-lg border border-primary bg-surface-lowest p-gutter-sm shadow-lg sm:p-gutter-md lg:bottom-4"
        >
            <div className="grid grid-cols-[1fr_auto] items-center gap-x-gutter-md gap-y-gutter-sm lg:grid-cols-[minmax(0,1fr)_auto_auto_auto]">
                <div className="min-w-0">
                    <h2 className="truncate font-title text-title-md text-on-surface">
                        {selection.station} · {date(start)}
                    </h2>
                    <p className="font-body text-label-sm text-on-surface-muted">{details.join(" · ")}</p>
                </div>
                <button
                    type="button"
                    onClick={props.onClear}
                    aria-label={t("valinta.tyhjenna")}
                    className="inline-flex h-11 w-11 items-center justify-center rounded-base text-on-surface hover:bg-surface-low lg:order-last"
                >
                    <Icon name="close" />
                </button>
                <div className="col-span-2 flex items-end justify-between gap-gutter-sm lg:col-span-1 lg:justify-start">
                    <Stepper
                        label={t("varaa.alkaa")}
                        value={time(start)}
                        earlier={t("valinta.alkuAiemmin", { min: unitMinutes ?? "…" })}
                        later={t("valinta.alkuMyohemmin", { min: unitMinutes ?? "…" })}
                        disabled={unitMinutes === null}
                        onStep={(steps) => {
                            if (unitMinutes !== null) change(nudge(selection, "start", steps, unitMinutes));
                        }}
                    />
                    <span aria-hidden="true" className="pb-gutter-sm text-on-surface-muted">
                        –
                    </span>
                    <Stepper
                        label={t("varaa.paattyy")}
                        value={time(end)}
                        earlier={t("valinta.loppuAiemmin", { min: unitMinutes ?? "…" })}
                        later={t("valinta.loppuMyohemmin", { min: unitMinutes ?? "…" })}
                        disabled={unitMinutes === null}
                        onStep={(steps) => {
                            if (unitMinutes !== null) change(nudge(selection, "end", steps, unitMinutes));
                        }}
                    />
                </div>
                <div className="col-span-2 lg:col-span-1">
                    {account && needsOnboarding(account) ? (
                        <Link
                            to={`/aloitus?paluu=${encodeURIComponent(location.pathname + location.search)}`}
                            className="inline-flex min-h-11 w-full items-center justify-center gap-gutter-sm rounded-base bg-primary px-gutter-md font-label text-label-lg text-on-primary"
                        >
                            <Icon name="person" />
                            {t("valinta.aloitusEnsin")}
                        </Link>
                    ) : (
                        <Button
                            icon="event_available"
                            onClick={book}
                            disabled={submit.pending || (isSwitch && props.mode === "")}
                            className="w-full"
                        >
                            {t("valinta.varaa", { piste: selection.station, aika: `${time(start)}–${time(end)}` })}
                        </Button>
                    )}
                </div>
            </div>
            {isSwitch && <ModeField value={props.mode} onChange={props.onModeChange} />}
            {submit.error !== null && <ErrorMessage error={submit.error} />}
        </section>
    );
}

/** Alun tai lopun siirto aikayksikön verran: − ja + (kriteeri 47). */
function Stepper({
    label,
    value,
    earlier,
    later,
    disabled,
    onStep,
}: {
    label: string;
    value: string;
    earlier: string;
    later: string;
    disabled: boolean;
    onStep(steps: number): void;
}) {
    return (
        <div className="flex flex-col gap-0.5">
            <span className="font-label text-label-sm text-on-surface-muted">{label}</span>
            <div className="flex items-center gap-gutter-xs">
                <button
                    type="button"
                    aria-label={earlier}
                    disabled={disabled}
                    onClick={() => onStep(-1)}
                    className="inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-base border border-outline-variant bg-surface-lowest text-on-surface hover:bg-surface-low disabled:cursor-not-allowed disabled:opacity-60"
                >
                    <Icon name="remove" />
                </button>
                <output aria-label={label} className="min-w-12 text-center font-mono text-mono-md text-on-surface">
                    {value}
                </output>
                <button
                    type="button"
                    aria-label={later}
                    disabled={disabled}
                    onClick={() => onStep(1)}
                    className="inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-base border border-outline-variant bg-surface-lowest text-on-surface hover:bg-surface-low disabled:cursor-not-allowed disabled:opacity-60"
                >
                    <Icon name="add" />
                </button>
            </div>
        </div>
    );
}

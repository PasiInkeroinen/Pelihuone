import { useState, type FormEvent } from "react";
import type { Schemas } from "../api/client";
import { useApi } from "../api/session";
import { useLoad } from "../api/useLoad";
import { useSubmit } from "../api/useSubmit";
import { useI18n } from "../i18n";
import { roomClock, roomDay, roomInstant } from "../i18n/format";
import { bookingRequest, BookingFields, isDraftComplete, type BookingDraft } from "./BookingFields";
import { Button } from "./Button";
import { ConfirmDialog } from "./ConfirmDialog";
import { ErrorMessage } from "./ErrorMessage";
import { TextField } from "./TextField";

type Booking = Schemas["BookingResponse"];
type Mode = "idle" | "move" | "extend" | "cancel" | "end";
/** Rajapinnan sallitut toiminnot (rajapinta.md, Varaus-vastaus). */
type Action = "peru" | "siirra" | "pidenna" | "lopeta";

/**
 * Varauksen toiminnot: alkamattoman voi perua, siirtää ja pidentää (kriteerit 28, 29), käynnissä olevan lopettaa etuajassa (kriteeri 30).
 * Admin käyttää samoja toimintoja kenen tahansa varaukseen (kriteeri 42). Painikkeet tulevat rajapinnan kentästä `toiminnot`,
 * eikä selaimen kello päätä niistä (kriteeri 50, ADR 0010).
 */
export function BookingActions({ booking, onChanged, onRemoved }: { booking: Booking; onChanged(next: Booking): void; onRemoved(): void }) {
    const { t } = useI18n();
    const api = useApi();
    const submit = useSubmit();
    const [mode, setMode] = useState<Mode>("idle");

    if (booking.toiminnot.length === 0) return null;
    const allows = (action: Action) => booking.toiminnot.includes(action);

    const cancel = async () => {
        setMode("idle");
        const done = await submit.run(async () => {
            await api.send("DELETE", `/api/v1/varaukset/${booking.id}`);
            return true;
        });
        if (done) onRemoved();
    };

    const end = async () => {
        setMode("idle");
        const next = await submit.run(() => api.send<Booking>("POST", `/api/v1/varaukset/${booking.id}/lopetus`));
        if (next) onChanged(next);
    };

    const update = async (body: Schemas["UpdateBookingRequest"]) => {
        const next = await submit.run(() => api.send<Booking>("PATCH", `/api/v1/varaukset/${booking.id}`, body));
        if (next) {
            setMode("idle");
            onChanged(next);
        }
    };

    return (
        <div className="flex flex-col gap-gutter-sm">
            <div className="flex flex-wrap gap-gutter-sm">
                {allows("siirra") && (
                    <Button
                        variant="secondary"
                        icon="swap_horiz"
                        onClick={() => setMode(mode === "move" ? "idle" : "move")}
                        aria-expanded={mode === "move"}
                    >
                        {t("varaus.siirra")}
                    </Button>
                )}
                {allows("pidenna") && (
                    <Button
                        variant="secondary"
                        icon="more_time"
                        onClick={() => setMode(mode === "extend" ? "idle" : "extend")}
                        aria-expanded={mode === "extend"}
                    >
                        {t("varaus.pidenna")}
                    </Button>
                )}
                {allows("peru") && (
                    <Button variant="danger" icon="close" onClick={() => setMode("cancel")} disabled={submit.pending}>
                        {t("varaus.peru")}
                    </Button>
                )}
                {allows("lopeta") && (
                    <Button icon="stop_circle" onClick={() => setMode("end")} disabled={submit.pending}>
                        {t("varaus.lopeta")}
                    </Button>
                )}
            </div>
            {mode === "move" && <MoveForm booking={booking} pending={submit.pending} onSubmit={update} onCancel={() => setMode("idle")} />}
            {mode === "extend" && (
                <ExtendForm booking={booking} pending={submit.pending} onSubmit={update} onCancel={() => setMode("idle")} />
            )}
            {submit.error !== null && <ErrorMessage error={submit.error} />}
            {mode === "cancel" && (
                <ConfirmDialog
                    text={t("varaus.peruVahvistus", { piste: booking.pelipiste })}
                    confirmLabel={t("varaus.peru")}
                    onConfirm={cancel}
                    onCancel={() => setMode("idle")}
                />
            )}
            {mode === "end" && (
                <ConfirmDialog
                    text={t("varaus.lopetaVahvistus", { piste: booking.pelipiste })}
                    confirmLabel={t("varaus.lopeta")}
                    onConfirm={end}
                    onCancel={() => setMode("idle")}
                />
            )}
        </div>
    );
}

function MoveForm({
    booking,
    pending,
    onSubmit,
    onCancel,
}: {
    booking: Booking;
    pending: boolean;
    onSubmit(body: Schemas["UpdateBookingRequest"]): void;
    onCancel(): void;
}) {
    const { t } = useI18n();
    const stations = useLoad((api) => api.get<Schemas["StationResponse"][]>("/api/v1/pelipisteet"), []);
    const [draft, setDraft] = useState<BookingDraft>({
        piste: booking.pelipiste,
        paiva: roomDay(new Date(booking.alku)),
        alku: roomClock(booking.alku),
        loppu: roomClock(booking.loppu),
        kayttotapa: booking.kayttotapa ?? "",
    });
    const list = stations.data ?? [];

    const send = (event: FormEvent) => {
        event.preventDefault();
        if (isDraftComplete(draft, list)) onSubmit(bookingRequest(draft, list));
    };

    return (
        <form
            onSubmit={send}
            aria-label={t("varaus.siirraOtsikko")}
            className="flex flex-col gap-gutter-md rounded-md border border-outline-variant bg-surface-low p-gutter-md"
        >
            <BookingFields draft={draft} stations={list} onChange={setDraft} />
            <div className="flex flex-wrap gap-gutter-sm">
                <Button type="submit" disabled={pending}>
                    {t("varaus.tallennaSiirto")}
                </Button>
                <Button variant="ghost" onClick={onCancel}>
                    {t("yleinen.peruuta")}
                </Button>
            </div>
        </form>
    );
}

function ExtendForm({
    booking,
    pending,
    onSubmit,
    onCancel,
}: {
    booking: Booking;
    pending: boolean;
    onSubmit(body: Schemas["UpdateBookingRequest"]): void;
    onCancel(): void;
}) {
    const { t } = useI18n();
    const [end, setEnd] = useState(roomClock(booking.loppu));

    const send = (event: FormEvent) => {
        event.preventDefault();
        // Pelkkä loppu on pidennys (rajapinta.md, PATCH); muut kentät jätetään pois.
        if (end !== "")
            onSubmit({ pelipiste: null, alku: null, loppu: roomInstant(roomDay(new Date(booking.alku)), end), kayttotapa: null });
    };

    return (
        <form
            onSubmit={send}
            aria-label={t("varaus.pidennaOtsikko")}
            className="flex flex-col gap-gutter-md rounded-md border border-outline-variant bg-surface-low p-gutter-md"
        >
            <TextField label={t("varaus.uusiLoppu")} type="time" value={end} required onChange={(event) => setEnd(event.target.value)} />
            <div className="flex flex-wrap gap-gutter-sm">
                <Button type="submit" disabled={pending}>
                    {t("varaus.tallennaPidennys")}
                </Button>
                <Button variant="ghost" onClick={onCancel}>
                    {t("yleinen.peruuta")}
                </Button>
            </div>
        </form>
    );
}

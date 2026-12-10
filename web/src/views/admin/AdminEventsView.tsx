import { useState, type FormEvent } from "react";
import type { Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { usePaged } from "../../api/usePaged";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { SectionTitle } from "../../components/SectionTitle";
import { TextArea } from "../../components/TextArea";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";
import { roomInstant, today } from "../../i18n/format";

type RoomEvent = Schemas["RoomEventResponse"];
type Organized = Schemas["OrganizeRoomEventResponse"];

/**
 * Tapahtumien hallinta (spec 010 kriteeri 36): järjestäminen näyttää perutut varaukset (piste ja aika), ja tulevan tapahtuman voi perua.
 * Peru-painike näkyy rajapinnan kentän `toiminnot` mukaan, ei selaimen kellon (kriteeri 50, ADR 0010).
 */
export function AdminEventsView() {
    const { t, date, span } = useI18n();
    const api = useApi();
    const events = usePaged<RoomEvent>(`/api/v1/tapahtumat?alkaen=${today()}`);
    const [form, setForm] = useState({ nimi: "", kuvaus: "", paiva: today(), alku: "", loppu: "" });
    const [organized, setOrganized] = useState<Organized | null>(null);
    const [cancelling, setCancelling] = useState<RoomEvent | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const submit = useSubmit();
    const cancelSubmit = useSubmit();
    const complete = form.nimi.trim() !== "" && form.paiva !== "" && form.alku !== "" && form.loppu !== "";

    const organize = async (event: FormEvent) => {
        event.preventDefault();
        if (!complete) return;
        setOrganized(null);
        const created = await submit.run(() =>
            api.send<Organized>("POST", "/api/v1/tapahtumat", {
                nimi: form.nimi.trim(),
                kuvaus: form.kuvaus.trim(),
                alku: roomInstant(form.paiva, form.alku),
                loppu: roomInstant(form.paiva, form.loppu),
            }),
        );
        if (created) {
            setOrganized(created);
            setForm({ ...form, nimi: "", kuvaus: "" });
            events.reload();
        }
    };

    const cancel = async (target: RoomEvent) => {
        setCancelling(null);
        const done = await cancelSubmit.run(async () => {
            await api.send("DELETE", `/api/v1/tapahtumat/${target.id}`);
            return true;
        });
        if (done) {
            setNotice(t("adminTapahtumat.peruttu", { nimi: target.nimi }));
            events.reload();
        }
    };

    return (
        <Page title={t("adminTapahtumat.otsikko")}>
            <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                <Card>
                    <SectionTitle>{t("adminTapahtumat.luo")}</SectionTitle>
                    <form onSubmit={organize} className="flex flex-col gap-gutter-md">
                        <TextField
                            label={t("adminTapahtumat.nimi")}
                            value={form.nimi}
                            required
                            maxLength={150}
                            onChange={(event) => setForm({ ...form, nimi: event.target.value })}
                        />
                        <TextArea
                            label={t("adminTapahtumat.kuvaus")}
                            value={form.kuvaus}
                            onChange={(event) => setForm({ ...form, kuvaus: event.target.value })}
                        />
                        <TextField
                            label={t("varaa.paiva")}
                            type="date"
                            value={form.paiva}
                            required
                            onChange={(event) => setForm({ ...form, paiva: event.target.value })}
                        />
                        <div className="grid grid-cols-2 gap-gutter-md">
                            <TextField
                                label={t("varaa.alkaa")}
                                type="time"
                                value={form.alku}
                                required
                                onChange={(event) => setForm({ ...form, alku: event.target.value })}
                            />
                            <TextField
                                label={t("varaa.paattyy")}
                                type="time"
                                value={form.loppu}
                                required
                                onChange={(event) => setForm({ ...form, loppu: event.target.value })}
                            />
                        </div>
                        {submit.error !== null && <ErrorMessage error={submit.error} />}
                        <Button type="submit" icon="add" disabled={submit.pending || !complete} className="self-start">
                            {t("adminTapahtumat.luoPainike")}
                        </Button>
                    </form>
                    {organized && (
                        <div
                            role="status"
                            className="flex flex-col gap-gutter-sm rounded-md bg-free-container p-gutter-md text-on-free-container"
                        >
                            <p className="font-title text-title-md">{t("adminTapahtumat.luotu", { nimi: organized.nimi })}</p>
                            <p className="font-body text-body-md">
                                {t("adminTapahtumat.perututMaara", { maara: organized.perututVaraukset.length })}
                            </p>
                            {organized.perututVaraukset.length > 0 && (
                                <ul className="flex flex-col gap-gutter-xs font-body text-body-md">
                                    {organized.perututVaraukset.map((booking) => (
                                        <li key={booking.id}>
                                            {booking.pelipiste} · {span(booking.alku, booking.loppu)}
                                        </li>
                                    ))}
                                </ul>
                            )}
                        </div>
                    )}
                </Card>
                <Card>
                    <SectionTitle>{t("adminTapahtumat.tulevat")}</SectionTitle>
                    {notice && <Notice>{notice}</Notice>}
                    {events.error && <ErrorMessage error={events.error} onRetry={events.reload} />}
                    {cancelSubmit.error !== null && <ErrorMessage error={cancelSubmit.error} />}
                    {!events.loading && events.items.length === 0 && (
                        <p className="text-on-surface-muted">{t("tapahtumat.eiTapahtumia")}</p>
                    )}
                    <ul className="flex flex-col divide-y divide-outline-variant">
                        {events.items.map((event) => (
                            <li
                                key={event.id}
                                className="flex flex-col gap-gutter-sm py-gutter-sm sm:flex-row sm:items-center sm:justify-between"
                            >
                                <div className="flex flex-col gap-gutter-xs">
                                    <span className="font-title text-title-md text-on-surface">{event.nimi}</span>
                                    <span className="font-body text-body-md text-on-surface-muted">
                                        {date(event.alku)} · {span(event.alku, event.loppu)}
                                    </span>
                                </div>
                                {event.toiminnot.includes("peru") && (
                                    <Button
                                        variant="danger"
                                        icon="close"
                                        onClick={() => setCancelling(event)}
                                        aria-label={t("adminTapahtumat.peruNimi", { nimi: event.nimi })}
                                    >
                                        {t("adminTapahtumat.peru")}
                                    </Button>
                                )}
                            </li>
                        ))}
                    </ul>
                    {events.loading && <Loading />}
                    {events.hasMore && !events.loading && (
                        <Button variant="secondary" onClick={events.more} className="self-center">
                            {t("yleinen.naytaLisaa")}
                        </Button>
                    )}
                </Card>
            </div>
            {cancelling && (
                <ConfirmDialog
                    text={t("adminTapahtumat.peruVahvistus", { nimi: cancelling.nimi })}
                    confirmLabel={t("adminTapahtumat.peru")}
                    onConfirm={() => cancel(cancelling)}
                    onCancel={() => setCancelling(null)}
                />
            )}
        </Page>
    );
}

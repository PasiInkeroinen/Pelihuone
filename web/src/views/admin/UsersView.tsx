import { useState, type FormEvent } from "react";
import type { Page as ApiPage, Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { SectionTitle } from "../../components/SectionTitle";
import { SelectField } from "../../components/SelectField";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";
import { roomInstant, today } from "../../i18n/format";

type User = Schemas["UserSummaryResponse"];
type Suspension = Schemas["SuspensionResponse"];

/**
 * Käyttäjät (spec 010 kriteeri 39): haku näyttönimellä tai osoitteella, roolin anto ja esto (alku, loppu, syy).
 * Eston perumat varaukset näytetään. Voimassa olevat estot listataan, ja eston voi poistaa. Osoite ei näy tuloksissa (kielto 8).
 */
export function UsersView() {
    const { t, date, time } = useI18n();
    const api = useApi();
    const [query, setQuery] = useState("");
    const [results, setResults] = useState<User[] | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const [suspended, setSuspended] = useState<Suspension | null>(null);
    const search = useSubmit();
    const suspensions = useLoad((client) => client.get<Schemas["ActiveSuspensionResponse"][]>("/api/v1/estot"), []);
    const liftSubmit = useSubmit();

    const find = async (event: FormEvent) => {
        event.preventDefault();
        const value = query.trim();
        if (value === "") return;
        // Osoitteella haetaan täsmälleen, näyttönimellä osalla nimestä (rajapinta.md, Käyttäjähaku).
        const parameter = value.includes("@") ? `sahkoposti=${encodeURIComponent(value)}` : `haku=${encodeURIComponent(value)}`;
        const page = await search.run(() => api.get<ApiPage<User>>(`/api/v1/kayttajat?${parameter}&sivu=1&koko=50`));
        if (page) setResults(page.kohteet);
    };

    const updated = (user: User, text: string) => {
        setResults((current) => current?.map((item) => (item.id === user.id ? user : item)) ?? null);
        setNotice(text);
    };

    const lift = async (id: string, name: string) => {
        const ok = await liftSubmit.run(async () => {
            await api.send("DELETE", `/api/v1/estot/${id}`);
            return true;
        });
        if (ok) {
            setNotice(t("kayttajat.estoPoistettu", { nimi: name }));
            suspensions.reload();
        }
    };

    return (
        <Page title={t("kayttajat.otsikko")}>
            {notice && <Notice>{notice}</Notice>}
            <Card>
                <form onSubmit={find} className="grid grid-cols-1 items-end gap-gutter-md sm:grid-cols-[1fr_auto]">
                    <TextField
                        label={t("kayttajat.haku")}
                        hint={t("kayttajat.hakuOhje")}
                        type="search"
                        value={query}
                        required
                        onChange={(event) => setQuery(event.target.value)}
                    />
                    <Button type="submit" icon="search" disabled={search.pending || query.trim() === ""}>
                        {t("kayttajat.hae")}
                    </Button>
                </form>
                {search.error !== null && <ErrorMessage error={search.error} />}
            </Card>
            {suspended && <SuspensionResult suspension={suspended} />}
            {results && (
                <Card>
                    <SectionTitle>{t("kayttajat.tulokset")}</SectionTitle>
                    {results.length === 0 && <p className="text-on-surface-muted">{t("kayttajat.eiTuloksia")}</p>}
                    <ul className="flex flex-col divide-y divide-outline-variant">
                        {results.map((user) => (
                            <UserRow
                                key={user.id}
                                user={user}
                                onRoleChanged={(next) => updated(next, t("kayttajat.rooliAnnettu", { nimi: next.nayttonimi ?? "" }))}
                                onSuspended={(suspension) => {
                                    setSuspended(suspension);
                                    updated(
                                        { ...user, estettyAsti: suspension.loppu },
                                        t("kayttajat.estetty", { nimi: user.nayttonimi ?? "" }),
                                    );
                                    suspensions.reload();
                                }}
                            />
                        ))}
                    </ul>
                </Card>
            )}
            <Card>
                <SectionTitle>{t("kayttajat.voimassaOlevatEstot")}</SectionTitle>
                {suspensions.error && <ErrorMessage error={suspensions.error} onRetry={suspensions.reload} />}
                {suspensions.loading && !suspensions.data && <Loading />}
                {suspensions.data?.length === 0 && <p className="text-on-surface-muted">{t("kayttajat.eiEstoja")}</p>}
                {liftSubmit.error !== null && <ErrorMessage error={liftSubmit.error} />}
                <ul className="flex flex-col divide-y divide-outline-variant">
                    {suspensions.data?.map((suspension) => (
                        <li
                            key={suspension.id}
                            className="flex flex-col gap-gutter-sm py-gutter-sm sm:flex-row sm:items-center sm:justify-between"
                        >
                            <div className="flex flex-col gap-gutter-xs">
                                <span className="font-title text-title-md text-on-surface">
                                    {suspension.kayttaja.nayttonimi ?? t("kayttajat.nimeton")}
                                </span>
                                <span className="font-body text-body-md text-on-surface-muted">
                                    {t("kayttajat.estoVali", {
                                        alku: `${date(suspension.alku)} ${time(suspension.alku)}`,
                                        loppu: `${date(suspension.loppu)} ${time(suspension.loppu)}`,
                                    })}
                                </span>
                                <span className="font-body text-body-md text-on-surface-muted">
                                    {t("kayttajat.syy", { syy: suspension.syy })}
                                </span>
                            </div>
                            <Button
                                variant="secondary"
                                icon="lock_open"
                                onClick={() => lift(suspension.id, suspension.kayttaja.nayttonimi ?? "")}
                                aria-label={t("kayttajat.poistaEstoNimi", { nimi: suspension.kayttaja.nayttonimi ?? "" })}
                            >
                                {t("kayttajat.poistaEsto")}
                            </Button>
                        </li>
                    ))}
                </ul>
            </Card>
        </Page>
    );
}

function UserRow({
    user,
    onRoleChanged,
    onSuspended,
}: {
    user: User;
    onRoleChanged(next: User): void;
    onSuspended(suspension: Suspension): void;
}) {
    const { t, tOr, date } = useI18n();
    const api = useApi();
    const [role, setRole] = useState(user.rooli);
    const [suspending, setSuspending] = useState(false);
    const submit = useSubmit();
    const name = user.nayttonimi ?? t("kayttajat.nimeton");

    const assign = async () => {
        const account = await submit.run(() =>
            api.send<Schemas["OwnAccountResponse"]>("PUT", `/api/v1/kayttajat/${user.id}/rooli`, { rooli: role }),
        );
        if (account) onRoleChanged({ ...user, rooli: account.rooli, nayttonimi: account.nayttonimi });
    };

    return (
        <li className="flex flex-col gap-gutter-sm py-gutter-md">
            <div className="flex flex-col gap-gutter-xs">
                <span className="font-title text-title-md text-on-surface">{name}</span>
                <span className="font-body text-body-md text-on-surface-muted">
                    {tOr(`rooli.${user.rooli}`, user.rooli)}
                    {user.estettyAsti ? ` · ${t("kayttajat.estettyAsti", { aika: date(user.estettyAsti) })}` : ""}
                </span>
            </div>
            <div className="flex flex-wrap items-end gap-gutter-sm">
                <div className="min-w-[12rem]">
                    <SelectField
                        label={t("kayttajat.rooliNimi", { nimi: name })}
                        value={role}
                        onChange={(event) => setRole(event.target.value)}
                    >
                        <option value="opiskelija">{t("rooli.opiskelija")}</option>
                        <option value="admin">{t("rooli.admin")}</option>
                    </SelectField>
                </div>
                <Button variant="secondary" onClick={assign} disabled={submit.pending || role === user.rooli}>
                    {t("kayttajat.annaRooli")}
                </Button>
                <Button variant="danger" icon="block" onClick={() => setSuspending(!suspending)} aria-expanded={suspending}>
                    {t("kayttajat.esta")}
                </Button>
            </div>
            {submit.error !== null && <ErrorMessage error={submit.error} />}
            {suspending && (
                <SuspendForm
                    user={user}
                    onDone={(suspension) => {
                        setSuspending(false);
                        onSuspended(suspension);
                    }}
                />
            )}
        </li>
    );
}

function SuspendForm({ user, onDone }: { user: User; onDone(suspension: Suspension): void }) {
    const { t } = useI18n();
    const api = useApi();
    const [form, setForm] = useState({ alkuPaiva: today(), alkuKlo: "", loppuPaiva: "", loppuKlo: "", syy: "" });
    const submit = useSubmit();
    const complete = Object.values(form).every((value) => value.trim() !== "");

    const send = async (event: FormEvent) => {
        event.preventDefault();
        if (!complete) return;
        const suspension = await submit.run(() =>
            api.send<Suspension>("POST", "/api/v1/estot", {
                kayttaja: user.id,
                alku: roomInstant(form.alkuPaiva, form.alkuKlo),
                loppu: roomInstant(form.loppuPaiva, form.loppuKlo),
                syy: form.syy.trim(),
            }),
        );
        if (suspension) onDone(suspension);
    };

    return (
        <form
            onSubmit={send}
            aria-label={t("kayttajat.estoLomake")}
            className="flex flex-col gap-gutter-md rounded-md border border-outline-variant bg-surface-low p-gutter-md"
        >
            <div className="grid grid-cols-2 gap-gutter-md">
                <TextField
                    label={t("kayttajat.alkuPaiva")}
                    type="date"
                    value={form.alkuPaiva}
                    required
                    onChange={(event) => setForm({ ...form, alkuPaiva: event.target.value })}
                />
                <TextField
                    label={t("kayttajat.alkuKlo")}
                    type="time"
                    value={form.alkuKlo}
                    required
                    onChange={(event) => setForm({ ...form, alkuKlo: event.target.value })}
                />
                <TextField
                    label={t("kayttajat.loppuPaiva")}
                    type="date"
                    value={form.loppuPaiva}
                    required
                    onChange={(event) => setForm({ ...form, loppuPaiva: event.target.value })}
                />
                <TextField
                    label={t("kayttajat.loppuKlo")}
                    type="time"
                    value={form.loppuKlo}
                    required
                    onChange={(event) => setForm({ ...form, loppuKlo: event.target.value })}
                />
            </div>
            <TextField
                label={t("kayttajat.estonSyy")}
                value={form.syy}
                required
                maxLength={500}
                onChange={(event) => setForm({ ...form, syy: event.target.value })}
            />
            {submit.error !== null && <ErrorMessage error={submit.error} />}
            <Button type="submit" variant="danger" disabled={submit.pending || !complete} className="self-start">
                {t("kayttajat.vahvistaEsto")}
            </Button>
        </form>
    );
}

function SuspensionResult({ suspension }: { suspension: Suspension }) {
    const { t, date, span } = useI18n();
    return (
        <div
            role="status"
            className="flex flex-col gap-gutter-sm rounded-md bg-maintenance-container p-gutter-md text-on-maintenance-container"
        >
            <p className="font-title text-title-md">{t("kayttajat.estonPerumat", { maara: suspension.perututVaraukset.length })}</p>
            {suspension.perututVaraukset.length > 0 && (
                <ul className="flex flex-col gap-gutter-xs font-body text-body-md">
                    {suspension.perututVaraukset.map((booking) => (
                        <li key={booking.id}>
                            {booking.pelipiste} · {date(booking.alku)} · {span(booking.alku, booking.loppu)}
                        </li>
                    ))}
                </ul>
            )}
        </div>
    );
}

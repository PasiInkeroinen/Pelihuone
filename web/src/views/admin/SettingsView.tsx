import { useEffect, useState, type FormEvent } from "react";
import type { Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { CheckboxField } from "../../components/CheckboxField";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { SectionTitle } from "../../components/SectionTitle";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";

type Settings = Schemas["SettingsResponse"];
type Policy = Schemas["BookingPolicyDto"];

/** Viikonpäivät rajapinnan avaimina (rajapinta.md, Asetukset). */
const weekdays = ["maanantai", "tiistai", "keskiviikko", "torstai", "perjantai", "lauantai", "sunnuntai"] as const;
type Weekday = (typeof weekdays)[number];
type DayHours = { open: boolean; aukeaa: string; sulkeutuu: string };

const policyFields = ["aikayksikko", "vahimmaiskesto", "enimmaiskesto", "paivakiintio", "varaushorisonttiPaivina"] as const;
type PolicyField = (typeof policyFields)[number];

function hoursFrom(settings: Settings): Record<Weekday, DayHours> {
    return Object.fromEntries(
        weekdays.map((day) => {
            const hours = settings.aukioloajat[day];
            return [day, { open: hours != null, aukeaa: hours?.aukeaa ?? "", sulkeutuu: hours?.sulkeutuu ?? "" }];
        }),
    ) as Record<Weekday, DayHours>;
}

/**
 * Asetukset (spec 010 kriteeri 38): aukioloajat viikonpäivittäin, poikkeuspäivät ja varausasetukset.
 * Arvot tarkistaa backend; 422 `virheelliset-asetukset` näytetään (kielto 14).
 */
export function SettingsView() {
    const { t } = useI18n();
    const settings = useLoad((api) => api.get<Settings>("/api/v1/asetukset"), []);
    const [current, setCurrent] = useState<Settings | null>(null);
    const [notice, setNotice] = useState<string | null>(null);

    useEffect(() => {
        if (settings.data) setCurrent(settings.data);
    }, [settings.data]);

    const saved = (next: Settings | null, text: string) => {
        if (next) setCurrent(next);
        else settings.reload();
        setNotice(text);
    };

    return (
        <Page title={t("asetukset.otsikko")}>
            {notice && <Notice>{notice}</Notice>}
            {settings.error && <ErrorMessage error={settings.error} onRetry={settings.reload} />}
            {settings.loading && !current && <Loading />}
            {current && (
                <div className="grid grid-cols-1 gap-gutter-lg xl:grid-cols-2">
                    <OpeningHours
                        key={JSON.stringify(current.aukioloajat)}
                        settings={current}
                        onSaved={(next) => saved(next, t("asetukset.aukioloTallennettu"))}
                    />
                    <div className="flex flex-col gap-gutter-lg">
                        <Exceptions settings={current} onSaved={(next, text) => saved(next, text)} />
                        <PolicyForm
                            key={JSON.stringify(current.varausasetukset)}
                            policy={current.varausasetukset}
                            onSaved={(next) => saved(next, t("asetukset.varausasetuksetTallennettu"))}
                        />
                    </div>
                </div>
            )}
        </Page>
    );
}

function OpeningHours({ settings, onSaved }: { settings: Settings; onSaved(next: Settings): void }) {
    const { t } = useI18n();
    const api = useApi();
    const [hours, setHours] = useState(() => hoursFrom(settings));
    const submit = useSubmit();

    const set = (day: Weekday, change: Partial<DayHours>) => setHours({ ...hours, [day]: { ...hours[day], ...change } });

    const save = async (event: FormEvent) => {
        event.preventDefault();
        const body = Object.fromEntries(
            weekdays.filter((day) => hours[day].open).map((day) => [day, { aukeaa: hours[day].aukeaa, sulkeutuu: hours[day].sulkeutuu }]),
        );
        const next = await submit.run(() => api.send<Settings>("PUT", "/api/v1/asetukset/aukioloajat", body));
        if (next) onSaved(next);
    };

    return (
        <Card>
            <SectionTitle>{t("asetukset.aukioloajat")}</SectionTitle>
            <form onSubmit={save} className="flex flex-col gap-gutter-md">
                {weekdays.map((day) => (
                    <fieldset
                        key={day}
                        className="grid grid-cols-1 items-end gap-gutter-sm rounded-base border border-outline-variant p-gutter-sm sm:grid-cols-[10rem_1fr_1fr]"
                    >
                        <legend className="sr-only">{t(`viikonpaiva.${day}`)}</legend>
                        <CheckboxField
                            label={t(`viikonpaiva.${day}`)}
                            checked={hours[day].open}
                            onChange={(event) => set(day, { open: event.target.checked })}
                        />
                        {hours[day].open ? (
                            <>
                                <TextField
                                    label={t("asetukset.aukeaa", { paiva: t(`viikonpaiva.${day}`) })}
                                    type="time"
                                    value={hours[day].aukeaa}
                                    required
                                    onChange={(event) => set(day, { aukeaa: event.target.value })}
                                />
                                <TextField
                                    label={t("asetukset.sulkeutuu", { paiva: t(`viikonpaiva.${day}`) })}
                                    type="time"
                                    value={hours[day].sulkeutuu}
                                    required
                                    onChange={(event) => set(day, { sulkeutuu: event.target.value })}
                                />
                            </>
                        ) : (
                            <p className="font-body text-body-md text-on-surface-muted sm:col-span-2">{t("paiva.suljettu")}</p>
                        )}
                    </fieldset>
                ))}
                {submit.error !== null && <ErrorMessage error={submit.error} />}
                <Button type="submit" disabled={submit.pending} className="self-start">
                    {t("asetukset.tallennaAukiolo")}
                </Button>
            </form>
        </Card>
    );
}

function Exceptions({ settings, onSaved }: { settings: Settings; onSaved(next: Settings | null, text: string): void }) {
    const { t, day: formatDay, clock } = useI18n();
    const api = useApi();
    const [form, setForm] = useState({ paiva: "", closed: true, aukeaa: "", sulkeutuu: "" });
    const submit = useSubmit();
    const removeSubmit = useSubmit();

    const add = async (event: FormEvent) => {
        event.preventDefault();
        if (form.paiva === "") return;
        const body = form.closed ? {} : { aukeaa: form.aukeaa, sulkeutuu: form.sulkeutuu };
        const next = await submit.run(() => api.send<Settings>("PUT", `/api/v1/asetukset/poikkeuspaivat/${form.paiva}`, body));
        if (next) {
            setForm({ paiva: "", closed: true, aukeaa: "", sulkeutuu: "" });
            onSaved(next, t("asetukset.poikkeusTallennettu"));
        }
    };

    const remove = async (day: string) => {
        const ok = await removeSubmit.run(async () => {
            await api.send("DELETE", `/api/v1/asetukset/poikkeuspaivat/${day}`);
            return true;
        });
        if (ok) onSaved(null, t("asetukset.poikkeusPoistettu"));
    };

    return (
        <Card>
            <SectionTitle>{t("asetukset.poikkeuspaivat")}</SectionTitle>
            {settings.poikkeuspaivat.length === 0 && <p className="text-on-surface-muted">{t("asetukset.eiPoikkeuksia")}</p>}
            <ul className="flex flex-col divide-y divide-outline-variant">
                {settings.poikkeuspaivat.map((exception) => (
                    <li key={exception.paiva} className="flex items-center justify-between gap-gutter-sm py-gutter-sm">
                        <span className="font-body text-body-md text-on-surface">
                            {formatDay(exception.paiva)} ·{" "}
                            {exception.aukeaa && exception.sulkeutuu
                                ? t("asetukset.poikkeusAuki", { aukeaa: clock(exception.aukeaa), sulkeutuu: clock(exception.sulkeutuu) })
                                : t("paiva.suljettu")}
                        </span>
                        <Button
                            variant="ghost"
                            icon="delete"
                            onClick={() => remove(exception.paiva)}
                            aria-label={t("asetukset.poistaPoikkeus", { paiva: formatDay(exception.paiva) })}
                        >
                            {t("yleinen.poista")}
                        </Button>
                    </li>
                ))}
            </ul>
            {removeSubmit.error !== null && <ErrorMessage error={removeSubmit.error} />}
            <form onSubmit={add} className="flex flex-col gap-gutter-md border-t border-outline-variant pt-gutter-md">
                <TextField
                    label={t("asetukset.poikkeusPaiva")}
                    type="date"
                    value={form.paiva}
                    required
                    onChange={(event) => setForm({ ...form, paiva: event.target.value })}
                />
                <CheckboxField
                    label={t("asetukset.suljettuKokoPaivan")}
                    checked={form.closed}
                    onChange={(event) => setForm({ ...form, closed: event.target.checked })}
                />
                {!form.closed && (
                    <div className="grid grid-cols-2 gap-gutter-md">
                        <TextField
                            label={t("asetukset.aukeaaKlo")}
                            type="time"
                            value={form.aukeaa}
                            required
                            onChange={(event) => setForm({ ...form, aukeaa: event.target.value })}
                        />
                        <TextField
                            label={t("asetukset.sulkeutuuKlo")}
                            type="time"
                            value={form.sulkeutuu}
                            required
                            onChange={(event) => setForm({ ...form, sulkeutuu: event.target.value })}
                        />
                    </div>
                )}
                {submit.error !== null && <ErrorMessage error={submit.error} />}
                <Button type="submit" icon="add" disabled={submit.pending || form.paiva === ""} className="self-start">
                    {t("asetukset.lisaaPoikkeus")}
                </Button>
            </form>
        </Card>
    );
}

function PolicyForm({ policy, onSaved }: { policy: Policy; onSaved(next: Settings): void }) {
    const { t } = useI18n();
    const api = useApi();
    const [values, setValues] = useState<Record<PolicyField, string>>(
        () =>
            Object.fromEntries(policyFields.map((field) => [field, policy[field] == null ? "" : String(policy[field])])) as Record<
                PolicyField,
                string
            >,
    );
    const submit = useSubmit();

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (policyFields.some((field) => values[field] === "")) return;
        const body = Object.fromEntries(policyFields.map((field) => [field, Number(values[field])]));
        const next = await submit.run(() => api.send<Settings>("PUT", "/api/v1/asetukset/varausasetukset", body));
        if (next) onSaved(next);
    };

    return (
        <Card>
            <SectionTitle>{t("asetukset.varausasetukset")}</SectionTitle>
            <form onSubmit={save} className="flex flex-col gap-gutter-md">
                <div className="grid grid-cols-1 gap-gutter-md sm:grid-cols-2">
                    {policyFields.map((field) => (
                        <TextField
                            key={field}
                            label={t(`asetukset.${field}`)}
                            type="number"
                            inputMode="numeric"
                            min={0}
                            value={values[field]}
                            required
                            onChange={(event) => setValues({ ...values, [field]: event.target.value })}
                        />
                    ))}
                </div>
                {submit.error !== null && <ErrorMessage error={submit.error} />}
                <Button type="submit" disabled={submit.pending} className="self-start">
                    {t("asetukset.tallennaVarausasetukset")}
                </Button>
            </form>
        </Card>
    );
}

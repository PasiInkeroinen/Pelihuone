import { useState } from "react";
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
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";
import { addDays, formatMinutes, formatPercent, today, weekdayIndex } from "../../i18n/format";

type Usage = Schemas["UsageResponse"];
type Period = { alku: string; loppu: string };

/** Kuluva viikko maanantaista sunnuntaihin pelihuoneen ajassa. */
function currentWeek(): Period {
    const day = today();
    const monday = addDays(day, -weekdayIndex(day));
    return { alku: monday, loppu: addDays(monday, 6) };
}

/**
 * Hallinnan yleiskuva (spec 010 kriteeri 35): valitun jakson käyttöaste pisteittäin ja päivittäin (oletus kuluva viikko)
 * sekä odottavien ja epäonnistuneiden ilmoitusten määrä. Luvut laskee backend (sääntö 29).
 */
export function OverviewView() {
    const { t } = useI18n();
    const [period, setPeriod] = useState<Period>(currentWeek);
    const usage = useLoad(
        (api) => api.get<Usage>(`/api/v1/kayttoaste?alku=${period.alku}&loppu=${period.loppu}`),
        [period.alku, period.loppu],
    );

    const week = currentWeek();
    const presets: { label: string; value: Period }[] = [
        { label: t("yleiskuva.tamaViikko"), value: week },
        { label: t("yleiskuva.edellinenViikko"), value: { alku: addDays(week.alku, -7), loppu: addDays(week.loppu, -7) } },
        { label: t("yleiskuva.viimeiset30"), value: { alku: addDays(today(), -29), loppu: today() } },
    ];

    return (
        <Page title={t("yleiskuva.otsikko")}>
            <Notifications />
            <Card>
                <div role="group" aria-label={t("yleiskuva.jakso")} className="flex flex-wrap gap-gutter-sm">
                    {presets.map((preset) => {
                        const active = preset.value.alku === period.alku && preset.value.loppu === period.loppu;
                        return (
                            <button
                                key={preset.label}
                                type="button"
                                aria-pressed={active}
                                onClick={() => setPeriod(preset.value)}
                                className={`min-h-11 rounded-full border px-gutter-md font-label text-label-lg ${active ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface hover:bg-surface-low"}`}
                            >
                                {preset.label}
                            </button>
                        );
                    })}
                </div>
                <div className="grid grid-cols-2 gap-gutter-md sm:max-w-md">
                    <TextField
                        label={t("yleiskuva.alku")}
                        type="date"
                        value={period.alku}
                        onChange={(event) => event.target.value && setPeriod({ ...period, alku: event.target.value })}
                    />
                    <TextField
                        label={t("yleiskuva.loppu")}
                        type="date"
                        value={period.loppu}
                        onChange={(event) => event.target.value && setPeriod({ ...period, loppu: event.target.value })}
                    />
                </div>
            </Card>
            {usage.error && <ErrorMessage error={usage.error} onRetry={usage.reload} />}
            {usage.loading && !usage.data && <Loading />}
            {usage.data && <UsageReport usage={usage.data} />}
        </Page>
    );
}

function UsageReport({ usage }: { usage: Usage }) {
    const { t, tOr, shortDay, language } = useI18n();
    const percent = (value: number | string | null) => (value == null ? t("yleiskuva.eiAukioloa") : formatPercent(Number(value), language));
    const cancelled = Object.entries(usage.perutut);

    return (
        <>
            <div className="grid grid-cols-1 gap-gutter-md sm:grid-cols-3">
                <Card>
                    <span className="font-label text-label-lg text-on-surface-muted">{t("yleiskuva.varaukset")}</span>
                    <span className="font-display text-display-sm text-on-surface">{usage.varauksia}</span>
                </Card>
                <Card>
                    <span className="font-label text-label-lg text-on-surface-muted">{t("yleiskuva.perutut")}</span>
                    <ul className="flex flex-col gap-gutter-xs font-body text-body-md text-on-surface">
                        {cancelled.map(([reason, count]) => (
                            <li key={reason}>
                                {tOr(`perumisenSyy.${reason}`, reason)}: {count}
                            </li>
                        ))}
                    </ul>
                </Card>
                <Card>
                    <span className="font-label text-label-lg text-on-surface-muted">{t("yleiskuva.tapahtumat")}</span>
                    <span className="font-display text-display-sm text-on-surface">{formatMinutes(Number(usage.tapahtumat))}</span>
                </Card>
            </div>
            <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                <Card>
                    <SectionTitle>{t("yleiskuva.pisteittain")}</SectionTitle>
                    <ul className="flex flex-col gap-gutter-sm">
                        {usage.pisteet.map((station) => (
                            <UsageBar
                                key={station.pelipiste}
                                label={station.pelipiste}
                                value={station.kayttoaste}
                                text={percent(station.kayttoaste)}
                            />
                        ))}
                    </ul>
                </Card>
                <Card>
                    <SectionTitle>{t("yleiskuva.paivittain")}</SectionTitle>
                    <ul className="flex flex-col gap-gutter-sm">
                        {usage.paivat.map((day) => (
                            <UsageBar key={day.paiva} label={shortDay(day.paiva)} value={day.kayttoaste} text={percent(day.kayttoaste)} />
                        ))}
                    </ul>
                </Card>
            </div>
        </>
    );
}

function UsageBar({ label, value, text }: { label: string; value: number | string | null; text: string }) {
    const width = value == null ? 0 : Math.min(100, Math.max(0, Number(value)));
    return (
        <li className="grid grid-cols-[6rem_1fr_5rem] items-center gap-gutter-sm">
            <span className="font-label text-label-lg text-on-surface">{label}</span>
            <span className="h-3 overflow-hidden rounded-full bg-surface-container" aria-hidden="true">
                <span className="block h-full rounded-full bg-primary" style={{ width: `${width}%` }} />
            </span>
            <span className="text-right font-mono text-mono-md text-on-surface">{text}</span>
        </li>
    );
}

/** Ilmoitusjonon tila ja uudelleenlähetys (spec 011, ADR 0007). */
function Notifications() {
    const { t } = useI18n();
    const api = useApi();
    const counts = useLoad(async (client) => {
        const [pending, failed] = await Promise.all([
            client.get<ApiPage<Schemas["NotificationResponse"]>>("/api/v1/ilmoitukset?tila=odottaa&sivu=1&koko=1"),
            client.get<ApiPage<Schemas["NotificationResponse"]>>("/api/v1/ilmoitukset?tila=epaonnistunut&sivu=1&koko=1"),
        ]);
        return { pending: Number(pending.yhteensa), failed: Number(failed.yhteensa) };
    }, []);
    const submit = useSubmit();
    const [result, setResult] = useState<Schemas["NotificationsSentResponse"] | null>(null);

    const resend = async () => {
        const sent = await submit.run(() => api.send<Schemas["NotificationsSentResponse"]>("POST", "/api/v1/ilmoitukset/laheta"));
        if (sent) {
            setResult(sent);
            counts.reload();
        }
    };

    return (
        <Card>
            <div className="flex flex-col gap-gutter-sm sm:flex-row sm:items-center sm:justify-between">
                <p className="font-title text-title-md text-on-surface">
                    {counts.data
                        ? t("yleiskuva.ilmoitukset", { odottaa: counts.data.pending, epaonnistui: counts.data.failed })
                        : t("yleinen.ladataan")}
                </p>
                <Button variant="secondary" icon="send" onClick={resend} disabled={submit.pending}>
                    {t("yleiskuva.lahetaUudelleen")}
                </Button>
            </div>
            {counts.error && <ErrorMessage error={counts.error} onRetry={counts.reload} />}
            {submit.error !== null && <ErrorMessage error={submit.error} />}
            {result && (
                <Notice>
                    {t("yleiskuva.lahetetty", { lahetetty: Number(result.lahetetty), epaonnistui: Number(result.epaonnistui) })}
                </Notice>
            )}
        </Card>
    );
}

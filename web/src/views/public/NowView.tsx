import { useEffect, useState } from "react";
import { Link } from "react-router";
import type { Page as ApiPage, Schemas } from "../../api/client";
import { useLoad } from "../../api/useLoad";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { StationCard, stationState } from "../../components/StationCard";
import { useI18n } from "../../i18n";
import { today } from "../../i18n/format";

type StationNow = Schemas["StationNowResponse"];
type Platform = "all" | "pc" | "ps5" | "switch";

/** Tila päivitetään minuutin välein, jotta näkymä pysyy ajan tasalla pelihuoneen näytöllä. */
const refreshMs = 60_000;

/**
 * Vapaana nyt (spec 010 kriteerit 10, 11, 18): pisteet ja niiden tila, käynnissä oleva tapahtuma sekä uusimmat tiedotteet ja tulevat tapahtumat.
 */
export function NowView() {
    const { t } = useI18n();
    const now = useLoad((api) => api.get<StationNow[]>("/api/v1/saatavuus/nyt"), []);
    const [platform, setPlatform] = useState<Platform>("all");
    const { reload } = now;

    useEffect(() => {
        const timer = window.setInterval(reload, refreshMs);
        return () => window.clearInterval(timer);
    }, [reload]);

    const stations = now.data ?? [];
    const free = stations.filter((station) => stationState(station) === "free").length;
    const event = stations.find((station) => station.tapahtuma);
    const visible = platform === "all" ? stations : stations.filter((station) => station.alusta === platform);

    return (
        <Page title={t("nyt.otsikko")} subtitle={now.data ? t("nyt.vapaanaMaara", { vapaat: free, kaikki: stations.length }) : undefined}>
            {now.error && <ErrorMessage error={now.error} onRetry={now.reload} />}
            {!now.data && !now.error && <Loading />}
            {event?.tapahtuma && <EventBanner name={event.tapahtuma} until={event.varattuAsti} />}
            {now.data && (
                <>
                    <PlatformFilter stations={stations} value={platform} onChange={setPlatform} />
                    <div className="grid grid-cols-1 gap-gutter-md sm:grid-cols-2 xl:grid-cols-4">
                        {visible.map((station) => (
                            <StationCard key={station.pelipiste} station={station} />
                        ))}
                    </div>
                </>
            )}
            <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                <LatestNews />
                <UpcomingEvents />
            </div>
        </Page>
    );
}

function EventBanner({ name, until }: { name: string; until: string | null }) {
    const { t, time } = useI18n();
    return (
        <div
            role="status"
            className="flex items-center gap-gutter-sm rounded-md bg-tertiary-container p-gutter-md text-on-tertiary-container"
        >
            <Icon name="emoji_events" filled />
            <p className="font-title text-title-md">
                {until
                    ? t("nyt.tapahtumaKaynnissa", { nimi: name, aika: time(until) })
                    : t("nyt.tapahtumaKaynnissaIlmanLoppua", { nimi: name })}
            </p>
        </div>
    );
}

function PlatformFilter({ stations, value, onChange }: { stations: StationNow[]; value: Platform; onChange(next: Platform): void }) {
    const { t } = useI18n();
    const options: Platform[] = ["all", "pc", "ps5", "switch"];
    return (
        <div role="group" aria-label={t("nyt.suodata")} className="flex flex-wrap gap-gutter-sm">
            {options.map((option) => {
                const count = option === "all" ? stations.length : stations.filter((station) => station.alusta === option).length;
                if (option !== "all" && count === 0) return null;
                return (
                    <button
                        key={option}
                        type="button"
                        aria-pressed={value === option}
                        onClick={() => onChange(option)}
                        className={`min-h-[44px] rounded-full border px-gutter-md font-label text-label-lg ${value === option ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface hover:bg-surface-low"}`}
                    >
                        {option === "all" ? t("nyt.kaikki") : t(`alusta.${option}`)} ({count})
                    </button>
                );
            })}
        </div>
    );
}

function LatestNews() {
    const { t, date } = useI18n();
    const news = useLoad((api) => api.get<ApiPage<Schemas["NewsDto"]>>("/api/v1/tiedotteet?sivu=1&koko=3"), []);
    return (
        <Card>
            <header className="flex items-center justify-between gap-gutter-sm">
                <SectionTitle>{t("nyt.tiedotteet")}</SectionTitle>
                <Link to="/tiedotteet" className="font-label text-label-lg text-on-surface underline">
                    {t("yleinen.naytaKaikki")}
                </Link>
            </header>
            {news.error && <ErrorMessage error={news.error} onRetry={news.reload} />}
            {news.data?.kohteet.length === 0 && <p className="text-on-surface-muted">{t("tiedotteet.eiTiedotteita")}</p>}
            <ul className="flex flex-col gap-gutter-md">
                {news.data?.kohteet.map((item) => (
                    <li key={item.id} className="flex flex-col gap-gutter-xs">
                        <div className="flex items-baseline justify-between gap-gutter-sm">
                            <h3 className="font-title text-title-md text-on-surface">{item.otsikko}</h3>
                            {item.julkaistu && (
                                <span className="shrink-0 font-label text-label-sm text-on-surface-muted">{date(item.julkaistu)}</span>
                            )}
                        </div>
                        <PlainText text={item.teksti ?? ""} className="line-clamp-3 text-on-surface-muted" />
                    </li>
                ))}
            </ul>
        </Card>
    );
}

function UpcomingEvents() {
    const { t, date, span } = useI18n();
    const events = useLoad(
        (api) => api.get<ApiPage<Schemas["RoomEventResponse"]>>(`/api/v1/tapahtumat?alkaen=${today()}&sivu=1&koko=3`),
        [],
    );
    return (
        <Card>
            <header className="flex items-center justify-between gap-gutter-sm">
                <SectionTitle>{t("nyt.tapahtumat")}</SectionTitle>
                <Link to="/tapahtumat" className="font-label text-label-lg text-on-surface underline">
                    {t("yleinen.naytaKaikki")}
                </Link>
            </header>
            {events.error && <ErrorMessage error={events.error} onRetry={events.reload} />}
            {events.data?.kohteet.length === 0 && <p className="text-on-surface-muted">{t("tapahtumat.eiTapahtumia")}</p>}
            <ul className="flex flex-col gap-gutter-md">
                {events.data?.kohteet.map((item) => (
                    <li key={item.id} className="flex flex-col gap-gutter-xs">
                        <h3 className="font-title text-title-md text-on-surface">{item.nimi}</h3>
                        <p className="font-body text-body-md text-on-surface">
                            {date(item.alku)} · {span(item.alku, item.loppu)}
                        </p>
                    </li>
                ))}
            </ul>
        </Card>
    );
}

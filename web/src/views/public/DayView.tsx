import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams, useSearchParams } from "react-router";
import type { Schemas } from "../../api/client";
import { useSession } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { DayTimeline } from "../../components/DayTimeline";
import { toggleSlot, type Selection } from "../../components/daySlots";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { SelectionPanel } from "../../components/SelectionPanel";
import { useMediaQuery } from "../../components/useMediaQuery";
import { useI18n } from "../../i18n";
import { addDays, today, weekdayIndex } from "../../i18n/format";

type Day = Schemas["DayAvailabilityResponse"];
type Booking = Schemas["BookingResponse"];

const dayPattern = /^\d{4}-\d{2}-\d{2}$/;
/** Ruudukko kaikille pisteille mahtuu tablettiin; kapeammalla piste kerrallaan (kriteeri 49). */
const gridQuery = "(min-width: 768px)";

/**
 * Päivänäkymä (spec 010 kriteerit 12, 24–26, 47–49): viikon päivän valinta, tuntiruudukko ja kirjautuneelle napautettavat tuntilohkot.
 * Valinta varataan paneelista; varaus näkyy ruudukossa ja omissa varauksissa. Admin avaa kenen tahansa varauksen (kriteeri 42).
 */
export function DayView() {
    const { t, span } = useI18n();
    const { account } = useSession();
    const navigate = useNavigate();
    const params = useParams();
    const [search, setSearch] = useSearchParams();
    const wide = useMediaQuery(gridQuery);
    const day = params.paiva && dayPattern.test(params.paiva) ? params.paiva : today();
    const data = useLoad((api) => api.get<Day>(`/api/v1/saatavuus?paiva=${day}`), [day]);
    const settings = useLoad((api) => api.get<Schemas["SettingsResponse"]>("/api/v1/asetukset"), []);
    // Aikayksikkö on vain ±-painikkeiden askel; ennen asetuksia painikkeet ovat pois käytöstä (ADR 0010, kielto 9).
    const unitValue = Number(settings.data?.varausasetukset.aikayksikko);
    const unit = unitValue > 0 ? unitValue : null;
    const [selection, setSelection] = useState<Selection | null>(null);
    const [mode, setMode] = useState("");
    const [booked, setBooked] = useState<Booking | null>(null);
    const [usedRound, setUsedRound] = useState(0);
    const station = search.get("piste") ?? data.data?.pelipisteet[0]?.pelipiste ?? "";

    useEffect(() => {
        setSelection(null);
        setBooked(null);
    }, [day]);

    // Paneeli on kiinnitetty näkymän alareunaan; valittu tunti vieritetään sen yläpuolelle, jotta paneeli ei peitä sitä.
    // Sivun lopussa paneeli on ruudukon alla, joten alimmatkin rivit ovat napautettavissa.
    const panelRef = useRef<HTMLElement>(null);
    useEffect(() => {
        if (!selection) return;
        const frame = window.requestAnimationFrame(() => {
            const panel = panelRef.current?.getBoundingClientRect();
            const cells = document.querySelectorAll<HTMLElement>('[data-slot][aria-pressed="true"]');
            const last = cells[cells.length - 1]?.getBoundingClientRect();
            if (!panel || !last || panel.height === 0) return;
            const hidden = last.bottom - panel.top + 8;
            if (hidden > 0) window.scrollBy({ top: hidden, behavior: "smooth" });
        });
        return () => window.cancelAnimationFrame(frame);
    }, [selection]);

    const go = (next: string) => navigate(`/paiva/${next}${search.toString() ? `?${search.toString()}` : ""}`);
    const chooseStation = (code: string) => {
        setSearch({ piste: code }, { replace: true });
        if (selection && selection.station !== code) setSelection(null);
    };

    const open = data.data?.aukeaa && data.data.sulkeutuu ? span(data.data.aukeaa, data.data.sulkeutuu) : null;
    // Aikaisin valittava hetki tulee rajapinnasta eikä selaimen kellosta (ADR 0010).
    const earliest = data.data ? Date.parse(data.data.aikaisinAlku) : 0;
    const platform = data.data?.pelipisteet.find((item) => item.pelipiste === selection?.station)?.alusta ?? "";

    const onBooked = (booking: Booking) => {
        setBooked(booking);
        setSelection(null);
        setMode("");
        setUsedRound((round) => round + 1);
        data.reload();
    };

    return (
        <Page title={t("paiva.otsikko")} subtitle={data.data ? (open ? t("paiva.auki", { aika: open }) : t("paiva.suljettu")) : undefined}>
            <WeekStrip day={day} onSelect={go} />
            {booked && (
                <p
                    role="status"
                    className="flex flex-wrap items-center gap-gutter-sm rounded-md bg-free-container p-gutter-md font-body text-body-md text-on-free-container"
                >
                    <Icon name="event_available" />
                    {t("paiva.varattu", { piste: booked.pelipiste, aika: span(booked.alku, booked.loppu) })}
                    <Link to="/omat" className="font-label text-label-lg underline">
                        {t("omat.otsikko")}
                    </Link>
                </p>
            )}
            {data.error && <ErrorMessage error={data.error} onRetry={data.reload} />}
            {data.loading && !data.data && <Loading />}
            {data.data && (
                <>
                    {!open && (
                        <Card>
                            <p className="flex items-center gap-gutter-sm font-title text-title-md text-on-surface">
                                <Icon name="event_busy" />
                                {t("paiva.suljettu")}
                            </p>
                        </Card>
                    )}
                    {data.data.tapahtumat.length > 0 && (
                        <Card>
                            <SectionTitle>{t("paiva.tapahtumat")}</SectionTitle>
                            <ul className="flex flex-col gap-gutter-sm">
                                {data.data.tapahtumat.map((event) => (
                                    <li key={event.id} className="flex flex-col gap-gutter-xs">
                                        <span className="font-title text-title-md text-on-surface">
                                            {span(event.alku, event.loppu)} · {event.nimi}
                                        </span>
                                        {event.kuvaus && <PlainText text={event.kuvaus} className="text-on-surface-muted" />}
                                    </li>
                                ))}
                            </ul>
                        </Card>
                    )}
                    {open && (
                        <>
                            <Legend />
                            {account ? (
                                <p className="font-body text-body-md text-on-surface-muted">{t("paiva.ohje")}</p>
                            ) : (
                                <p className="font-body text-body-md text-on-surface-muted">
                                    <Link to={`/kirjaudu?paluu=${encodeURIComponent(`/paiva/${day}`)}`} className="underline">
                                        {t("nyt.kirjauduVarataksesi")}
                                    </Link>
                                </p>
                            )}
                            <DayTimeline
                                day={data.data}
                                wide={wide}
                                station={station}
                                onStationChange={chooseStation}
                                selection={selection}
                                notBefore={earliest}
                                onToggle={
                                    account
                                        ? (code, slot, blocks) => {
                                              setBooked(null);
                                              setSelection((current) => toggleSlot(current, code, slot, blocks, earliest));
                                          }
                                        : undefined
                                }
                            />
                            {account && selection && (
                                <SelectionPanel
                                    selection={selection}
                                    day={day}
                                    platform={platform}
                                    mode={mode}
                                    unitMinutes={unit}
                                    usedRound={usedRound}
                                    onChange={setSelection}
                                    onModeChange={setMode}
                                    onClear={() => setSelection(null)}
                                    onBooked={onBooked}
                                    panelRef={panelRef}
                                />
                            )}
                        </>
                    )}
                </>
            )}
        </Page>
    );
}

/** Viikon päivät napautettavina; edellinen ja seuraava viikko painikkeilla (kriteeri 12). Ei päivämäärävalitsinta. */
function WeekStrip({ day, onSelect }: { day: string; onSelect(day: string): void }) {
    const { t, day: formatDay, shortDay } = useI18n();
    const monday = addDays(day, -weekdayIndex(day));
    const days = Array.from({ length: 7 }, (_, index) => addDays(monday, index));
    const current = today();

    return (
        <nav aria-label={t("paiva.viikko")} className="flex items-center gap-gutter-xs">
            <Button
                variant="ghost"
                icon="chevron_left"
                onClick={() => onSelect(addDays(day, -7))}
                aria-label={t("paiva.edellinenViikko")}
                className="shrink-0 px-gutter-xs"
            >
                <span className="sr-only">{t("paiva.edellinenViikko")}</span>
            </Button>
            <ul className="grid min-w-0 flex-1 grid-cols-7 gap-gutter-xs">
                {days.map((item) => (
                    <li key={item}>
                        <button
                            type="button"
                            aria-pressed={item === day}
                            aria-label={formatDay(item)}
                            aria-current={item === current ? "date" : undefined}
                            onClick={() => onSelect(item)}
                            className={`flex min-h-14 w-full flex-col items-center justify-center rounded-base border font-label ${item === day ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface hover:bg-surface-low"}`}
                        >
                            <span className={`text-label-sm ${item === current ? "underline" : ""}`}>{formatDay(item).split(" ")[0]}</span>
                            {/* Kapealla näytöllä pelkkä päivän numero, jotta seitsemän päivää mahtuu riville (kriteeri 4). */}
                            <span className="text-label-lg sm:hidden">{Number(item.slice(8))}</span>
                            <span className="hidden text-label-lg sm:inline">{shortDay(item)}</span>
                        </button>
                    </li>
                ))}
            </ul>
            <Button
                variant="ghost"
                icon="chevron_right"
                onClick={() => onSelect(addDays(day, 7))}
                aria-label={t("paiva.seuraavaViikko")}
                className="shrink-0 px-gutter-xs"
            >
                <span className="sr-only">{t("paiva.seuraavaViikko")}</span>
            </Button>
        </nav>
    );
}

function Legend() {
    const { t } = useI18n();
    const items = [
        { label: t("tila.free"), className: "bg-free-container text-on-free-container" },
        { label: t("tila.busy"), className: "bg-busy-container text-on-busy-container" },
        { label: t("paiva.tapahtuma"), className: "bg-secondary-container text-on-secondary-container" },
        { label: t("tila.maintenance"), className: "bg-maintenance-container text-on-maintenance-container" },
        { label: t("paiva.valittuLyhyt"), className: "border-2 border-primary text-on-surface" },
    ];
    return (
        <ul aria-label={t("paiva.selite")} className="flex flex-wrap gap-gutter-sm">
            {items.map((item) => (
                <li key={item.label} className={`rounded-full px-gutter-sm py-gutter-xs font-label text-label-sm ${item.className}`}>
                    {item.label}
                </li>
            ))}
        </ul>
    );
}

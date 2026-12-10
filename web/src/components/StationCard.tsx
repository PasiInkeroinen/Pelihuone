import { Link } from "react-router";
import type { Schemas } from "../api/client";
import { useSession } from "../api/session";
import { useI18n } from "../i18n";
import { today } from "../i18n/format";
import { Icon } from "./Icon";
import type { IconName } from "./iconNames";
import { StatusChip, type StationState } from "./StatusChip";

type StationNow = Schemas["StationNowResponse"];

/** Alustan ikoni. */
export function platformIcon(platform: string): IconName {
    return platform === "ps5" ? "sports_esports" : platform === "switch" ? "videogame_asset" : "desktop_windows";
}

/** Pisteen tila nyt näkymää varten. */
export function stationState(station: StationNow): StationState {
    if (station.tila === "huollossa") return "maintenance";
    if (station.vapaa) return "free";
    return station.varattuAsti ? "busy" : "closed";
}

/**
 * Pelipisteen kortti vapaana nyt -näkymässä (kriteeri 10). Nimi näkyy vain kirjautuneelle, koska vierailija ei saa sitä rajapinnasta (sääntö 25).
 * Vapaan pisteen kohdalla vierailijalle "Kirjaudu varataksesi", kirjautuneelle "Varaa" (kriteeri 18).
 */
export function StationCard({ station }: { station: StationNow }) {
    const { t, time } = useI18n();
    const { account } = useSession();
    const state = stationState(station);
    // Varaaminen tehdään päivän tuntiruudukossa, jossa piste on valmiiksi valittuna (kriteerit 24 ja 49).
    const dayPath = `/paiva/${today()}?piste=${encodeURIComponent(station.pelipiste)}`;

    let detail: string;
    if (state === "maintenance") detail = t("nyt.huollossa");
    else if (state === "free") detail = station.vapaaAsti ? t("nyt.vapaaAsti", { aika: time(station.vapaaAsti) }) : t("nyt.vapaa");
    else if (state === "busy") detail = t("nyt.varattuAsti", { aika: time(station.varattuAsti!) });
    else detail = t("nyt.suljettu");

    return (
        <article className="flex flex-col justify-between gap-gutter-md rounded-md border border-outline-variant bg-surface-lowest p-gutter-md">
            <div className="flex flex-col gap-gutter-sm">
                <header className="flex items-start justify-between gap-gutter-sm">
                    <div className="flex items-center gap-gutter-sm">
                        <span className="inline-flex h-10 w-10 items-center justify-center rounded-base bg-surface-container text-primary">
                            <Icon name={platformIcon(station.alusta)} />
                        </span>
                        <h2 className="font-title text-title-md text-on-surface">{station.pelipiste}</h2>
                    </div>
                    <StatusChip state={state} />
                </header>
                <p className="font-body text-body-md text-on-surface">{detail}</p>
                {station.tapahtuma && <p className="font-body text-body-md text-on-surface-muted">{station.tapahtuma}</p>}
                {station.nayttonimi && <p className="font-body text-body-md text-on-surface-muted">{station.nayttonimi}</p>}
            </div>
            {state === "free" && (
                <footer>
                    {account ? (
                        <Link
                            to={dayPath}
                            className="inline-flex min-h-11 w-full items-center justify-center rounded-base bg-primary px-gutter-md font-label text-label-lg text-on-primary"
                        >
                            {t("nyt.varaa")}
                        </Link>
                    ) : (
                        <Link
                            to={`/kirjaudu?paluu=${encodeURIComponent(dayPath)}`}
                            className="inline-flex min-h-11 w-full items-center justify-center rounded-base bg-primary px-gutter-md font-label text-label-lg text-on-primary"
                        >
                            {t("nyt.kirjauduVarataksesi")}
                        </Link>
                    )}
                </footer>
            )}
        </article>
    );
}

import type { Schemas } from "../../api/client";
import { useLoad } from "../../api/useLoad";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { platformIcon } from "../../components/StationCard";
import { useI18n } from "../../i18n";

type Installation = Schemas["InstallationDto"];

/** Asennuksen kuvaus: alusta, palvelu ja oma tili tai koulun tili (spec 010 kriteeri 15). */
export function useInstallationText(): (installation: Installation) => string {
    const { t, tOr } = useI18n();
    return (installation) =>
        [
            tOr(`alusta.${installation.alusta ?? ""}`, installation.alusta ?? ""),
            installation.palvelu,
            installation.omaTili ? t("pelit.omaTili") : t("pelit.koulunTili"),
        ]
            .filter((part) => part)
            .join(" · ");
}

/** Pelit asennuksineen (spec 010 kriteeri 15). */
export function GamesView() {
    const { t } = useI18n();
    const games = useLoad((api) => api.get<Schemas["GameDto"][]>("/api/v1/pelit"), []);
    const installationText = useInstallationText();

    return (
        <Page title={t("pelit.otsikko")} subtitle={t("pelit.alaotsikko")}>
            {games.error && <ErrorMessage error={games.error} onRetry={games.reload} />}
            {!games.data && !games.error && <Loading />}
            {games.data?.length === 0 && <p className="text-on-surface-muted">{t("pelit.eiPeleja")}</p>}
            <ul className="grid grid-cols-1 gap-gutter-md md:grid-cols-2">
                {games.data?.map((game) => (
                    <li
                        key={game.id}
                        className="flex flex-col gap-gutter-sm rounded-md border border-outline-variant bg-surface-lowest p-gutter-md"
                    >
                        <h2 className="font-title text-title-md text-on-surface">{game.nimi}</h2>
                        {game.kuvaus && <PlainText text={game.kuvaus} className="text-on-surface-muted" />}
                        <ul className="flex flex-col gap-gutter-xs">
                            {(game.asennukset ?? []).map((installation, index) => (
                                <li key={index} className="flex items-center gap-gutter-sm font-body text-body-md text-on-surface">
                                    <Icon name={platformIcon(installation.alusta ?? "")} className="text-primary" />
                                    {installationText(installation)}
                                </li>
                            ))}
                        </ul>
                    </li>
                ))}
            </ul>
        </Page>
    );
}

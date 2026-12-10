import type { Schemas } from "../../api/client";
import { useLoad } from "../../api/useLoad";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { useI18n } from "../../i18n";

/** Tietoa tilasta (spec 010 kriteeri 14): säännöt, sijainti, kuvat ja Discord-linkki uuteen välilehteen. */
export function RoomInfoView() {
    const { t } = useI18n();
    const guidelines = useLoad((api) => api.get<Schemas["GuidelinesDto"]>("/api/v1/saannot"), []);
    const images = useLoad((api) => api.get<Schemas["ImageResponse"][]>("/api/v1/kuvat?laji=tila"), []);
    const rules = guidelines.data;
    // Sääntöjä ei vielä ole julkaistu: näkymä näyttää muun sisällön ilman virhettä.
    const missing = guidelines.error?.syy === "ei-loydy";

    return (
        <Page title={t("tilasta.otsikko")}>
            {images.data && images.data.length > 0 && (
                <ul className="grid grid-cols-1 gap-gutter-md sm:grid-cols-2">
                    {images.data.map((image) => (
                        <li key={image.id} className="overflow-hidden rounded-md border border-outline-variant bg-surface-lowest">
                            <figure>
                                <img
                                    src={image.osoite}
                                    alt={image.kuvateksti}
                                    className="aspect-video w-full object-cover"
                                    loading="lazy"
                                />
                                {image.kuvateksti && (
                                    <figcaption className="p-gutter-sm font-label text-label-lg text-on-surface">
                                        {image.kuvateksti}
                                    </figcaption>
                                )}
                            </figure>
                        </li>
                    ))}
                </ul>
            )}
            {images.error && <ErrorMessage error={images.error} onRetry={images.reload} />}
            {guidelines.error && !missing && <ErrorMessage error={guidelines.error} onRetry={guidelines.reload} />}
            {guidelines.loading && !rules && <Loading />}
            {rules && (
                <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                    <Card>
                        <SectionTitle>{t("tilasta.sijainti")}</SectionTitle>
                        {rules.sijainti ? (
                            <PlainText text={rules.sijainti} className="text-on-surface" />
                        ) : (
                            <p className="text-on-surface-muted">{t("tilasta.eiSijaintia")}</p>
                        )}
                        {rules.discord && (
                            <a
                                href={rules.discord}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="inline-flex min-h-11 w-fit items-center gap-gutter-sm rounded-base bg-primary px-gutter-md font-label text-label-lg text-on-primary"
                            >
                                <Icon name="forum" />
                                {t("tilasta.discord")}
                            </a>
                        )}
                    </Card>
                    <Card>
                        <SectionTitle>{t("tilasta.saannot")}</SectionTitle>
                        <PlainText text={rules.teksti ?? ""} className="text-on-surface" />
                        {rules.versio != null && (
                            <p className="font-label text-label-sm text-on-surface-muted">
                                {t("tilasta.versio", { versio: String(rules.versio) })}
                            </p>
                        )}
                    </Card>
                </div>
            )}
            {missing && <p className="text-on-surface-muted">{t("tilasta.eiSaantoja")}</p>}
        </Page>
    );
}

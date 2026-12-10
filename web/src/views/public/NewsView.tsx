import type { Schemas } from "../../api/client";
import { usePaged } from "../../api/usePaged";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { useI18n } from "../../i18n";

/** Tiedotteet uusin ensin; "Näytä lisää" hakee seuraavan sivun (spec 010 kriteeri 16). Teksti näytetään tekstinä (kriteeri 44). */
export function NewsView() {
    const { t, date } = useI18n();
    const news = usePaged<Schemas["NewsDto"]>("/api/v1/tiedotteet", 10);

    return (
        <Page title={t("tiedotteet.otsikko")}>
            {news.error && <ErrorMessage error={news.error} onRetry={news.reload} />}
            {!news.loading && !news.error && news.items.length === 0 && (
                <p className="text-on-surface-muted">{t("tiedotteet.eiTiedotteita")}</p>
            )}
            <ul className="flex flex-col gap-gutter-md">
                {news.items.map((item) => (
                    <li key={item.id}>
                        <article className="flex flex-col gap-gutter-sm rounded-md border border-outline-variant bg-surface-lowest p-gutter-md">
                            <header className="flex flex-col gap-gutter-xs sm:flex-row sm:items-baseline sm:justify-between">
                                <h2 className="font-title text-title-md text-on-surface">{item.otsikko}</h2>
                                {item.julkaistu && (
                                    <span className="font-label text-label-sm text-on-surface-muted">{date(item.julkaistu)}</span>
                                )}
                            </header>
                            <PlainText text={item.teksti ?? ""} className="text-on-surface" />
                        </article>
                    </li>
                ))}
            </ul>
            {news.loading && <Loading />}
            {news.hasMore && !news.loading && (
                <Button variant="secondary" onClick={news.more} className="self-center">
                    {t("yleinen.naytaLisaa")}
                </Button>
            )}
        </Page>
    );
}

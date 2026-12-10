import type { Schemas } from "../../api/client";
import { usePaged } from "../../api/usePaged";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { useI18n } from "../../i18n";

/** Palaute (spec 010 kriteeri 41): vikailmoitukset ja pelitoiveet uusin ensin, rajapinnan järjestyksessä. */
export function FeedbackView() {
    const { t, date, time } = useI18n();
    const faults = usePaged<Schemas["FaultReportDto"]>("/api/v1/vikailmoitukset");
    const requests = usePaged<Schemas["GameRequestDto"]>("/api/v1/pelitoiveet");
    const when = (iso: string | null) => (iso ? `${date(iso)} ${time(iso)}` : "");

    return (
        <Page title={t("palaute.otsikko")}>
            <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                <Card>
                    <SectionTitle>{t("palaute.vikailmoitukset")}</SectionTitle>
                    {faults.error && <ErrorMessage error={faults.error} onRetry={faults.reload} />}
                    {!faults.loading && faults.items.length === 0 && <p className="text-on-surface-muted">{t("palaute.eiVikoja")}</p>}
                    <ul aria-label={t("palaute.vikailmoitukset")} className="flex flex-col divide-y divide-outline-variant">
                        {faults.items.map((item) => (
                            <li key={item.id} className="flex flex-col gap-gutter-xs py-gutter-sm">
                                <div className="flex flex-wrap items-baseline justify-between gap-gutter-sm">
                                    <span className="font-title text-title-md text-on-surface">{item.pelipiste}</span>
                                    <span className="font-label text-label-sm text-on-surface-muted">
                                        {when(item.luotu)}
                                        {item.ilmoittaja ? ` · ${item.ilmoittaja}` : ""}
                                    </span>
                                </div>
                                <PlainText text={item.kuvaus ?? ""} className="text-on-surface" />
                            </li>
                        ))}
                    </ul>
                    {faults.loading && <Loading />}
                    {faults.hasMore && !faults.loading && (
                        <Button variant="secondary" onClick={faults.more} className="self-center">
                            {t("yleinen.naytaLisaa")}
                        </Button>
                    )}
                </Card>
                <Card>
                    <SectionTitle>{t("palaute.pelitoiveet")}</SectionTitle>
                    {requests.error && <ErrorMessage error={requests.error} onRetry={requests.reload} />}
                    {!requests.loading && requests.items.length === 0 && <p className="text-on-surface-muted">{t("toiveet.eiToiveita")}</p>}
                    <ul aria-label={t("palaute.pelitoiveet")} className="flex flex-col divide-y divide-outline-variant">
                        {requests.items.map((item) => (
                            <li key={item.id} className="flex flex-col gap-gutter-xs py-gutter-sm">
                                <div className="flex flex-wrap items-baseline justify-between gap-gutter-sm">
                                    <span className="font-title text-title-md text-on-surface">{item.peli}</span>
                                    <span className="font-label text-label-sm text-on-surface-muted">
                                        {when(item.luotu)}
                                        {item.toivoja ? ` · ${item.toivoja}` : ""}
                                    </span>
                                </div>
                                {item.perustelu && <PlainText text={item.perustelu} className="text-on-surface" />}
                            </li>
                        ))}
                    </ul>
                    {requests.loading && <Loading />}
                    {requests.hasMore && !requests.loading && (
                        <Button variant="secondary" onClick={requests.more} className="self-center">
                            {t("yleinen.naytaLisaa")}
                        </Button>
                    )}
                </Card>
            </div>
        </Page>
    );
}

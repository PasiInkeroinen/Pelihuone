import type { Schemas } from "../../api/client";
import { usePaged } from "../../api/usePaged";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { useI18n } from "../../i18n";
import { today } from "../../i18n/format";

/** Tulevat tapahtumat listana alkuhetken mukaan (spec 010 kriteeri 17). */
export function EventsView() {
    const { t, date, span } = useI18n();
    const events = usePaged<Schemas["RoomEventResponse"]>(`/api/v1/tapahtumat?alkaen=${today()}`, 10);

    return (
        <Page title={t("tapahtumat.otsikko")} subtitle={t("tapahtumat.alaotsikko")}>
            {events.error && <ErrorMessage error={events.error} onRetry={events.reload} />}
            {!events.loading && !events.error && events.items.length === 0 && (
                <p className="text-on-surface-muted">{t("tapahtumat.eiTapahtumia")}</p>
            )}
            <ul className="flex flex-col gap-gutter-md">
                {events.items.map((event) => (
                    <li key={event.id}>
                        <article className="flex flex-col gap-gutter-sm rounded-md border border-outline-variant bg-surface-lowest p-gutter-md">
                            <h2 className="flex items-center gap-gutter-sm font-title text-title-md text-on-surface">
                                <Icon name="emoji_events" className="text-primary" />
                                {event.nimi}
                            </h2>
                            <p className="font-body text-body-md text-on-surface">
                                {date(event.alku)} · {span(event.alku, event.loppu)}
                            </p>
                            {event.kuvaus && <PlainText text={event.kuvaus} className="text-on-surface-muted" />}
                        </article>
                    </li>
                ))}
            </ul>
            {events.loading && <Loading />}
            {events.hasMore && !events.loading && (
                <Button variant="secondary" onClick={events.more} className="self-center">
                    {t("yleinen.naytaLisaa")}
                </Button>
            )}
        </Page>
    );
}

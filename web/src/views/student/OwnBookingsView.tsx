import { useEffect, useState } from "react";
import { Link, useLocation } from "react-router";
import type { Page as ApiPage, Schemas } from "../../api/client";
import { useLoad } from "../../api/useLoad";
import { BookingActions } from "../../components/BookingActions";
import { BookingSummary } from "../../components/BookingSummary";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { SectionTitle } from "../../components/SectionTitle";
import { useI18n } from "../../i18n";
import { formatMinutes, today } from "../../i18n/format";

type Booking = Schemas["BookingResponse"];

/**
 * Omat varaukset (spec 010 kriteerit 27–30): käynnissä olevat ja tulevat sekä päivän käytetty aika ja jäljellä oleva kiintiö.
 * Alkamattoman voi perua, siirtää ja pidentää; käynnissä olevan voi lopettaa etuajassa.
 */
export function OwnBookingsView() {
    const { t } = useI18n();
    const location = useLocation();
    const justBooked = (location.state as { varattu?: string } | null)?.varattu;
    const bookings = useLoad((api) => api.get<ApiPage<Booking>>("/api/v1/varaukset/omat?sivu=1&koko=100"), []);
    const used = useLoad((api) => api.get<Schemas["UsedTimeResponse"]>(`/api/v1/kaytetty-aika?paiva=${today()}`), []);
    // null, kunnes varaukset on kopioitu: muuten ensimmäinen piirto ehtisi näyttää "ei varauksia" ennen listaa.
    const [items, setItems] = useState<Booking[] | null>(null);
    const [notice, setNotice] = useState<string | null>(justBooked ? t("omat.varausTehty") : null);
    const reloadUsed = used.reload;

    useEffect(() => {
        if (bookings.data) setItems(bookings.data.kohteet.filter((booking) => booking.tila === "voimassa"));
    }, [bookings.data]);

    const replace = (next: Booking) => {
        setItems((current) =>
            (current ?? []).map((item) => (item.id === next.id ? next : item)).filter((item) => item.tila === "voimassa"),
        );
        setNotice(t("omat.paivitetty"));
        reloadUsed();
    };
    const remove = (id: string) => {
        setItems((current) => (current ?? []).filter((item) => item.id !== id));
        setNotice(t("omat.peruttu"));
        reloadUsed();
    };

    // Rajapinta palauttaa vain tulevat ja käynnissä olevat; alkanut on käynnissä tai juuri lopetettu, jolloin uusi loppu näkyy (kriteeri 30).
    // Ryhmittely on esitystä, joten se saa käyttää selaimen kelloa. Painikkeet tulevat rajapinnan kentästä `toiminnot` (ADR 0010).
    const now = Date.now();
    const running = (items ?? []).filter((booking) => Date.parse(booking.alku) <= now);
    const upcoming = (items ?? []).filter((booking) => Date.parse(booking.alku) > now);

    return (
        <Page
            title={t("omat.otsikko")}
            subtitle={
                used.data
                    ? t("omat.kaytetty", {
                          kaytetty: formatMinutes(Number(used.data.kaytetty)),
                          jaljella: formatMinutes(Number(used.data.jaljella)),
                          kiintio: formatMinutes(Number(used.data.kiintio)),
                      })
                    : undefined
            }
            actions={
                <Link
                    to="/varaa"
                    className="inline-flex min-h-11 items-center gap-gutter-sm rounded-base bg-primary px-gutter-md font-label text-label-lg text-on-primary"
                >
                    <Icon name="add" />
                    {t("omat.uusiVaraus")}
                </Link>
            }
        >
            {notice && <Notice>{notice}</Notice>}
            {bookings.error && <ErrorMessage error={bookings.error} onRetry={bookings.reload} />}
            {bookings.loading && !items && <Loading />}
            {items && (
                <>
                    <section className="flex flex-col gap-gutter-md">
                        <SectionTitle>{t("omat.kaynnissa")}</SectionTitle>
                        {running.length === 0 && <p className="text-on-surface-muted">{t("omat.eiKaynnissa")}</p>}
                        {running.map((booking) => (
                            <Card key={booking.id} as="article" className="border-primary">
                                <BookingSummary booking={booking} />
                                <BookingActions booking={booking} onChanged={replace} onRemoved={() => remove(booking.id)} />
                            </Card>
                        ))}
                    </section>
                    <section className="flex flex-col gap-gutter-md">
                        <SectionTitle>{t("omat.tulevat")}</SectionTitle>
                        {upcoming.length === 0 && <p className="text-on-surface-muted">{t("omat.eiTulevia")}</p>}
                        {upcoming.map((booking) => (
                            <Card key={booking.id} as="article">
                                <BookingSummary booking={booking} />
                                <BookingActions booking={booking} onChanged={replace} onRemoved={() => remove(booking.id)} />
                            </Card>
                        ))}
                    </section>
                </>
            )}
        </Page>
    );
}

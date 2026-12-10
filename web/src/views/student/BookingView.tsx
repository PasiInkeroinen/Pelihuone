import { useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import type { Schemas } from "../../api/client";
import { useLoad } from "../../api/useLoad";
import { BookingActions } from "../../components/BookingActions";
import { BookingSummary } from "../../components/BookingSummary";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { useI18n } from "../../i18n";
import { roomDay } from "../../i18n/format";

type Booking = Schemas["BookingResponse"];

/**
 * Yksi varaus: oma, tai adminille kenen tahansa (spec 010 kriteeri 42, spec 014). Avautuu päivänäkymän varatusta välistä.
 * Peru, siirrä ja lopeta kuten omissa varauksissa; oikeuden tarkistaa backend.
 */
export function BookingView() {
    const { t } = useI18n();
    const { id = "" } = useParams();
    const loaded = useLoad((api) => api.get<Booking>(`/api/v1/varaukset/${encodeURIComponent(id)}`), [id]);
    const [booking, setBooking] = useState<Booking | null>(null);
    const [notice, setNotice] = useState<string | null>(null);

    useEffect(() => {
        if (loaded.data) setBooking(loaded.data);
    }, [loaded.data]);

    const back = booking ? `/paiva/${roomDay(new Date(booking.alku))}` : "/paiva";

    return (
        <Page
            title={t("varaus.otsikko")}
            actions={
                <Link to={back} className="font-label text-label-lg text-on-surface underline">
                    {t("varaus.takaisinPaivaan")}
                </Link>
            }
        >
            {notice && <Notice>{notice}</Notice>}
            {loaded.error && <ErrorMessage error={loaded.error} onRetry={loaded.reload} />}
            {loaded.loading && !booking && <Loading />}
            {booking && (
                <Card as="article">
                    <BookingSummary booking={booking} showBooker />
                    <BookingActions
                        booking={booking}
                        onChanged={(next) => {
                            setBooking(next);
                            setNotice(t("omat.paivitetty"));
                        }}
                        onRemoved={() => {
                            setBooking({ ...booking, tila: "peruttu" });
                            setNotice(t("omat.peruttu"));
                        }}
                    />
                </Card>
            )}
        </Page>
    );
}

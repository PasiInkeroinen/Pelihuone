import type { Schemas } from "../api/client";
import { useI18n } from "../i18n";
import { formatMinutes } from "../i18n/format";
import { Icon } from "./Icon";
import { platformIcon } from "./StationCard";

type Booking = Schemas["BookingResponse"];

/** Varauksen tiedot: piste, päivä, aikaväli, kesto ja Switchin käyttötapa. Varaajasta näkyy vain näyttönimi (sääntö 25, kielto 8). */
export function BookingSummary({ booking, alusta, showBooker = false }: { booking: Booking; alusta?: string; showBooker?: boolean }) {
    const { t, tOr, date, span } = useI18n();
    const duration = Math.round((Date.parse(booking.loppu) - Date.parse(booking.alku)) / 60000);

    return (
        <div className="flex items-start gap-gutter-sm">
            <span className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-base bg-surface-container text-primary">
                <Icon name={platformIcon(alusta ?? (booking.kayttotapa ? "switch" : "pc"))} />
            </span>
            <div className="flex min-w-0 flex-col gap-gutter-xs">
                <h3 className="font-title text-title-md text-on-surface">
                    {booking.pelipiste}
                    {booking.kayttotapa ? ` · ${tOr(`kayttotapa.${booking.kayttotapa}`, booking.kayttotapa)}` : ""}
                </h3>
                <p className="font-body text-body-md text-on-surface">
                    {t("varaus.aika", {
                        paiva: date(booking.alku),
                        aika: span(booking.alku, booking.loppu),
                        kesto: formatMinutes(duration),
                    })}
                </p>
                {booking.lopetettu && (
                    <p className="font-body text-body-md text-on-surface-muted">
                        {t("varaus.lopetettu", { aika: span(booking.alku, booking.loppu) })}
                    </p>
                )}
                {booking.tila === "peruttu" && (
                    <p className="font-body text-body-md text-on-surface-muted">
                        {t("varaus.peruttu")}
                        {booking.perumisenSyy ? ` · ${tOr(`perumisenSyy.${booking.perumisenSyy}`, booking.perumisenSyy)}` : ""}
                    </p>
                )}
                {showBooker && booking.varaaja.nayttonimi && (
                    <p className="font-body text-body-md text-on-surface-muted">
                        {t("varaus.varaaja", { nimi: booking.varaaja.nayttonimi })}
                    </p>
                )}
            </div>
        </div>
    );
}

import type { Schemas } from "../api/client";
import { useI18n } from "../i18n";
import { roomInstant } from "../i18n/format";
import { ModeField } from "./ModeField";
import { SelectField } from "./SelectField";
import { TextField } from "./TextField";

type Station = Schemas["StationResponse"];

/** Varauslomakkeen arvot pelihuoneen paikallisessa ajassa. */
export interface BookingDraft {
    piste: string;
    paiva: string;
    alku: string;
    loppu: string;
    kayttotapa: string;
}

/** Onko piste Switch, jolle käyttötapa on pakollinen (spec 010 kriteeri 25, sääntö 17). */
export function isSwitch(stations: Station[], code: string): boolean {
    return stations.find((station) => station.tunnus === code)?.alusta === "switch";
}

/**
 * Varaa- ja siirrä-pyynnön runko: hetkillä on aikavyöhyke (rajapinta.md, Kentät; kriteeri 24). Käyttötapa vain Switchille.
 * @param draft Lomakkeen arvot.
 * @param stations Pelipisteet.
 */
export function bookingRequest(draft: BookingDraft, stations: Station[]): Schemas["BookStationRequest"] {
    return {
        pelipiste: draft.piste,
        alku: roomInstant(draft.paiva, draft.alku),
        loppu: roomInstant(draft.paiva, draft.loppu),
        kayttotapa: isSwitch(stations, draft.piste) ? draft.kayttotapa : null,
    };
}

/** Tyhjä pakollinen kenttä estää lähetyksen; muut säännöt tarkistaa backend (kielto 14). */
export function isDraftComplete(draft: BookingDraft, stations: Station[]): boolean {
    return (
        draft.piste !== "" &&
        draft.paiva !== "" &&
        draft.alku !== "" &&
        draft.loppu !== "" &&
        (!isSwitch(stations, draft.piste) || draft.kayttotapa !== "")
    );
}

/** Varauksen kentät: piste, päivä, alku, loppu ja Switchille käyttötapa (kriteerit 24, 25, 29). */
export function BookingFields({
    draft,
    stations,
    onChange,
}: {
    draft: BookingDraft;
    stations: Station[];
    onChange(next: BookingDraft): void;
}) {
    const { t, tOr } = useI18n();
    const set = (field: keyof BookingDraft) => (value: string) => onChange({ ...draft, [field]: value });

    return (
        <div className="flex flex-col gap-gutter-md">
            <SelectField label={t("varaa.pelipiste")} value={draft.piste} required onChange={(event) => set("piste")(event.target.value)}>
                <option value="">{t("varaa.valitsePiste")}</option>
                {stations.map((station) => (
                    <option key={station.tunnus} value={station.tunnus}>
                        {station.tunnus} · {tOr(`alusta.${station.alusta}`, station.alusta)}
                        {station.tila === "huollossa" ? ` · ${t("tila.maintenance")}` : ""}
                    </option>
                ))}
            </SelectField>
            <TextField
                label={t("varaa.paiva")}
                type="date"
                value={draft.paiva}
                required
                onChange={(event) => set("paiva")(event.target.value)}
            />
            <div className="grid grid-cols-2 gap-gutter-md">
                <TextField
                    label={t("varaa.alkaa")}
                    type="time"
                    value={draft.alku}
                    required
                    onChange={(event) => set("alku")(event.target.value)}
                />
                <TextField
                    label={t("varaa.paattyy")}
                    type="time"
                    value={draft.loppu}
                    required
                    onChange={(event) => set("loppu")(event.target.value)}
                />
            </div>
            {isSwitch(stations, draft.piste) && <ModeField value={draft.kayttotapa} onChange={set("kayttotapa")} />}
        </div>
    );
}

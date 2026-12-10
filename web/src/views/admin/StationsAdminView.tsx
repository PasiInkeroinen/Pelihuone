import { useState, type FormEvent } from "react";
import type { Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { RoomMap } from "../../components/RoomMap";
import { SectionTitle } from "../../components/SectionTitle";
import { SelectField } from "../../components/SelectField";
import { StatusChip } from "../../components/StatusChip";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";

type Station = Schemas["StationResponse"];
const platforms = ["pc", "ps5", "switch"] as const;

/**
 * Pelipisteiden hallinta (spec 010 kriteeri 37): lisäys, huoltoon ja käyttöön, sijoitus kartalle napauttamalla ruutua ja poisto vahvistuksen jälkeen.
 * 409 `pisteella-varauksia` näytetään.
 */
export function StationsAdminView() {
    const { t, tOr } = useI18n();
    const api = useApi();
    const stations = useLoad((client) => client.get<Station[]>("/api/v1/pelipisteet"), []);
    const floorPlan = useLoad((client) => client.get<Schemas["ImageResponse"][]>("/api/v1/kuvat?laji=pohjapiirros"), []);
    const [code, setCode] = useState("");
    const [platform, setPlatform] = useState<string>("pc");
    const [placing, setPlacing] = useState("");
    const [removing, setRemoving] = useState<Station | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const addSubmit = useSubmit();
    const actionSubmit = useSubmit();
    const list = stations.data ?? [];

    const done = (text: string) => {
        setNotice(text);
        stations.reload();
    };

    const add = async (event: FormEvent) => {
        event.preventDefault();
        if (code.trim() === "") return;
        const created = await addSubmit.run(() =>
            api.send<Station>("POST", "/api/v1/pelipisteet", { tunnus: code.trim(), alusta: platform }),
        );
        if (created) {
            setCode("");
            done(t("pisteet.lisatty", { piste: created.tunnus }));
        }
    };

    const setStatus = async (station: Station, status: "kaytossa" | "huollossa") => {
        const updated = await actionSubmit.run(() =>
            api.send<Station>("PATCH", `/api/v1/pelipisteet/${encodeURIComponent(station.tunnus)}/tila`, { tila: status }),
        );
        if (updated)
            done(
                status === "huollossa"
                    ? t("pisteet.huoltoon", { piste: station.tunnus })
                    : t("pisteet.kayttoon", { piste: station.tunnus }),
            );
    };

    const remove = async (station: Station) => {
        setRemoving(null);
        const ok = await actionSubmit.run(async () => {
            await api.send("DELETE", `/api/v1/pelipisteet/${encodeURIComponent(station.tunnus)}`);
            return true;
        });
        if (ok) done(t("pisteet.poistettu", { piste: station.tunnus }));
    };

    const place = async (x: number, y: number) => {
        if (placing === "") return;
        const moved = await actionSubmit.run(() =>
            api.send<Station>("PATCH", `/api/v1/pelipisteet/${encodeURIComponent(placing)}/sijainti`, { x, y }),
        );
        if (moved) done(t("pisteet.sijoitettu", { piste: placing, x, y }));
    };

    return (
        <Page title={t("pisteet.otsikko")}>
            {notice && <Notice>{notice}</Notice>}
            {actionSubmit.error !== null && <ErrorMessage error={actionSubmit.error} />}
            <Card>
                <SectionTitle>{t("pisteet.lisaa")}</SectionTitle>
                <form onSubmit={add} className="grid grid-cols-1 items-end gap-gutter-md sm:grid-cols-[1fr_1fr_auto]">
                    <TextField
                        label={t("pisteet.tunnus")}
                        value={code}
                        required
                        maxLength={20}
                        onChange={(event) => setCode(event.target.value)}
                    />
                    <SelectField label={t("pisteet.alusta")} value={platform} onChange={(event) => setPlatform(event.target.value)}>
                        {platforms.map((item) => (
                            <option key={item} value={item}>
                                {t(`alusta.${item}`)}
                            </option>
                        ))}
                    </SelectField>
                    <Button type="submit" icon="add" disabled={addSubmit.pending || code.trim() === ""}>
                        {t("pisteet.lisaaPainike")}
                    </Button>
                </form>
                {addSubmit.error !== null && <ErrorMessage error={addSubmit.error} />}
            </Card>
            {stations.error && <ErrorMessage error={stations.error} onRetry={stations.reload} />}
            {stations.loading && !stations.data && <Loading />}
            <Card>
                <SectionTitle>{t("pisteet.lista")}</SectionTitle>
                <ul className="flex flex-col divide-y divide-outline-variant">
                    {list.map((station) => (
                        <li
                            key={station.tunnus}
                            className="flex flex-col gap-gutter-sm py-gutter-sm sm:flex-row sm:items-center sm:justify-between"
                        >
                            <div className="flex flex-wrap items-center gap-gutter-sm">
                                <span className="font-title text-title-md text-on-surface">{station.tunnus}</span>
                                <span className="font-body text-body-md text-on-surface-muted">
                                    {tOr(`alusta.${station.alusta}`, station.alusta)}
                                </span>
                                <StatusChip
                                    state={station.tila === "huollossa" ? "maintenance" : "free"}
                                    label={station.tila === "huollossa" ? t("tila.maintenance") : t("pisteet.kaytossa")}
                                />
                            </div>
                            <div className="flex flex-wrap gap-gutter-sm">
                                {station.tila === "huollossa" ? (
                                    <Button
                                        variant="secondary"
                                        icon="check_circle"
                                        onClick={() => setStatus(station, "kaytossa")}
                                        aria-label={t("pisteet.kayttoonNimi", { piste: station.tunnus })}
                                    >
                                        {t("pisteet.kayttoonPainike")}
                                    </Button>
                                ) : (
                                    <Button
                                        variant="secondary"
                                        icon="build"
                                        onClick={() => setStatus(station, "huollossa")}
                                        aria-label={t("pisteet.huoltoonNimi", { piste: station.tunnus })}
                                    >
                                        {t("pisteet.huoltoonPainike")}
                                    </Button>
                                )}
                                <Button
                                    variant="danger"
                                    icon="delete"
                                    onClick={() => setRemoving(station)}
                                    aria-label={t("pisteet.poistaNimi", { piste: station.tunnus })}
                                >
                                    {t("yleinen.poista")}
                                </Button>
                            </div>
                        </li>
                    ))}
                </ul>
            </Card>
            <Card>
                <SectionTitle>{t("pisteet.kartta")}</SectionTitle>
                <p className="font-body text-body-md text-on-surface-muted">{t("pisteet.karttaOhje")}</p>
                <SelectField label={t("pisteet.sijoitettava")} value={placing} onChange={(event) => setPlacing(event.target.value)}>
                    <option value="">{t("varaa.valitsePiste")}</option>
                    {list.map((station) => (
                        <option key={station.tunnus} value={station.tunnus}>
                            {station.tunnus}
                        </option>
                    ))}
                </SelectField>
                <RoomMap
                    stations={list}
                    floorPlanUrl={floorPlan.data?.[0]?.osoite}
                    selected={placing || null}
                    onCellClick={placing ? place : undefined}
                />
            </Card>
            {removing && (
                <ConfirmDialog
                    text={t("pisteet.poistaVahvistus", { piste: removing.tunnus })}
                    confirmLabel={t("yleinen.poista")}
                    onConfirm={() => remove(removing)}
                    onCancel={() => setRemoving(null)}
                />
            )}
        </Page>
    );
}

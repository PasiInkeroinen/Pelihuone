import { useState, type FormEvent } from "react";
import type { Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { SelectField } from "../../components/SelectField";
import { TextArea } from "../../components/TextArea";
import { useI18n } from "../../i18n";

/** Vikailmoitus (spec 010 kriteeri 33): piste valitaan listasta, kuvaus kirjoitetaan, ja 201 näyttää kuittauksen. */
export function FaultReportView() {
    const { t } = useI18n();
    const api = useApi();
    const stations = useLoad((client) => client.get<Schemas["StationResponse"][]>("/api/v1/pelipisteet"), []);
    const [station, setStation] = useState("");
    const [description, setDescription] = useState("");
    const [sent, setSent] = useState(false);
    const submit = useSubmit();

    const send = async (event: FormEvent) => {
        event.preventDefault();
        if (station === "" || description.trim() === "") return;
        setSent(false);
        const created = await submit.run(() =>
            api.send<Schemas["FaultReportDto"]>("POST", "/api/v1/vikailmoitukset", { pelipiste: station, kuvaus: description.trim() }),
        );
        if (created) {
            setDescription("");
            setSent(true);
        }
    };

    return (
        <Page title={t("vika.otsikko")} subtitle={t("vika.ohje")}>
            <Card className="w-full max-w-xl">
                {stations.error && <ErrorMessage error={stations.error} onRetry={stations.reload} />}
                <form onSubmit={send} className="flex flex-col gap-gutter-md">
                    <SelectField label={t("vika.pelipiste")} value={station} required onChange={(event) => setStation(event.target.value)}>
                        <option value="">{t("varaa.valitsePiste")}</option>
                        {(stations.data ?? []).map((item) => (
                            <option key={item.tunnus} value={item.tunnus}>
                                {item.tunnus}
                            </option>
                        ))}
                    </SelectField>
                    <TextArea
                        label={t("vika.kuvaus")}
                        value={description}
                        required
                        maxLength={1000}
                        onChange={(event) => setDescription(event.target.value)}
                    />
                    {submit.error !== null && <ErrorMessage error={submit.error} />}
                    {sent && <Notice>{t("vika.kiitos")}</Notice>}
                    <Button
                        type="submit"
                        icon="send"
                        disabled={submit.pending || station === "" || description.trim() === ""}
                        className="self-start"
                    >
                        {t("vika.laheta")}
                    </Button>
                </form>
            </Card>
        </Page>
    );
}

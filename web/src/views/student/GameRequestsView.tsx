import { useState, type FormEvent } from "react";
import type { Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { usePaged } from "../../api/usePaged";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { TextArea } from "../../components/TextArea";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";

type GameRequest = Schemas["GameRequestDto"];

/** Pelitoiveet (spec 010 kriteeri 32): toive lähetetään, ja lista näyttää toiveet toivojan näyttönimellä. */
export function GameRequestsView() {
    const { t } = useI18n();
    const api = useApi();
    const requests = usePaged<GameRequest>("/api/v1/pelitoiveet");
    const [game, setGame] = useState("");
    const [reason, setReason] = useState("");
    const [sent, setSent] = useState(false);
    const submit = useSubmit();

    const send = async (event: FormEvent) => {
        event.preventDefault();
        if (game.trim() === "") return;
        const created = await submit.run(() =>
            api.send<GameRequest>("POST", "/api/v1/pelitoiveet", { peli: game.trim(), perustelu: reason.trim() }),
        );
        if (created) {
            setGame("");
            setReason("");
            setSent(true);
            requests.reload();
        }
    };

    return (
        <Page title={t("toiveet.otsikko")}>
            <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                <Card>
                    <SectionTitle>{t("toiveet.ehdota")}</SectionTitle>
                    <form onSubmit={send} className="flex flex-col gap-gutter-md">
                        <TextField
                            label={t("toiveet.peli")}
                            value={game}
                            required
                            maxLength={100}
                            onChange={(event) => setGame(event.target.value)}
                        />
                        <TextArea
                            label={t("toiveet.perustelu")}
                            value={reason}
                            maxLength={500}
                            onChange={(event) => setReason(event.target.value)}
                        />
                        {submit.error !== null && <ErrorMessage error={submit.error} />}
                        {sent && <Notice>{t("toiveet.kiitos")}</Notice>}
                        <Button type="submit" icon="send" disabled={submit.pending || game.trim() === ""} className="self-start">
                            {t("toiveet.laheta")}
                        </Button>
                    </form>
                </Card>
                <Card>
                    <SectionTitle>{t("toiveet.lista")}</SectionTitle>
                    {requests.error && <ErrorMessage error={requests.error} onRetry={requests.reload} />}
                    {!requests.loading && requests.items.length === 0 && <p className="text-on-surface-muted">{t("toiveet.eiToiveita")}</p>}
                    <ul className="flex flex-col divide-y divide-outline-variant">
                        {requests.items.map((item) => (
                            <li key={item.id} className="flex flex-col gap-gutter-xs py-gutter-sm">
                                <h3 className="font-title text-title-md text-on-surface">{item.peli}</h3>
                                {item.toivoja && (
                                    <p className="font-label text-label-sm text-on-surface-muted">
                                        {t("toiveet.toivoja", { nimi: item.toivoja })}
                                    </p>
                                )}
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

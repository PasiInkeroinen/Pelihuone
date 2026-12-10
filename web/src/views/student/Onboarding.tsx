import { useState, type FormEvent } from "react";
import { useNavigate, useSearchParams } from "react-router";
import type { Schemas } from "../../api/client";
import { type Account, useSession } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { CheckboxField } from "../../components/CheckboxField";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { safeReturnPath } from "../../components/navigation";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";

/**
 * Aloitus (sääntö 24, spec 010 kriteeri 22): näyttönimi asetetaan, säännöt luetaan ja hyväksytään ennen ensimmäistä varausta.
 * Kun säännöistä on julkaistu uusi versio, sama näkymä pyytää hyväksymään sen.
 */
export function Onboarding() {
    const { t } = useI18n();
    const { api, account, setAccount } = useSession();
    const navigate = useNavigate();
    const [params] = useSearchParams();
    const [name, setName] = useState(account?.nayttonimi ?? "");
    const [accepted, setAccepted] = useState(false);
    const submit = useSubmit();
    const current = account?.voimassaOlevaSaantoversio;
    const acceptedVersion = account?.hyvaksyttySaantoversio;
    const needsRules = current != null && (acceptedVersion == null || Number(acceptedVersion) < Number(current));
    const guidelines = useLoad(
        (client) => (needsRules ? client.get<Schemas["GuidelinesDto"]>("/api/v1/saannot") : Promise.resolve(null)),
        [needsRules],
    );

    const send = async (event: FormEvent) => {
        event.preventDefault();
        if (name.trim() === "" || (needsRules && !accepted)) return;
        const done = await submit.run(async () => {
            let next: Account | undefined = account ?? undefined;
            if (name.trim() !== account?.nayttonimi)
                next = await api.send<Account>("PUT", "/api/v1/oma/nayttonimi", { nayttonimi: name.trim() });
            if (needsRules) next = await api.send<Account>("POST", "/api/v1/oma/saannot-hyvaksytty");
            return next;
        });

        if (done) {
            setAccount(done);
            navigate(safeReturnPath(params.get("paluu")), { replace: true });
        }
    };

    return (
        <Page title={t("aloitus.otsikko")} subtitle={t("aloitus.ohje")}>
            <form onSubmit={send} className="flex flex-col gap-gutter-lg">
                <Card>
                    <TextField
                        label={t("aloitus.nayttonimi")}
                        hint={t("aloitus.nayttonimiOhje")}
                        value={name}
                        required
                        maxLength={40}
                        onChange={(event) => setName(event.target.value)}
                    />
                </Card>
                {needsRules && (
                    <Card>
                        <SectionTitle>{t("aloitus.saannot")}</SectionTitle>
                        {guidelines.error && <ErrorMessage error={guidelines.error} onRetry={guidelines.reload} />}
                        {guidelines.loading && <Loading />}
                        {guidelines.data && <PlainText text={guidelines.data.teksti ?? ""} className="text-on-surface" />}
                        <CheckboxField
                            label={t("aloitus.olenLukenut")}
                            checked={accepted}
                            required
                            onChange={(event) => setAccepted(event.target.checked)}
                        />
                    </Card>
                )}
                {submit.error !== null && <ErrorMessage error={submit.error} />}
                <Button
                    type="submit"
                    icon="check"
                    disabled={submit.pending || name.trim() === "" || (needsRules && !accepted)}
                    className="self-start"
                >
                    {needsRules ? t("aloitus.hyvaksyJaJatka") : t("aloitus.tallennaJaJatka")}
                </Button>
            </form>
        </Page>
    );
}

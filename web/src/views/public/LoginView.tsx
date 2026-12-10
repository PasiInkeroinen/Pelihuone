import { useState, type FormEvent } from "react";
import { useNavigate, useSearchParams } from "react-router";
import type { Schemas } from "../../api/client";
import { ApiError } from "../../api/client";
import { useSession } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Icon } from "../../components/Icon";
import { safeReturnPath } from "../../components/navigation";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";

/**
 * Kirjautuminen sähköpostikoodilla (spec 010 kriteerit 19–21, ADR 0003). Osoite näkyy vain omassa kentässään (kriteeri 43).
 * Onnistunut kirjautuminen palaa näkymään, josta käyttäjä tuli (kriteerit 9 ja 19).
 */
export function LoginView() {
    const { t } = useI18n();
    const { api, account, signIn } = useSession();
    const navigate = useNavigate();
    const [params] = useSearchParams();
    const returnTo = safeReturnPath(params.get("paluu"));
    const [email, setEmail] = useState("");
    const [code, setCode] = useState("");
    const [step, setStep] = useState<"email" | "code">("email");
    const [validMinutes, setValidMinutes] = useState<number | null>(null);
    const submit = useSubmit();

    const requestCode = async (event?: FormEvent) => {
        event?.preventDefault();
        if (email.trim() === "") return;
        const result = await submit.run(() =>
            api.send<Schemas["LoginCodeRequestedResponse"]>("POST", "/api/v1/kirjautuminen/koodi", { sahkoposti: email.trim() }),
        );
        if (result) {
            setValidMinutes(Number(result.voimassaMinuutteina));
            setCode("");
            setStep("code");
        }
    };

    const login = async (event: FormEvent) => {
        event.preventDefault();
        if (code.trim() === "") return;
        const result = await submit.run(async () => {
            const response = await api.send<Schemas["LoginResponse"]>("POST", "/api/v1/kirjautuminen", {
                sahkoposti: email.trim(),
                koodi: code.trim(),
            });
            await signIn(response.istunto);
            return response;
        });

        if (result) {
            navigate(returnTo, { replace: true });
        } else {
            // Väärä koodi tyhjentää kentän (kriteeri 21).
            setCode("");
        }
    };

    if (account && !submit.pending && step === "email") {
        return (
            <Page title={t("kirjaudu.otsikko")}>
                <Notice>{t("kirjaudu.joKirjautunut", { nimi: account.nayttonimi ?? "" })}</Notice>
            </Page>
        );
    }

    const failed = submit.error instanceof ApiError && submit.error.syy === "koodi-virheellinen";

    return (
        <Page title={t("kirjaudu.otsikko")}>
            <Card className="mx-auto w-full max-w-md">
                {step === "email" ? (
                    <form onSubmit={requestCode} className="flex flex-col gap-gutter-md" noValidate>
                        <p className="font-body text-body-md text-on-surface-muted">{t("kirjaudu.ohje")}</p>
                        <TextField
                            label={t("kirjaudu.sahkoposti")}
                            type="email"
                            autoComplete="email"
                            inputMode="email"
                            value={email}
                            required
                            onChange={(event) => setEmail(event.target.value)}
                        />
                        {submit.error !== null && <ErrorMessage error={submit.error} />}
                        <Button type="submit" icon="mail" disabled={submit.pending}>
                            {t("kirjaudu.lahetaKoodi")}
                        </Button>
                    </form>
                ) : (
                    <form onSubmit={login} className="flex flex-col gap-gutter-md" noValidate>
                        <p className="flex items-start gap-gutter-sm font-body text-body-md text-on-surface-muted">
                            <Icon name="mark_email_read" />
                            {validMinutes !== null ? t("kirjaudu.koodiLahetetty", { minuutit: validMinutes }) : t("kirjaudu.syotaKoodi")}
                        </p>
                        <TextField
                            label={t("kirjaudu.koodi")}
                            autoComplete="one-time-code"
                            inputMode="numeric"
                            value={code}
                            required
                            aria-invalid={failed}
                            onChange={(event) => setCode(event.target.value)}
                        />
                        {submit.error !== null && <ErrorMessage error={submit.error} />}
                        <Button type="submit" icon="login" disabled={submit.pending}>
                            {t("kirjaudu.kirjaudu")}
                        </Button>
                        <div className="flex flex-wrap gap-gutter-sm">
                            <Button variant="ghost" onClick={() => requestCode()} disabled={submit.pending}>
                                {t("kirjaudu.uusiKoodi")}
                            </Button>
                            <Button
                                variant="ghost"
                                onClick={() => {
                                    submit.clear();
                                    setStep("email");
                                }}
                            >
                                {t("kirjaudu.vaihdaOsoite")}
                            </Button>
                        </div>
                    </form>
                )}
            </Card>
            {step === "email" && <TestAccounts returnTo={returnTo} />}
        </Page>
    );
}

/**
 * Testikäyttäjät kehitysympäristössä (spec 015 kriteeri 9, ADR 0009). Rajapinta listaa ne vain kehitysympäristössä;
 * muualla reitti vastaa 404, eikä mitään näytetä.
 */
function TestAccounts({ returnTo }: { returnTo: string }) {
    const { t, tOr } = useI18n();
    const { api, signIn } = useSession();
    const navigate = useNavigate();
    const accounts = useLoad((client) => client.get<Schemas["TestAccountResponse"][]>("/api/v1/kehitys/testikayttajat"), []);
    const submit = useSubmit();

    if (!accounts.data || accounts.data.length === 0) return null;

    const signInAs = async (key: string) => {
        const result = await submit.run(async () => {
            const response = await api.send<Schemas["LoginResponse"]>("POST", "/api/v1/kehitys/kirjautuminen", { tunnus: key });
            await signIn(response.istunto);
            return response;
        });
        if (result) navigate(returnTo, { replace: true });
    };

    return (
        <section
            aria-labelledby="testikayttajat"
            className="mx-auto flex w-full max-w-md flex-col gap-gutter-sm rounded-md border border-dashed border-outline p-gutter-md"
        >
            <h2 id="testikayttajat" className="flex items-center gap-gutter-sm font-title text-title-md text-on-surface">
                <Icon name="science" />
                {t("kirjaudu.testikayttajat")}
            </h2>
            <p className="font-body text-body-md text-on-surface-muted">{t("kirjaudu.testikayttajatOhje")}</p>
            {submit.error !== null && <ErrorMessage error={submit.error} />}
            <div className="flex flex-wrap gap-gutter-sm">
                {accounts.data.map((account) => (
                    <Button
                        key={account.tunnus}
                        variant="secondary"
                        icon="person"
                        disabled={submit.pending}
                        onClick={() => signInAs(account.tunnus)}
                    >
                        {t("kirjaudu.kirjauduTestina", { nimi: account.nayttonimi, rooli: tOr(`rooli.${account.rooli}`, account.rooli) })}
                    </Button>
                ))}
            </div>
        </section>
    );
}

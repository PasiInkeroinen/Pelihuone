import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router";
import { type Account, useChangeLanguage, useSession } from "../../api/session";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { CheckboxField } from "../../components/CheckboxField";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { SectionTitle } from "../../components/SectionTitle";
import { TextField } from "../../components/TextField";
import { useI18n, type Language } from "../../i18n";
import { useTheme, type ThemeChoice } from "../../theme/theme";

/**
 * Oma tili (spec 010 kriteerit 23, 31): näyttönimi, tapahtumailmoitukset, kieli, teema ja uloskirjautuminen.
 * Sähköpostiosoitetta ei näytetä, koska rajapinta ei anna sitä (kielto 8, kriteeri 43).
 */
export function AccountView() {
    const { t, language } = useI18n();
    const { api, account, setAccount, signOut } = useSession();
    const changeLanguage = useChangeLanguage();
    const theme = useTheme();
    const navigate = useNavigate();
    const [name, setName] = useState(account?.nayttonimi ?? "");
    const [notice, setNotice] = useState<string | null>(null);
    const nameSubmit = useSubmit();
    const notifySubmit = useSubmit();

    if (!account) return null;

    const saveName = async (event: FormEvent) => {
        event.preventDefault();
        if (name.trim() === "") return;
        const next = await nameSubmit.run(() => api.send<Account>("PUT", "/api/v1/oma/nayttonimi", { nayttonimi: name.trim() }));
        if (next) {
            setAccount(next);
            setNotice(t("oma.nimiTallennettu"));
        }
    };

    const setNotifications = async (enabled: boolean) => {
        const next = await notifySubmit.run(() => api.send<Account>("PUT", "/api/v1/oma/ilmoitukset", { tapahtumat: enabled }));
        if (next) {
            setAccount(next);
            setNotice(enabled ? t("oma.ilmoituksetPaalla") : t("oma.ilmoituksetPois"));
        }
    };

    // Vierailijan näkymään ensin, jotta kirjautumista vaativa näkymä ei ehdi ohjata kirjautumiseen (kriteeri 23).
    // Istunto poistuu selaimesta myös, jos rajapinta ei vastaa.
    const logout = () => {
        navigate("/", { replace: true });
        signOut().catch(() => undefined);
    };

    return (
        <Page title={t("oma.otsikko")} subtitle={t(account.rooli === "admin" ? "oma.rooliAdmin" : "oma.rooliOpiskelija")}>
            {notice && <Notice>{notice}</Notice>}
            <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
                <Card>
                    <SectionTitle>{t("oma.nayttonimi")}</SectionTitle>
                    <form onSubmit={saveName} className="flex flex-col gap-gutter-md">
                        <TextField
                            label={t("oma.nayttonimi")}
                            value={name}
                            required
                            maxLength={40}
                            onChange={(event) => setName(event.target.value)}
                        />
                        {nameSubmit.error !== null && <ErrorMessage error={nameSubmit.error} />}
                        <Button type="submit" disabled={nameSubmit.pending || name.trim() === ""} className="self-start">
                            {t("yleinen.tallenna")}
                        </Button>
                    </form>
                </Card>
                <Card>
                    <SectionTitle>{t("oma.ilmoitukset")}</SectionTitle>
                    <CheckboxField
                        label={t("oma.tapahtumailmoitukset")}
                        checked={account.tapahtumailmoitukset}
                        disabled={notifySubmit.pending}
                        onChange={(event) => setNotifications(event.target.checked)}
                    />
                    {notifySubmit.error !== null && <ErrorMessage error={notifySubmit.error} />}
                </Card>
                <Card>
                    <SectionTitle>{t("oma.kieli")}</SectionTitle>
                    <ChoiceGroup<Language>
                        label={t("oma.kieli")}
                        value={language}
                        options={[
                            { value: "fi", label: t("oma.suomi") },
                            { value: "en", label: t("oma.englanti") },
                        ]}
                        onChange={changeLanguage}
                    />
                </Card>
                <Card>
                    <SectionTitle>{t("oma.teema")}</SectionTitle>
                    <ChoiceGroup<ThemeChoice>
                        label={t("oma.teema")}
                        value={theme.choice}
                        options={[
                            { value: "light", label: t("oma.vaalea") },
                            { value: "dark", label: t("oma.tumma") },
                            { value: "system", label: t("oma.jarjestelma") },
                        ]}
                        onChange={theme.setChoice}
                    />
                </Card>
            </div>
            <Button variant="secondary" icon="logout" onClick={logout} className="self-start">
                {t("oma.kirjauduUlos")}
            </Button>
        </Page>
    );
}

function ChoiceGroup<T extends string>({
    label,
    value,
    options,
    onChange,
}: {
    label: string;
    value: T;
    options: { value: T; label: string }[];
    onChange(next: T): void;
}) {
    return (
        <div role="group" aria-label={label} className="flex flex-wrap gap-gutter-sm">
            {options.map((option) => (
                <button
                    key={option.value}
                    type="button"
                    aria-pressed={value === option.value}
                    onClick={() => onChange(option.value)}
                    className={`min-h-11 rounded-base border px-gutter-md font-label text-label-lg ${value === option.value ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface hover:bg-surface-low"}`}
                >
                    {option.label}
                </button>
            ))}
        </div>
    );
}

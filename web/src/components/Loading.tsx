import { useI18n } from "../i18n";

/** Latausilmoitus, joka luetaan myös ruudunlukijalla. */
export function Loading() {
    const { t } = useI18n();
    return (
        <p role="status" className="animate-pulse font-body text-body-md text-on-surface-muted">
            {t("yleinen.ladataan")}
        </p>
    );
}

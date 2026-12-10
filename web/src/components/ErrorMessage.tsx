import { errorText } from "../api/errors";
import { useI18n } from "../i18n";
import { Button } from "./Button";
import { Icon } from "./Icon";

/**
 * Hylkäyksen teksti valitulla kielellä `syy`-tunnuksesta; tuntemattomalle syylle rajapinnan `viesti` (spec 010 kriteeri 6).
 * Verkko- ja palvelinvirheelle yleinen teksti (kriteeri 8).
 */
export function useErrorText(): (error: unknown) => string {
    const { t, has } = useI18n();
    return (error) => {
        const text = errorText(error, has);
        if (text.fallback !== undefined) return text.fallback;
        return has(text.key) ? t(text.key, text.params) : t("virhe.yleinen");
    };
}

/** Virheilmoitus; uusi yritys, jos sellainen annetaan. */
export function ErrorMessage({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
    const { t } = useI18n();
    const text = useErrorText()(error);
    return (
        <div
            role="alert"
            className="flex flex-col justify-between gap-gutter-md rounded-md border border-danger bg-danger-container p-gutter-md text-on-danger-container sm:flex-row sm:items-center"
        >
            <div className="flex items-start gap-gutter-sm">
                <Icon name="error" className="mt-0.5 shrink-0" />
                <p className="font-body text-body-md">{text}</p>
            </div>
            {onRetry && (
                <Button variant="secondary" onClick={onRetry}>
                    {t("yleinen.yritaUudelleen")}
                </Button>
            )}
        </div>
    );
}

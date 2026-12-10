import { useEffect, useRef } from "react";
import { useI18n } from "../i18n";
import { Button } from "./Button";

/** Vahvistus ennen peruuttamatonta toimintoa (peru, poista). Näppäimistöllä: Esc peruu, kohdistus vahvistuspainikkeessa. */
export function ConfirmDialog({
    text,
    confirmLabel,
    onConfirm,
    onCancel,
}: {
    text: string;
    confirmLabel: string;
    onConfirm(): void;
    onCancel(): void;
}) {
    const { t } = useI18n();
    const confirmRef = useRef<HTMLButtonElement>(null);

    useEffect(() => {
        confirmRef.current?.focus();
        const onKey = (event: KeyboardEvent) => {
            if (event.key === "Escape") onCancel();
        };
        window.addEventListener("keydown", onKey);
        return () => window.removeEventListener("keydown", onKey);
    }, [onCancel]);

    return (
        <div className="fixed inset-0 z-50 flex items-end justify-center bg-on-surface/40 p-gutter-md sm:items-center">
            <div
                role="dialog"
                aria-modal="true"
                aria-label={text}
                className="flex w-full max-w-md flex-col gap-gutter-md rounded-lg bg-surface-lowest p-gutter-lg"
            >
                <p className="font-body text-body-lg text-on-surface">{text}</p>
                <div className="flex justify-end gap-gutter-sm">
                    <Button variant="secondary" onClick={onCancel}>
                        {t("yleinen.peruuta")}
                    </Button>
                    <Button ref={confirmRef} variant="danger" onClick={onConfirm}>
                        {confirmLabel}
                    </Button>
                </div>
            </div>
        </div>
    );
}

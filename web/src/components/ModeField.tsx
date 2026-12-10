import { useI18n } from "../i18n";

/** Switchin käyttötapa: TV tai käsikonsoli, pakollinen valinta (spec 010 kriteeri 25, sääntö 17). */
export function ModeField({ value, onChange }: { value: string; onChange(mode: string): void }) {
    const { t } = useI18n();
    return (
        <fieldset className="flex flex-col gap-gutter-xs">
            <legend className="font-label text-label-lg text-on-surface">{t("varaa.kayttotapa")}</legend>
            <div className="flex flex-wrap gap-gutter-sm">
                {(["tv", "kasikonsoli"] as const).map((mode) => (
                    <label
                        key={mode}
                        className={`flex min-h-11 cursor-pointer items-center gap-gutter-sm rounded-base border px-gutter-md font-label text-label-lg ${value === mode ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface"}`}
                    >
                        <input
                            type="radio"
                            name="kayttotapa"
                            value={mode}
                            checked={value === mode}
                            required
                            onChange={() => onChange(mode)}
                        />
                        {t(`kayttotapa.${mode}`)}
                    </label>
                ))}
            </div>
        </fieldset>
    );
}

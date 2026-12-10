import { useI18n } from "../i18n";
import { Icon } from "./Icon";
import { Page } from "./Page";

/** Ei oikeutta -näkymä. */
export function Forbidden() {
    const { t } = useI18n();
    return (
        <Page title={t("eiOikeutta.otsikko")}>
            <p className="flex items-center gap-gutter-sm font-body text-body-lg text-on-surface-muted">
                <Icon name="block" />
                {t("eiOikeutta.teksti")}
            </p>
        </Page>
    );
}

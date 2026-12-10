import { Link } from "react-router";
import { Page } from "../../components/Page";
import { useI18n } from "../../i18n";

/** Tuntematon osoite. */
export function NotFoundView() {
    const { t } = useI18n();
    return (
        <Page title={t("eiLoydy.otsikko")}>
            <p className="font-body text-body-lg text-on-surface-muted">{t("eiLoydy.teksti")}</p>
            <Link to="/" className="font-label text-label-lg text-on-surface underline">
                {t("eiLoydy.etusivulle")}
            </Link>
        </Page>
    );
}

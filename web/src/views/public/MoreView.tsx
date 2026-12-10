import { Link } from "react-router";
import { useSession } from "../../api/session";
import { Icon } from "../../components/Icon";
import { adminItems, secondaryItems, type NavItem } from "../../components/navigation";
import { Page } from "../../components/Page";
import { useI18n } from "../../i18n";

/** Lisää-näkymä kapealla näytöllä: alavalikkoon mahtumattomat näkymät ja adminille hallinta (spec 010 kriteeri 4, sääntö 20). */
export function MoreView() {
    const { t } = useI18n();
    const { account } = useSession();
    const admin = adminItems(account);

    return (
        <Page title={t("valikko.lisaa")}>
            <LinkList items={secondaryItems(account)} label={t("valikko.paavalikko")} />
            {admin.length > 0 && (
                <>
                    <h2 className="font-display text-headline-md text-on-surface">{t("valikko.hallinta")}</h2>
                    <LinkList items={admin} label={t("valikko.hallinta")} />
                </>
            )}
        </Page>
    );
}

function LinkList({ items, label }: { items: NavItem[]; label: string }) {
    const { t } = useI18n();
    return (
        <nav aria-label={label}>
            <ul className="flex flex-col divide-y divide-outline-variant overflow-hidden rounded-md border border-outline-variant bg-surface-lowest">
                {items.map((item) => (
                    <li key={item.to}>
                        <Link
                            to={item.to}
                            className="flex min-h-14 items-center gap-gutter-md px-gutter-md font-label text-label-lg text-on-surface hover:bg-surface-low"
                        >
                            <Icon name={item.icon} className="text-primary" />
                            <span className="flex-1">{t(item.label)}</span>
                            <Icon name="chevron_right" className="text-on-surface-muted" />
                        </Link>
                    </li>
                ))}
            </ul>
        </nav>
    );
}

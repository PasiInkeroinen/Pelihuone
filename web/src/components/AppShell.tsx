import { useEffect } from "react";
import { NavLink, Outlet, useLocation, useNavigate } from "react-router";
import { useChangeLanguage, useSession } from "../api/session";
import { useI18n } from "../i18n";
import { useTheme } from "../theme/theme";
import { Icon } from "./Icon";
import { adminItems, primaryItems, secondaryItems, type NavItem } from "./navigation";
import { useMediaQuery, wideScreenQuery } from "./useMediaQuery";

/**
 * Sovelluksen runko: leveällä näytöllä sivuvalikko, kapealla yläpalkki ja alavalikko (spec 010 kriteeri 4).
 * Vanhentunut istunto vie kirjautumiseen ja kirjautumisen jälkeen takaisin samaan näkymään (kriteeri 9).
 */
export function AppShell() {
    const wide = useMediaQuery(wideScreenQuery);
    const { account, expired, acknowledgeExpiry } = useSession();
    const navigate = useNavigate();
    const location = useLocation();

    useEffect(() => {
        if (expired) {
            acknowledgeExpiry();
            if (location.pathname !== "/kirjaudu")
                navigate(`/kirjaudu?paluu=${encodeURIComponent(location.pathname + location.search)}`, { replace: true });
        }
    }, [expired, acknowledgeExpiry, navigate, location]);

    return wide ? (
        <div className="flex min-h-dvh">
            <Sidebar items={primaryItems(account)} more={secondaryItems(account)} admin={adminItems(account)} />
            <div className="flex min-w-0 flex-1 flex-col">
                <TopBar />
                <main className="flex-1 px-gutter-xl py-gutter-lg">
                    <Outlet />
                </main>
            </div>
        </div>
    ) : (
        <div className="flex min-h-dvh flex-col">
            <TopBar brand />
            <main className="flex-1 px-page pb-28 pt-gutter-md">
                <Outlet />
            </main>
            <BottomNav items={primaryItems(account)} />
        </div>
    );
}

function Brand() {
    const { t } = useI18n();
    return (
        <div className="flex items-center gap-gutter-sm">
            <span className="inline-flex h-10 w-10 items-center justify-center rounded-base bg-accent text-on-tertiary-container">
                <Icon name="sports_esports" filled />
            </span>
            <div className="flex flex-col">
                <span className="font-title text-title-md text-on-surface">{t("sovellus.nimi")}</span>
                <span className="font-label text-label-sm text-on-surface-muted">{t("sovellus.kampus")}</span>
            </div>
        </div>
    );
}

function TopBar({ brand = false }: { brand?: boolean }) {
    const { t, language } = useI18n();
    const changeLanguage = useChangeLanguage();
    const theme = useTheme();
    const { account } = useSession();

    return (
        <header className="sticky top-0 z-30 flex items-center justify-between gap-gutter-sm border-b border-outline-variant bg-surface/95 px-page py-gutter-sm backdrop-blur lg:px-gutter-xl">
            {brand ? <Brand /> : <span />}
            <div className="flex items-center gap-gutter-sm">
                <div role="group" aria-label={t("valikko.kieli")} className="flex rounded-base border border-outline-variant">
                    {(["fi", "en"] as const).map((code) => (
                        <button
                            key={code}
                            type="button"
                            aria-pressed={language === code}
                            onClick={() => changeLanguage(code)}
                            className={`min-h-[44px] min-w-[44px] px-gutter-sm font-label text-label-lg ${language === code ? "bg-secondary-container text-on-secondary-container" : "text-on-surface-muted"}`}
                        >
                            {code.toUpperCase()}
                        </button>
                    ))}
                </div>
                <button
                    type="button"
                    onClick={theme.toggle}
                    aria-label={theme.dark ? t("valikko.vaaleaTeema") : t("valikko.tummaTeema")}
                    className="inline-flex h-11 w-11 items-center justify-center rounded-base border border-outline-variant text-on-surface hover:bg-surface-low"
                >
                    <Icon name={theme.dark ? "light_mode" : "dark_mode"} />
                </button>
                {account ? (
                    <NavLink
                        to="/oma"
                        className="hidden min-h-[44px] items-center gap-gutter-xs rounded-base px-gutter-sm font-label text-label-lg text-on-surface hover:bg-surface-low sm:inline-flex"
                    >
                        <Icon name="person" />
                        {account.nayttonimi ?? t("valikko.oma")}
                    </NavLink>
                ) : (
                    <NavLink
                        to="/kirjaudu"
                        className="hidden min-h-[44px] items-center gap-gutter-xs rounded-base bg-primary px-gutter-md font-label text-label-lg text-on-primary sm:inline-flex"
                    >
                        <Icon name="login" />
                        {t("valikko.kirjaudu")}
                    </NavLink>
                )}
            </div>
        </header>
    );
}

function SideLink({ item }: { item: NavItem }) {
    const { t } = useI18n();
    return (
        <NavLink
            to={item.to}
            end={item.to === "/" || item.to === "/admin"}
            className={({ isActive }) =>
                `flex min-h-[44px] items-center gap-gutter-sm rounded-base px-gutter-sm font-label text-label-lg ${isActive ? "bg-secondary-container text-on-secondary-container" : "text-on-surface hover:bg-surface-low"}`
            }
        >
            {({ isActive }) => (
                <>
                    <Icon name={item.icon} filled={isActive} />
                    <span>{t(item.label)}</span>
                </>
            )}
        </NavLink>
    );
}

function Sidebar({ items, more, admin }: { items: NavItem[]; more: NavItem[]; admin: NavItem[] }) {
    const { t } = useI18n();
    return (
        <aside className="sticky top-0 flex h-dvh w-sidebar shrink-0 flex-col gap-gutter-lg overflow-y-auto border-r border-outline-variant bg-surface-lowest p-gutter-md">
            <Brand />
            <nav aria-label={t("valikko.paavalikko")} className="flex flex-col gap-gutter-xs">
                {[...items, ...more].map((item) => (
                    <SideLink key={item.to} item={item} />
                ))}
            </nav>
            {admin.length > 0 && (
                <nav aria-label={t("valikko.hallinta")} className="flex flex-col gap-gutter-xs">
                    <span className="px-gutter-sm font-label text-label-sm uppercase text-on-surface-muted">{t("valikko.hallinta")}</span>
                    {admin.map((item) => (
                        <SideLink key={item.to} item={item} />
                    ))}
                </nav>
            )}
        </aside>
    );
}

function BottomNav({ items }: { items: NavItem[] }) {
    const { t } = useI18n();
    const all: NavItem[] = [...items, { to: "/lisaa", label: "valikko.lisaa", icon: "menu" }];
    return (
        <nav
            aria-label={t("valikko.paavalikko")}
            className="fixed inset-x-0 bottom-0 z-30 grid grid-cols-5 border-t border-outline-variant bg-surface-lowest pb-[env(safe-area-inset-bottom)]"
        >
            {all.map((item) => (
                <NavLink
                    key={item.to}
                    to={item.to}
                    end={item.to === "/"}
                    className={({ isActive }) =>
                        `flex min-h-[56px] flex-col items-center justify-center gap-0.5 font-label text-label-sm ${isActive ? "text-on-surface" : "text-on-surface-muted"}`
                    }
                >
                    {({ isActive }) => (
                        <>
                            <span
                                className={`flex h-7 w-14 items-center justify-center rounded-full ${isActive ? "bg-secondary-container" : ""}`}
                            >
                                <Icon name={item.icon} filled={isActive} />
                            </span>
                            <span>{t(item.label)}</span>
                        </>
                    )}
                </NavLink>
            ))}
        </nav>
    );
}

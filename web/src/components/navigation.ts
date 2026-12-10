import type { Account } from "../api/session";
import type { MessageKey } from "../i18n";
import type { IconName } from "./iconNames";

/** Valikon kohta. */
export interface NavItem {
    to: string;
    label: MessageKey;
    icon: IconName;
}

/** Päävalikko: sama mobiilin alavalikossa ja työpöydän sivuvalikossa (Stitch-malli). Vierailija ei näe omia varauksia (kriteeri 18). */
export function primaryItems(account: Account | null): NavItem[] {
    return [
        { to: "/", label: "valikko.nyt", icon: "bolt" },
        { to: "/paiva", label: "valikko.paiva", icon: "calendar_today" },
        { to: "/kartta", label: "valikko.kartta", icon: "map" },
        account ? { to: "/omat", label: "valikko.omat", icon: "bookmark" } : { to: "/kirjaudu", label: "valikko.kirjaudu", icon: "login" },
    ];
}

/** Muut näkymät: työpöydällä sivuvalikossa, mobiilissa Lisää-näkymässä. */
export function secondaryItems(account: Account | null): NavItem[] {
    const items: NavItem[] = [
        { to: "/tila", label: "valikko.tila", icon: "info" },
        { to: "/pelit", label: "valikko.pelit", icon: "sports_esports" },
        { to: "/tiedotteet", label: "valikko.tiedotteet", icon: "campaign" },
        { to: "/tapahtumat", label: "valikko.tapahtumat", icon: "emoji_events" },
    ];
    if (account) {
        items.push(
            { to: "/toiveet", label: "valikko.toiveet", icon: "lightbulb" },
            { to: "/vikailmoitus", label: "valikko.vikailmoitus", icon: "build" },
            { to: "/oma", label: "valikko.oma", icon: "person" },
        );
    }
    return items;
}

/** Hallinta vain adminille (sääntö 20, kriteeri 34). */
export function adminItems(account: Account | null): NavItem[] {
    if (account?.rooli !== "admin") return [];
    return [
        { to: "/admin", label: "valikko.adminYleiskuva", icon: "analytics" },
        { to: "/admin/tapahtumat", label: "valikko.adminTapahtumat", icon: "emoji_events" },
        { to: "/admin/pelipisteet", label: "valikko.adminPelipisteet", icon: "desktop_windows" },
        { to: "/admin/asetukset", label: "valikko.adminAsetukset", icon: "settings" },
        { to: "/admin/kayttajat", label: "valikko.adminKayttajat", icon: "group" },
        { to: "/admin/sisalto", label: "valikko.adminSisalto", icon: "edit_note" },
        { to: "/admin/palaute", label: "valikko.adminPalaute", icon: "feedback" },
    ];
}

/** Paluupolku vain saman sovelluksen sisällä: ei toista osoitetta eikä protokollaa. */
export function safeReturnPath(value: string | null): string {
    return value && value.startsWith("/") && !value.startsWith("//") && !value.startsWith("/\\") ? value : "/";
}

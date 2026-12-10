import { useI18n } from "../i18n";
import { Icon } from "./Icon";
import type { IconName } from "./iconNames";

/** Pisteen tila näkymässä. */
export type StationState = "free" | "busy" | "maintenance" | "closed";

const styles: Record<StationState, { icon: IconName; className: string }> = {
    free: { icon: "check_circle", className: "bg-free-container text-on-free-container" },
    busy: { icon: "schedule", className: "bg-busy-container text-on-busy-container" },
    maintenance: { icon: "build", className: "bg-maintenance-container text-on-maintenance-container" },
    closed: { icon: "event_busy", className: "bg-surface-container text-on-surface-muted" },
};

/** Tilamerkki: väri, ikoni ja teksti yhdessä, ei pelkkä väri (spec 010 kriteeri 46). */
export function StatusChip({ state, label }: { state: StationState; label?: string }) {
    const { t } = useI18n();
    const style = styles[state];
    return (
        <span className={`inline-flex items-center gap-gutter-xs rounded-full px-gutter-sm py-gutter-xs ${style.className}`}>
            <Icon name={style.icon} className="text-[16px]" />
            <span className="font-label text-label-sm">{label ?? t(`tila.${state}`)}</span>
        </span>
    );
}

import type { Schemas } from "../api/client";
import { useI18n } from "../i18n";
import { Icon } from "./Icon";
import { platformIcon } from "./StationCard";
import { StatusChip, type StationState } from "./StatusChip";

type Station = Schemas["StationResponse"];

interface RoomMapProps {
    stations: Station[];
    states?: Record<string, StationState>;
    floorPlanUrl?: string;
    selected?: string | null;
    onCellClick?: (x: number, y: number) => void;
}

/**
 * Huonekartta: pisteet sijaintiensa mukaan ruudukossa pohjapiirroksen päällä (spec 010 kriteeri 13, spec 013).
 * Ruudukon koko päätellään suurimmista koordinaateista (spec 013, Ei-tavoitteet). Piste ilman sijaintia luetellaan kartan alla.
 */
export function RoomMap({ stations, states, floorPlanUrl, selected, onCellClick }: RoomMapProps) {
    const { t } = useI18n();
    const position = (station: Station) => ({ x: Number(station.sijainti?.x), y: Number(station.sijainti?.y) });
    const placed = stations.filter((s) => s.sijainti?.x != null && s.sijainti?.y != null);
    const unplaced = stations.filter((s) => !placed.includes(s));
    const columns = Math.max(4, ...placed.map((s) => position(s).x + 1));
    const rows = Math.max(3, ...placed.map((s) => position(s).y + 1));
    const cells = onCellClick
        ? Array.from({ length: columns * rows }, (_, index) => ({ x: index % columns, y: Math.floor(index / columns) }))
        : [];

    return (
        <div className="flex flex-col gap-gutter-md">
            <div
                role="group"
                aria-label={t("kartta.kartta")}
                className="relative grid gap-gutter-sm rounded-md border border-outline-variant bg-surface-container bg-cover bg-center p-gutter-sm"
                style={{
                    gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))`,
                    gridTemplateRows: `repeat(${rows}, minmax(88px, auto))`,
                    backgroundImage: floorPlanUrl ? `url(${floorPlanUrl})` : undefined,
                }}
            >
                {cells.map((cell) => (
                    <button
                        key={`${cell.x}-${cell.y}`}
                        type="button"
                        onClick={() => onCellClick?.(cell.x, cell.y)}
                        aria-label={t("kartta.ruutu", { x: cell.x, y: cell.y })}
                        style={{ gridColumn: cell.x + 1, gridRow: cell.y + 1 }}
                        className="rounded-sm border border-dashed border-outline-variant bg-surface/40 hover:bg-secondary-container/60"
                    />
                ))}
                {placed.map((station) => (
                    <div
                        key={station.tunnus}
                        style={{ gridColumn: position(station).x + 1, gridRow: position(station).y + 1 }}
                        className={`pointer-events-none z-10 flex flex-col items-start justify-between gap-gutter-xs rounded-base border bg-surface-lowest/95 p-gutter-sm ${selected === station.tunnus ? "border-primary ring-2 ring-primary" : "border-outline-variant"}`}
                    >
                        <span className="flex items-center gap-gutter-xs font-title text-title-md text-on-surface">
                            <Icon name={platformIcon(station.alusta)} className="text-primary" />
                            {station.tunnus}
                        </span>
                        {states?.[station.tunnus] && <StatusChip state={states[station.tunnus]!} />}
                    </div>
                ))}
            </div>
            {unplaced.length > 0 && (
                <div className="flex flex-col gap-gutter-xs">
                    <h2 className="font-title text-title-md text-on-surface">{t("kartta.eiSijaintia")}</h2>
                    <ul className="flex flex-wrap gap-gutter-sm">
                        {unplaced.map((station) => (
                            <li
                                key={station.tunnus}
                                className="flex items-center gap-gutter-xs rounded-base border border-outline-variant bg-surface-lowest px-gutter-sm py-gutter-xs"
                            >
                                <span className="font-title text-title-md">{station.tunnus}</span>
                                {states?.[station.tunnus] && <StatusChip state={states[station.tunnus]!} />}
                            </li>
                        ))}
                    </ul>
                </div>
            )}
        </div>
    );
}

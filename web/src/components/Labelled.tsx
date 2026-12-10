import type { ReactNode } from "react";

/** Nimiö ja kenttä yhdessä: jokaisella kentällä on nimiö (spec 010 kriteeri 46). */
export function Labelled({ id, label, hint, children }: { id: string; label: string; hint?: string; children: ReactNode }) {
    return (
        <div className="flex flex-col gap-gutter-xs">
            <label htmlFor={id} className="font-label text-label-lg text-on-surface">
                {label}
            </label>
            {children}
            {hint && <p className="font-body text-label-sm text-on-surface-muted">{hint}</p>}
        </div>
    );
}

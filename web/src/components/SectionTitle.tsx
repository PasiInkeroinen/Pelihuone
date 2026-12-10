import type { ReactNode } from "react";

/** Osion otsikko. */
export function SectionTitle({ children }: { children: ReactNode }) {
    return <h2 className="font-display text-headline-md text-on-surface">{children}</h2>;
}

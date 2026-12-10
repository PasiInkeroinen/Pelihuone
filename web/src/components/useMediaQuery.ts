import { useEffect, useState } from "react";

/** Leveä näyttö: sivuvalikko alavalikon sijaan (Stitch-malli, lg = 1024 px). */
export const wideScreenQuery = "(min-width: 1024px)";

/** Seuraa mediakyselyä. */
export function useMediaQuery(query: string): boolean {
    const [matches, setMatches] = useState(() => window.matchMedia(query).matches);
    useEffect(() => {
        const media = window.matchMedia(query);
        const listener = (event: MediaQueryListEvent) => setMatches(event.matches);
        setMatches(media.matches);
        media.addEventListener("change", listener);
        return () => media.removeEventListener("change", listener);
    }, [query]);
    return matches;
}

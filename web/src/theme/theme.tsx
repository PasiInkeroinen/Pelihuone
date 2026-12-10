import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { readStored, writeStored } from "../api/storage";

/** Teeman valinta: vaalea, tumma tai järjestelmän mukainen (ADR 0006). */
export type ThemeChoice = "light" | "dark" | "system";

interface Theme {
    choice: ThemeChoice;
    dark: boolean;
    setChoice(choice: ThemeChoice): void;
    toggle(): void;
}

const ThemeContext = createContext<Theme | null>(null);
const storageKey = "pelihuone.teema";
const darkQuery = "(prefers-color-scheme: dark)";

function storedChoice(): ThemeChoice {
    const stored = readStored(storageKey);
    return stored === "light" || stored === "dark" ? stored : "system";
}

/** Asettaa <html class="dark"> valinnan ja järjestelmän asetuksen mukaan (spec 010 kriteeri 3). */
export function ThemeProvider({ children }: { children: ReactNode }) {
    const [choice, setChoiceState] = useState<ThemeChoice>(storedChoice);
    const [systemDark, setSystemDark] = useState(() => window.matchMedia(darkQuery).matches);

    useEffect(() => {
        const media = window.matchMedia(darkQuery);
        const listener = (event: MediaQueryListEvent) => setSystemDark(event.matches);
        media.addEventListener("change", listener);
        return () => media.removeEventListener("change", listener);
    }, []);

    const dark = choice === "dark" || (choice === "system" && systemDark);

    useEffect(() => {
        document.documentElement.classList.toggle("dark", dark);
    }, [dark]);

    const setChoice = useCallback((next: ThemeChoice) => {
        setChoiceState(next);
        writeStored(storageKey, next);
    }, []);

    const value = useMemo<Theme>(
        () => ({ choice, dark, setChoice, toggle: () => setChoice(dark ? "light" : "dark") }),
        [choice, dark, setChoice],
    );
    return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

/** Teema. */
export function useTheme(): Theme {
    const context = useContext(ThemeContext);
    if (context === null) throw new Error("useTheme vaatii ThemeProviderin.");
    return context;
}

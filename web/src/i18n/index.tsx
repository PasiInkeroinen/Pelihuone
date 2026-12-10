import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { readStored, writeStored } from "../api/storage";
import { en } from "./en";
import { fi, type MessageKey } from "./fi";
import { formatClock, formatDate, formatDay, formatShortDay, formatSpan, formatTime, type Language } from "./format";

export type { Language } from "./format";
export type { MessageKey } from "./fi";

const dictionaries: Record<Language, Record<MessageKey, string>> = { fi, en };
const storageKey = "pelihuone.kieli";

interface I18n {
    language: Language;
    setLanguage(language: Language): void;
    t(key: MessageKey, params?: Record<string, string | number>): string;
    has(key: string): key is MessageKey;
    /** Rajapinnan arvon käännös (alusta, laji, tila); tuntematon arvo näytetään sellaisenaan. */
    tOr(key: string, fallback: string): string;
    time(iso: string): string;
    date(iso: string): string;
    day(day: string): string;
    shortDay(day: string): string;
    clock(clock: string): string;
    span(startIso: string, endIso: string): string;
}

const I18nContext = createContext<I18n | null>(null);

/** Kieli ja tekstit sanakirjoista (ADR 0006). Oletus suomi; valinta muistetaan selaimessa (spec 010 kriteeri 1). */
export function I18nProvider({ children }: { children: ReactNode }) {
    const [language, setLanguageState] = useState<Language>(() => (readStored(storageKey) === "en" ? "en" : "fi"));

    useEffect(() => {
        document.documentElement.lang = language;
    }, [language]);

    const setLanguage = useCallback((next: Language) => {
        setLanguageState(next);
        writeStored(storageKey, next);
    }, []);

    const value = useMemo<I18n>(() => {
        const dictionary = dictionaries[language];
        return {
            language,
            setLanguage,
            t: (key, params) =>
                Object.entries(params ?? {}).reduce(
                    (text, [name, replacement]) => text.replaceAll(`{${name}}`, String(replacement)),
                    dictionary[key],
                ),
            has: (key): key is MessageKey => Object.hasOwn(dictionary, key),
            tOr: (key, fallback) => (Object.hasOwn(dictionary, key) ? dictionary[key as MessageKey] : fallback),
            time: (iso) => formatTime(iso, language),
            date: (iso) => formatDate(iso, language),
            day: (day) => formatDay(day, language),
            shortDay: (day) => formatShortDay(day, language),
            clock: (clock) => formatClock(clock, language),
            span: (startIso, endIso) => formatSpan(startIso, endIso, language),
        };
    }, [language, setLanguage]);

    return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>;
}

/** Tekstit ja muotoilu valitulla kielellä. */
export function useI18n(): I18n {
    const context = useContext(I18nContext);
    if (context === null) throw new Error("useI18n vaatii I18nProviderin.");
    return context;
}

import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { useI18n, type Language } from "../i18n";
import { createHttpApi, type Api, type Schemas, type TokenStore } from "./client";

/** Oma tili rajapinnasta (GET /api/v1/oma). */
export type Account = Schemas["OwnAccountResponse"];

interface Session {
    api: Api;
    account: Account | null;
    ready: boolean;
    expired: boolean;
    signIn(token: string): Promise<void>;
    signOut(): Promise<void>;
    setAccount(account: Account): void;
    acknowledgeExpiry(): void;
}

const SessionContext = createContext<Session | null>(null);

/**
 * Rajapinta ja istunto. Kirjautuneen tili ladataan käynnistyksessä; tilin kieli otetaan käyttöön (sääntö 31).
 * Vanhentunut istunto poistetaan, ja sovellus ohjaa kirjautumiseen (spec 010 kriteeri 9).
 */
export function SessionProvider({ fetchFn, tokens, children }: { fetchFn: typeof fetch; tokens: TokenStore; children: ReactNode }) {
    const { setLanguage } = useI18n();
    const [account, setAccountState] = useState<Account | null>(null);
    const [ready, setReady] = useState(false);
    const [expired, setExpired] = useState(false);
    const hadToken = useRef(tokens.get() !== null);

    const api = useMemo(
        () =>
            createHttpApi(fetchFn, tokens, () => {
                setAccountState(null);
                setExpired(true);
            }),
        [fetchFn, tokens],
    );

    const setAccount = useCallback(
        (next: Account) => {
            setAccountState(next);
            setLanguage(next.kieli === "en" ? "en" : "fi");
        },
        [setLanguage],
    );

    useEffect(() => {
        if (!hadToken.current) {
            setReady(true);
            return;
        }

        api.get<Account>("/api/v1/oma")
            .then(setAccount)
            .catch(() => tokens.clear())
            .finally(() => setReady(true));
    }, [api, setAccount, tokens]);

    const signIn = useCallback(
        async (token: string) => {
            tokens.set(token);
            setExpired(false);
            setAccount(await api.get<Account>("/api/v1/oma"));
        },
        [api, setAccount, tokens],
    );

    const signOut = useCallback(async () => {
        try {
            await api.send("POST", "/api/v1/uloskirjautuminen");
        } finally {
            tokens.clear();
            setAccountState(null);
        }
    }, [api, tokens]);

    const value = useMemo<Session>(
        () => ({ api, account, ready, expired, signIn, signOut, setAccount, acknowledgeExpiry: () => setExpired(false) }),
        [api, account, ready, expired, signIn, signOut, setAccount],
    );
    return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

/** Istunto ja rajapinta. */
export function useSession(): Session {
    const context = useContext(SessionContext);
    if (context === null) throw new Error("useSession vaatii SessionProviderin.");
    return context;
}

/** Rajapinta. */
export function useApi(): Api {
    return useSession().api;
}

/** Vaihtaa kielen; kirjautuneelle myös ilmoitusten kieli rajapintaan (spec 010 kriteeri 2, sääntö 31). */
export function useChangeLanguage(): (language: Language) => void {
    const { setLanguage } = useI18n();
    const { api, account, setAccount } = useSession();
    return useCallback(
        (language: Language) => {
            setLanguage(language);
            if (account !== null && account.kieli !== language) {
                api.send<Account>("PUT", "/api/v1/oma/kieli", { kieli: language })
                    .then(setAccount)
                    .catch(() => undefined);
            }
        },
        [api, account, setAccount, setLanguage],
    );
}

/** Tarvitseeko käyttäjä aloitusnäkymän: näyttönimi puuttuu tai voimassa olevat säännöt hyväksymättä (sääntö 24). */
export function needsOnboarding(account: Account): boolean {
    const current = account.voimassaOlevaSaantoversio;
    const accepted = account.hyvaksyttySaantoversio;
    return !account.nayttonimi || (current != null && (accepted == null || accepted < current));
}

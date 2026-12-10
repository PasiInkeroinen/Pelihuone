import type { components } from "./schema";

/** Rajapinnan tyypit OpenAPI-kuvauksesta (ADR 0006). */
export type Schemas = components["schemas"];

/** Sivutettu vastaus (rajapinta.md, Paginaatio). */
export interface Page<T> {
    kohteet: T[];
    sivu: number;
    koko: number;
    yhteensa: number;
}

/** Hylkäys tai verkkovirhe. `syy` on rajapinnan sääntövirheen tunnus; verkkovirheellä `verkkovirhe`. */
export class ApiError extends Error {
    constructor(
        readonly status: number,
        readonly syy: string,
        readonly viesti: string,
        readonly tiedot: Record<string, string>,
        readonly retryAfterSeconds: number | null,
    ) {
        super(viesti);
        this.name = "ApiError";
    }
}

/** Rajapintakutsut. Käyttöliittymä kutsuu rajapintaa vain tämän kautta (docs/arkkitehtuuri.md, Konventiot). */
export interface Api {
    get<T>(path: string): Promise<T>;
    send<T>(method: "POST" | "PUT" | "PATCH" | "DELETE", path: string, body?: unknown): Promise<T>;
}

/** Istuntotunnisteen säilö (ADR 0006: localStorage). */
export interface TokenStore {
    get(): string | null;
    set(token: string): void;
    clear(): void;
}

/**
 * Luo HTTP-asiakkaan. Istuntotunniste lähetetään vain /api-poluille otsakkeessa Authorization: Bearer (spec 010 kriteeri 45).
 * @param fetchFn Selaimen fetch tai testien FakeApi.
 * @param tokens Istuntotunnisteen säilö.
 * @param onSessionExpired Kutsutaan, kun rajapinta kertoo istunnon vanhentuneen (kriteeri 9).
 */
export function createHttpApi(fetchFn: typeof fetch, tokens: TokenStore, onSessionExpired: () => void): Api {
    async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
        const headers = new Headers({ Accept: "application/json" });
        const token = tokens.get();
        if (token !== null && path.startsWith("/api/")) {
            headers.set("Authorization", `Bearer ${token}`);
        }

        let payload: BodyInit | undefined;
        if (body instanceof FormData) {
            payload = body;
        } else if (body !== undefined) {
            headers.set("Content-Type", "application/json");
            payload = JSON.stringify(body);
        }

        let response: Response;
        try {
            response = await fetchFn(path, { method, headers, body: payload });
        } catch {
            throw new ApiError(0, "verkkovirhe", "Yhteys ei toimi.", {}, null);
        }

        if (response.status === 204) {
            return undefined as T;
        }

        const text = await response.text();
        const parsed: unknown = text.length > 0 ? JSON.parse(text) : undefined;
        if (response.ok) {
            return parsed as T;
        }

        const error = (parsed ?? {}) as Partial<Schemas["ErrorResponse"]>;
        const syy = typeof error.syy === "string" ? error.syy : response.status >= 500 ? "palvelinvirhe" : "tuntematon";
        if (response.status === 401 && (syy === "istunto-vanhentunut" || syy === "kirjautuminen-puuttuu") && token !== null) {
            tokens.clear();
            onSessionExpired();
        }

        const retryAfter = Number(response.headers.get("Retry-After"));
        throw new ApiError(
            response.status,
            syy,
            typeof error.viesti === "string" ? error.viesti : "",
            (error.tiedot as Record<string, string> | undefined) ?? {},
            Number.isFinite(retryAfter) && retryAfter > 0 ? retryAfter : null,
        );
    }

    return {
        get: <T>(path: string) => request<T>("GET", path),
        send: <T>(method: "POST" | "PUT" | "PATCH" | "DELETE", path: string, body?: unknown) => request<T>(method, path, body),
    };
}

/** Selaimen localStorage-säilö; selain voi kieltää tallennuksen, jolloin istunto elää vain sivun ajan. */
export function createLocalTokenStore(key = "pelihuone.istunto"): TokenStore {
    let memory: string | null = null;
    return {
        get() {
            try {
                return window.localStorage.getItem(key) ?? memory;
            } catch {
                return memory;
            }
        },
        set(token) {
            memory = token;
            try {
                window.localStorage.setItem(key, token);
            } catch {
                // Yksityinen ikkuna tai estetty tallennus: istunto pysyy muistissa.
            }
        },
        clear() {
            memory = null;
            try {
                window.localStorage.removeItem(key);
            } catch {
                // Ei tallennettua.
            }
        },
    };
}

import { useCallback, useEffect, useState, type DependencyList } from "react";
import type { Api } from "./client";
import { ApiError } from "./client";
import { useApi } from "./session";

interface Loaded<T> {
    data: T | undefined;
    error: ApiError | null;
    loading: boolean;
    reload(): void;
}

/**
 * Hakee näkymän tiedot rajapinnasta. Virhe ei kaada sovellusta, vaan näkymä näyttää sen ja tarjoaa uuden yrityksen (spec 010 kriteeri 8).
 * @param load Haku.
 * @param deps Riippuvuudet; muutos hakee uudelleen.
 */
export function useLoad<T>(load: (api: Api) => Promise<T>, deps: DependencyList): Loaded<T> {
    const api = useApi();
    const [data, setData] = useState<T>();
    const [error, setError] = useState<ApiError | null>(null);
    const [loading, setLoading] = useState(true);
    const [round, setRound] = useState(0);

    useEffect(() => {
        let active = true;
        setLoading(true);
        load(api)
            .then((value) => {
                if (active) {
                    setData(value);
                    setError(null);
                }
            })
            .catch((reason: unknown) => {
                if (active) setError(reason instanceof ApiError ? reason : new ApiError(0, "verkkovirhe", "", {}, null));
            })
            .finally(() => {
                if (active) setLoading(false);
            });
        return () => {
            active = false;
        };
        // eslint-disable-next-line react-hooks/exhaustive-deps -- kutsuja antaa riippuvuudet
    }, [api, round, ...deps]);

    const reload = useCallback(() => setRound((value) => value + 1), []);
    return { data, error, loading, reload };
}

import { useCallback, useEffect, useState } from "react";
import { ApiError, type Page } from "./client";
import { useApi } from "./session";

interface Paged<T> {
    items: T[];
    total: number;
    loading: boolean;
    error: ApiError | null;
    hasMore: boolean;
    more(): void;
    reload(): void;
}

/**
 * Sivutettu lista (rajapinta.md, Paginaatio). "Näytä lisää" hakee seuraavan sivun ja lisää sen listan loppuun (spec 010 kriteeri 16).
 * @param path Polku ilman sivuparametreja, esim. `/api/v1/tiedotteet`.
 * @param size Sivun koko.
 */
export function usePaged<T>(path: string, size = 20): Paged<T> {
    const api = useApi();
    const [items, setItems] = useState<T[]>([]);
    const [total, setTotal] = useState(0);
    const [page, setPage] = useState(1);
    const [round, setRound] = useState(0);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<ApiError | null>(null);

    useEffect(() => {
        let active = true;
        setLoading(true);
        const separator = path.includes("?") ? "&" : "?";
        api.get<Page<T>>(`${path}${separator}sivu=${page}&koko=${size}`)
            .then((result) => {
                if (!active) return;
                setItems((previous) => (page === 1 ? result.kohteet : [...previous, ...result.kohteet]));
                setTotal(Number(result.yhteensa));
                setError(null);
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
    }, [api, path, page, size, round]);

    const more = useCallback(() => setPage((value) => value + 1), []);
    const reload = useCallback(() => {
        setPage(1);
        setRound((value) => value + 1);
    }, []);

    return { items, total, loading, error, hasMore: items.length < total, more, reload };
}

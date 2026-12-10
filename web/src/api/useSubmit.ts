import { useCallback, useState } from "react";

interface Submit {
    pending: boolean;
    error: unknown;
    run<T>(action: () => Promise<T>): Promise<T | undefined>;
    clear(): void;
}

/** Lomakkeen lähetys: estää tuplalähetyksen ja säilyttää hylkäyksen näytettäväksi; lomakkeen arvot eivät katoa (kriteeri 26). */
export function useSubmit(): Submit {
    const [pending, setPending] = useState(false);
    const [error, setError] = useState<unknown>(null);

    const run = useCallback(async <T>(action: () => Promise<T>) => {
        setPending(true);
        setError(null);
        try {
            return await action();
        } catch (reason) {
            setError(reason);
            return undefined;
        } finally {
            setPending(false);
        }
    }, []);

    return { pending, error, run, clear: () => setError(null) };
}

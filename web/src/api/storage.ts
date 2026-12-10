/** Selaimen muisti valinnoille (kieli, teema). Virhe ei kaada sovellusta: yksityisessä ikkunassa valinta elää sivun ajan. */
export function readStored(key: string): string | null {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
}

/** Tallentaa valinnan, jos selain sallii. */
export function writeStored(key: string, value: string): void {
    try {
        window.localStorage.setItem(key, value);
    } catch {
        // Tallennus estetty: valinta pysyy vain tämän sivun ajan.
    }
}

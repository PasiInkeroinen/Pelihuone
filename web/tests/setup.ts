import { cleanup } from "@testing-library/react";
import { afterEach, beforeEach, vi } from "vitest";
import { START } from "./FakeApi";
import { viewport } from "./viewport";

function matches(query: string): boolean {
    const minWidth = /min-width:\s*(\d+)px/.exec(query);
    if (minWidth) return viewport.width >= Number(minWidth[1]);
    if (query.includes("prefers-color-scheme: dark")) return viewport.dark;
    return false;
}

Object.defineProperty(window, "matchMedia", {
    writable: true,
    value: (query: string) => ({
        media: query,
        get matches() {
            return matches(query);
        },
        onchange: null,
        addEventListener: () => undefined,
        removeEventListener: () => undefined,
        addListener: () => undefined,
        removeListener: () => undefined,
        dispatchEvent: () => false,
    }),
});

beforeEach(() => {
    // Vain Date on väärennetty: ajastimet toimivat, joten Testing Libraryn odotukset toimivat normaalisti.
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date(START));
    viewport.width = 375;
    viewport.dark = false;
    window.localStorage.clear();
    document.documentElement.className = "";
});

afterEach(() => {
    cleanup();
    vi.useRealTimers();
});

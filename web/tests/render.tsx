import { render, screen as dom } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, useLocation } from "react-router";
import { createLocalTokenStore } from "../src/api/client";
import { App } from "../src/App";
import { FakeApi } from "./FakeApi";
import { viewport } from "./viewport";

/** Kirjautunut käyttäjä spec 001:n tunnuksilla. */
export type Who = "123" | "456" | "900" | null;

interface Options {
    who?: Who;
    api?: FakeApi;
    width?: number;
    dark?: boolean;
    language?: "fi" | "en";
}

/** Näyttää nykyisen osoitteen testille. */
function LocationProbe() {
    const location = useLocation();
    return <output data-testid="sijainti">{location.pathname + location.search}</output>;
}

/**
 * Renderöi koko sovelluksen osoitteessa `path` FakeApi:a vasten. Istunto on selaimen muistissa kuten oikeasti (ADR 0006).
 */
export function renderApp(path: string, options: Options = {}) {
    const api = options.api ?? new FakeApi();
    if (options.who) window.localStorage.setItem("pelihuone.istunto", `istunto-${options.who}`);
    if (options.language) window.localStorage.setItem("pelihuone.kieli", options.language);
    if (options.width !== undefined) viewport.width = options.width;
    if (options.dark !== undefined) viewport.dark = options.dark;

    const user = userEvent.setup();
    const result = render(
        <MemoryRouter initialEntries={[path]}>
            <App fetchFn={api.fetch} tokens={createLocalTokenStore()} />
            <LocationProbe />
        </MemoryRouter>,
    );
    return { api, user, ...result };
}

/** Nykyinen osoite. */
export function currentPath(): string {
    return dom.getByTestId("sijainti").textContent ?? "";
}

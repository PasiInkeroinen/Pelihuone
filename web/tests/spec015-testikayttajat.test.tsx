import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { FakeApi } from "./FakeApi";
import { currentPath, renderApp } from "./render";

function withTestAccounts(): FakeApi {
    const api = new FakeApi();
    api.testAccounts = [
        { tunnus: "opiskelija", nayttonimi: "Testiopiskelija", rooli: "opiskelija" },
        { tunnus: "admin", nayttonimi: "Testiadmin", rooli: "admin" },
    ];
    return api;
}

describe("spec 015", () => {
    it("kriteeri 9: kirjautumisnäkymä näyttää testikäyttäjät, ja painike kirjaa sisään ja palaa näkymään, josta tultiin", async () => {
        const { api, user } = renderApp("/kirjaudu?paluu=%2Fomat", { api: withTestAccounts() });

        expect(await screen.findByRole("heading", { level: 2, name: "Testikäyttäjät" })).toBeTruthy();
        await user.click(screen.getByRole("button", { name: "Testiopiskelija (Opiskelija)" }));

        await waitFor(() => expect(currentPath()).toBe("/omat"));
        expect(api.calls("POST", "/api/v1/kehitys/kirjautuminen")[0]!.body).toEqual({ tunnus: "opiskelija" });
        expect(window.localStorage.getItem("pelihuone.istunto")).toMatch(/^istunto-testi-/);
        expect(await screen.findByRole("heading", { level: 1, name: "Omat varaukset" })).toBeTruthy();
        expect(api.calls("POST", "/api/v1/kirjautuminen")).toHaveLength(0);
    });

    it("kriteeri 9: testiadmin pääsee hallintaan ilman koodia", async () => {
        const { user } = renderApp("/kirjaudu?paluu=%2Fadmin", { api: withTestAccounts() });

        await user.click(await screen.findByRole("button", { name: "Testiadmin (Admin)" }));

        await waitFor(() => expect(currentPath()).toBe("/admin"));
        expect(await screen.findByRole("heading", { level: 1, name: "Yleiskuva" })).toBeTruthy();
    });

    it("kriteeri 9: kun rajapinta vastaa 404, testikäyttäjiä ei näy", async () => {
        const { api } = renderApp("/kirjaudu");

        await screen.findByLabelText("Sähköposti");
        await waitFor(() => expect(api.calls("GET", "/api/v1/kehitys/testikayttajat")).toHaveLength(1));
        expect(screen.queryByRole("heading", { name: "Testikäyttäjät" })).toBeNull();
        expect(screen.queryByRole("alert")).toBeNull();
    });
});

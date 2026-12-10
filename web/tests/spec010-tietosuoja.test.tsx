import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { createHttpApi } from "../src/api/client";
import { FakeApi, local, START, USER_123, USER_456 } from "./FakeApi";
import { renderApp, type Who } from "./render";

const minute = 60_000;

/** Tila, jossa näkyy nimiä, varauksia, palautetta ja käyttäjiä. */
function populated(): FakeApi {
    const api = new FakeApi();
    api.addBooking("PC-2", USER_123, START - 30 * minute, local("2027-01-11", "10:00"));
    api.addBooking("PC-4", USER_456, local("2027-01-11", "12:00"), local("2027-01-11", "13:00"));
    api.addBooking("PC-1", USER_123, local("2027-01-11", "10:00"), local("2027-01-11", "11:00"));
    api.faultReports.push({ id: "v1", pelipiste: "PC-5", kuvaus: "Rikki.", ilmoittaja: "Pelaaja 123", luotu: "2027-01-07T11:45:00Z" });
    api.gameRequests.push({ id: "t1", peli: "Tekken 8", perustelu: "Turnaukset.", toivoja: "Pelaaja 123", luotu: "2027-01-06T10:00:00Z" });
    api.suspensions.push({ id: "e1", kayttaja: USER_456, alku: START, loppu: START + 24 * 60 * minute, syy: "Testi" });
    return api;
}

const views: [string, Who][] = [
    ["/", "123"],
    ["/", null],
    ["/paiva/2027-01-11", "900"],
    ["/omat", "123"],
    ["/oma", "123"],
    ["/toiveet", "123"],
    ["/admin/kayttajat", "900"],
    ["/admin/palaute", "900"],
    ["/admin", "900"],
];

const secrets = ["@", "istunto-", "123456", "pelaaja123", "admin900"];

describe("spec 010", () => {
    it.each(views)("kriteeri 43: näkymä %s ei näytä sähköpostiosoitetta, koodia eikä istuntotunnistetta", async (path, who) => {
        renderApp(path, { who, api: populated() });
        await screen.findByRole("heading", { level: 1 });
        await waitFor(() => expect(screen.queryAllByText("Ladataan…")).toHaveLength(0));

        for (const secret of secrets) expect(document.body.textContent).not.toContain(secret);
    });

    it("kriteeri 43: kirjautumisessa osoite on vain kirjautumislomakkeen kentässä ja koodi vain koodikentässä", async () => {
        const { user } = renderApp("/kirjaudu");
        await user.type(await screen.findByLabelText("Sähköposti"), "pelaaja123@edu.xamk.fi");
        await user.click(screen.getByRole("button", { name: "Lähetä koodi" }));
        await user.type(await screen.findByLabelText("Kirjautumiskoodi"), "123456");

        for (const secret of secrets) expect(document.body.textContent).not.toContain(secret);
        await user.click(screen.getByRole("button", { name: "Kirjaudu" }));
        await screen.findByRole("heading", { level: 1, name: "Vapaana nyt" });
        for (const secret of secrets) expect(document.body.textContent).not.toContain(secret);
    });

    const hostile = "<script>window.__xss = 1</script><b>lihava</b>\nToinen rivi";

    const contentViews: [string, string, Who, (api: FakeApi) => void][] = [
        ["tiedote", "/tiedotteet", null, (api) => api.addNews("Otsikko", hostile, START)],
        ["säännöt", "/tila", null, (api) => (api.saannot = { versio: 1, teksti: hostile, sijainti: null, discord: null })],
        ["pelin kuvaus", "/pelit", null, (api) => api.games.push({ id: "p1", nimi: "Peli", kuvaus: hostile, asennukset: [] })],
        [
            "pelitoive",
            "/toiveet",
            "123",
            (api) =>
                api.gameRequests.push({
                    id: "t1",
                    peli: "Peli",
                    perustelu: hostile,
                    toivoja: "Pelaaja 123",
                    luotu: "2027-01-06T10:00:00Z",
                }),
        ],
        [
            "vikailmoitus",
            "/admin/palaute",
            "900",
            (api) =>
                api.faultReports.push({
                    id: "v1",
                    pelipiste: "PC-1",
                    kuvaus: hostile,
                    ilmoittaja: "Pelaaja 123",
                    luotu: "2027-01-07T11:45:00Z",
                }),
        ],
        [
            "tapahtuman kuvaus",
            "/tapahtumat",
            null,
            (api) => api.addEvent("Ilta", local("2027-01-12", "14:00"), local("2027-01-12", "16:00"), hostile),
        ],
    ];

    it.each(contentViews)(
        "kriteeri 44: %s näytetään tekstinä: script ei suoritu, <b> näkyy merkkeinä ja rivinvaihdot säilyvät",
        async (_name, path, who, seed) => {
            const api = new FakeApi();
            seed(api);
            const { container } = renderApp(path, { who, api });

            const paragraph = await screen.findByText(
                (_, element) => element?.tagName === "P" && (element.textContent ?? "").includes("<b>lihava</b>"),
            );
            expect(paragraph.textContent).toContain("<script>window.__xss = 1</script><b>lihava</b>\nToinen rivi");
            expect(paragraph.className).toContain("whitespace-pre-line");
            expect(container.querySelector("main b")).toBeNull();
            expect(container.querySelector("main script")).toBeNull();
            expect((window as unknown as { __xss?: number }).__xss).toBeUndefined();
        },
    );

    it("kriteeri 45: istuntotunniste lähetetään vain /api-pyynnöissä otsakkeessa Authorization: Bearer", async () => {
        const seen: { path: string; authorization: string | null }[] = [];
        const recording: typeof fetch = async (input, init) => {
            seen.push({ path: String(input), authorization: new Headers(init?.headers).get("Authorization") });
            return new Response("{}", { status: 200 });
        };
        const client = createHttpApi(recording, { get: () => "salainen", set: () => undefined, clear: () => undefined }, () => undefined);

        await client.get("/api/v1/oma");
        await client.get("/fonts/commissioner-400-latin.woff2");
        await client.get("https://muu.example/api/v1/oma");

        expect(seen).toEqual([
            { path: "/api/v1/oma", authorization: "Bearer salainen" },
            { path: "/fonts/commissioner-400-latin.woff2", authorization: null },
            { path: "https://muu.example/api/v1/oma", authorization: null },
        ]);
    });

    it("kriteeri 45: sovelluksen jokainen kirjautunut pyyntö kulkee /api-polulle Bearer-otsakkeella, eikä tunnistetta ole osoitteessa", async () => {
        const { api } = renderApp("/omat", { who: "123", api: populated() });
        await screen.findByRole("heading", { level: 3, name: "PC-1" });

        expect(api.requests.length).toBeGreaterThan(0);
        for (const request of api.requests) {
            expect(request.path.startsWith("/api/")).toBe(true);
            expect(request.authorization).toBe("Bearer istunto-123");
            expect(request.path).not.toContain("istunto-123");
        }
    });

    const formViews: [string, Who][] = [
        ["/kirjaudu", null],
        ["/aloitus", "456"],
        ["/oma", "123"],
        ["/toiveet", "123"],
        ["/vikailmoitus", "123"],
        ["/admin", "900"],
        ["/admin/tapahtumat", "900"],
        ["/admin/pelipisteet", "900"],
        ["/admin/asetukset", "900"],
        ["/admin/kayttajat", "900"],
        ["/admin/sisalto", "900"],
    ];

    it.each(formViews)("kriteeri 46: näkymän %s jokaisella lomakekentällä on nimiö", async (path, who) => {
        const { container } = renderApp(path, { who, api: populated() });
        await screen.findByRole("heading", { level: 1 });
        await waitFor(() => expect(screen.queryAllByText("Ladataan…")).toHaveLength(0));

        const fields = [
            ...container.querySelectorAll<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>("input, select, textarea"),
        ];
        expect(fields.length).toBeGreaterThan(0);
        for (const field of fields) {
            const named = (field.labels?.length ?? 0) > 0 || field.getAttribute("aria-label") || field.getAttribute("aria-labelledby");
            expect(named, `${field.outerHTML} ilman nimiötä`).toBeTruthy();
        }
    });

    it("kriteeri 46: varauksen peruminen toimii näppäimistöllä: sarkain, Enter ja Esc", async () => {
        const api = new FakeApi();
        const booking = api.addBooking("PC-4", USER_123, local("2027-01-11", "10:00"), local("2027-01-11", "11:00"));
        const { user } = renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-4" });
        const cancel = screen.getByRole("button", { name: "Peru varaus" });

        for (let step = 0; step < 60 && document.activeElement !== cancel; step++) await user.tab();
        expect(document.activeElement).toBe(cancel);

        await user.keyboard("{Enter}");
        const dialog = screen.getByRole("dialog");
        expect(document.activeElement).toBe(within(dialog).getByRole("button", { name: "Peru varaus" }));
        await user.keyboard("{Escape}");
        expect(screen.queryByRole("dialog")).toBeNull();

        cancel.focus();
        await user.keyboard("{Enter}");
        await user.keyboard("{Enter}");
        await waitFor(() => expect(api.calls("DELETE", `/api/v1/varaukset/${booking.id}`)).toHaveLength(1));
    });

    it("kriteeri 46: kirjautuminen toimii näppäimistöllä", async () => {
        const { api } = renderApp("/kirjaudu");
        const user = userEvent.setup();
        const email = await screen.findByLabelText("Sähköposti");

        for (let step = 0; step < 60 && document.activeElement !== email; step++) await user.tab();
        expect(document.activeElement).toBe(email);
        await user.keyboard("pelaaja123@edu.xamk.fi{Enter}");
        const code = await screen.findByLabelText("Kirjautumiskoodi");
        code.focus();
        await user.keyboard("123456{Enter}");

        await waitFor(() => expect(api.calls("POST", "/api/v1/kirjautuminen")).toHaveLength(1));
    });

    it("kriteeri 46: pisteen tila kerrotaan tekstinä, ei pelkkänä värinä", async () => {
        const api = populated();
        api.stations.find((station) => station.tunnus === "PC-5")!.tila = "huollossa";
        renderApp("/", { api });
        await screen.findByRole("heading", { level: 2, name: "SWITCH" });

        for (const card of screen.getAllByRole("article")) {
            expect(within(card).queryAllByText(/^(Vapaa|Varattu|Huollossa|Suljettu)$/).length).toBeGreaterThan(0);
        }
        for (const icon of document.querySelectorAll(".icon")) expect(icon.getAttribute("aria-hidden")).toBe("true");
    });
});

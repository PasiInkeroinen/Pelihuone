import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { freeParts, nudge, toggleSlot, type Block } from "../src/components/daySlots";
import { FakeApi, local, START, USER_123, USER_456 } from "./FakeApi";
import { currentPath, renderApp } from "./render";

const minute = 60_000;
const at = (clock: string) => local("2027-01-12", clock);

function cell(name: string): HTMLButtonElement {
    return screen.getByRole("button", { name }) as HTMLButtonElement;
}

/** Kesto paneelin tietorivillä, jossa kesto ja kiintiö ovat peräkkäin. */
function duration(text: string): RegExp {
    return new RegExp(`^Kesto ${text}( ·|$)`);
}

function panel(): HTMLElement {
    return screen.getByRole("region", { name: "Valittu aika" });
}

describe("spec 010", () => {
    describe("tuntiruudukon valinta", () => {
        const slot = { start: at("10:00"), end: at("11:00") };
        const booked: Block[] = [{ kind: "busy", start: at("10:00"), end: at("10:30"), name: null, bookingId: null }];

        it("kriteeri 48: lohkon vapaa osa jättää varatun ja menneen ajan pois", () => {
            expect(freeParts(slot, booked, 0)).toEqual([{ start: at("10:30"), end: at("11:00") }]);
            expect(freeParts(slot, [], at("10:15"))).toEqual([{ start: at("10:15"), end: at("11:00") }]);
            expect(freeParts(slot, [{ kind: "event", start: at("09:00"), end: at("12:00"), name: "Ilta", bookingId: null }], 0)).toEqual(
                [],
            );
        });

        it("kriteeri 24: napautus valitsee, viereinen jatkaa, reuna lyhentää ja ainoa poistaa valinnan", () => {
            const next = { start: at("11:00"), end: at("12:00") };
            const first = toggleSlot(null, "PC-4", slot, [], 0);
            const extended = toggleSlot(first, "PC-4", next, [], 0);
            const shortened = toggleSlot(extended, "PC-4", slot, [], 0);

            expect(first).toEqual({ station: "PC-4", start: at("10:00"), end: at("11:00") });
            expect(extended).toEqual({ station: "PC-4", start: at("10:00"), end: at("12:00") });
            expect(shortened).toEqual({ station: "PC-4", start: at("11:00"), end: at("12:00") });
            expect(toggleSlot(shortened, "PC-4", next, [], 0)).toBeNull();
            expect(toggleSlot(first, "PC-1", next, [], 0)).toEqual({ station: "PC-1", start: at("11:00"), end: at("12:00") });
        });

        it("kriteeri 48: väli ei jatku varatun ajan yli, vaan napautus aloittaa uuden valinnan", () => {
            const before = { start: at("09:00"), end: at("10:00") };
            const first = toggleSlot(null, "PC-4", before, booked, 0);

            expect(toggleSlot(first, "PC-4", slot, booked, 0)).toEqual({ station: "PC-4", start: at("10:30"), end: at("11:00") });
        });

        it("kriteeri 47: alkua ja loppua siirretään aikayksikön verran, ja alku pysyy ennen loppua", () => {
            const selection = { station: "PC-4", start: at("10:00"), end: at("11:00") };

            expect(nudge(selection, "start", 1, 15)).toEqual({ ...selection, start: at("10:15") });
            expect(nudge(selection, "end", 2, 15)).toEqual({ ...selection, end: at("11:30") });
            expect(nudge(selection, "start", 4, 15)).toEqual(selection);
        });
    });

    it("kriteeri 12: tuntiruudukko näyttää tunnit, varatut välit, tapahtumat, huollon ja nykyhetken oikeilla kohdillaan", async () => {
        const api = new FakeApi();
        api.addBooking("PC-4", USER_123, local("2027-01-11", "10:00"), local("2027-01-11", "11:00"));
        api.addEvent("Turnaus", local("2027-01-11", "14:00"), local("2027-01-11", "16:00"));
        api.stations.find((station) => station.tunnus === "PC-5")!.tila = "huollossa";
        const { container } = renderApp("/paiva/2027-01-11", { api, width: 1280 });

        const grid = await screen.findByRole("list", { name: "Päivän tuntiruudukko" });
        expect(within(grid).getAllByRole("listitem")).toHaveLength(8);
        expect(screen.getByText("Auki 7.00–16.00")).toBeTruthy();
        expect(container.textContent).toContain("07080910111213");

        const pc4 = within(grid).getByText("PC-4").closest("li")!;
        const booking = within(pc4).getByText("Varattu 10.00–11.00");
        expect(booking.style.left).toMatch(/^33\.33/);
        expect(booking.style.width).toMatch(/^11\.1/);
        expect(within(pc4).getByText("Turnaus 14.00–16.00")).toBeTruthy();
        expect(within(within(grid).getByText("PC-5").closest("li")!).getByText("Huollossa")).toBeTruthy();
        expect(screen.getByText("14.00–16.00 · Turnaus")).toBeTruthy();

        const nowLine = pc4.querySelector<HTMLElement>(".bg-danger");
        expect(nowLine?.style.left).toMatch(/^11\.1/);
    });

    it("kriteeri 12: päivä valitaan viikon päivistä, viikko vaihtuu painikkeilla, ja suljettu päivä näyttää Suljettu", async () => {
        const { user } = renderApp("/paiva/2027-01-11");

        const week = await screen.findByRole("navigation", { name: "Viikon päivät" });
        expect(within(week).getByRole("button", { name: "ma 11.1.2027" }).getAttribute("aria-pressed")).toBe("true");
        expect(screen.queryByRole("textbox")).toBeNull();
        expect(document.querySelector('input[type="date"]')).toBeNull();

        await user.click(within(week).getByRole("button", { name: "la 16.1.2027" }));
        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-16"));
        expect((await screen.findAllByText("Suljettu")).length).toBeGreaterThan(0);

        await user.click(within(week).getByRole("button", { name: "Seuraava viikko" }));
        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-23"));
        await user.click(within(week).getByRole("button", { name: "Edellinen viikko" }));
        await user.click(within(week).getByRole("button", { name: "ke 13.1.2027" }));
        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-13"));
        expect(await screen.findByText("Auki 7.00–16.00")).toBeTruthy();
    });

    it("kriteeri 24: tunnin napautus valitsee, viereinen jatkaa, Varaa lähettää pyynnön aikavyöhykkeen kanssa, ja varaus näkyy ruudukossa ja omissa", async () => {
        const { api, user } = renderApp("/paiva/2027-01-12", { who: "123", width: 1280 });

        await user.click(await screen.findByRole("button", { name: "PC-4 10.00–11.00, vapaa" }));
        expect(cell("PC-4 10.00–11.00, vapaa").getAttribute("aria-pressed")).toBe("true");
        expect(within(panel()).getByText("PC-4 · ti 12.1.2027")).toBeTruthy();
        expect(within(panel()).getByText(duration("1 h"))).toBeTruthy();

        await user.click(cell("PC-4 11.00–12.00, vapaa"));
        expect(within(panel()).getByText(duration("2 h"))).toBeTruthy();
        expect(screen.getByText("Valittu 10.00–12.00")).toBeTruthy();

        await user.click(within(panel()).getByRole("button", { name: "Varaa PC-4 10.00–12.00" }));

        expect(await screen.findByText("Varattu: PC-4 10.00–12.00.")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/varaukset")[0]!.body).toEqual({
            pelipiste: "PC-4",
            alku: "2027-01-12T10:00:00+02:00",
            loppu: "2027-01-12T12:00:00+02:00",
            kayttotapa: null,
        });
        expect(await screen.findByRole("link", { name: "Varattu 10.00–12.00 · Pelaaja 123" })).toBeTruthy();
        expect(screen.queryByRole("region", { name: "Valittu aika" })).toBeNull();

        await user.click(screen.getByRole("link", { name: "Omat varaukset" }));
        expect(await screen.findByText("ti 12.1.2027 · klo 10.00–12.00 (2 h)")).toBeTruthy();
    });

    it("kriteeri 24: reunimmaisen tunnin napautus lyhentää valintaa, ja ainoan poistaa sen", async () => {
        const { user } = renderApp("/paiva/2027-01-12", { who: "123", width: 1280 });

        await user.click(await screen.findByRole("button", { name: "PC-2 9.00–10.00, vapaa" }));
        await user.click(cell("PC-2 10.00–11.00, vapaa"));
        await user.click(cell("PC-2 9.00–10.00, vapaa"));
        expect(screen.getByText("Valittu 10.00–11.00")).toBeTruthy();

        await user.click(cell("PC-2 10.00–11.00, vapaa"));
        expect(screen.queryByRole("region", { name: "Valittu aika" })).toBeNull();
    });

    it("kriteeri 24: vierailija näkee ruudukon, mutta tunnit eivät ole painikkeita", async () => {
        renderApp("/paiva/2027-01-12", { width: 1280 });

        await screen.findByRole("list", { name: "Päivän tuntiruudukko" });
        expect(screen.queryAllByRole("button", { name: /, vapaa$/ })).toHaveLength(0);
        expect(screen.getByRole("link", { name: "Kirjaudu varataksesi" }).getAttribute("href")).toBe(
            "/kirjaudu?paluu=%2Fpaiva%2F2027-01-12",
        );
    });

    it("kriteeri 24: käyttäjä ilman näyttönimeä tai hyväksyntää ohjataan paneelista aloitukseen", async () => {
        const { user } = renderApp("/paiva/2027-01-12", { who: "456" });

        await user.click(await screen.findByRole("button", { name: "PC-1 10.00–11.00, vapaa" }));

        expect(within(panel()).getByRole("link", { name: "Aseta näyttönimi ja hyväksy säännöt" }).getAttribute("href")).toBe(
            "/aloitus?paluu=%2Fpaiva%2F2027-01-12",
        );
        expect(within(panel()).queryByRole("button", { name: /^Varaa/ })).toBeNull();
    });

    it("kriteeri 25: Switchille käyttötapa on pakollinen valinta, muilla pisteillä kenttää ei ole", async () => {
        const { api, user } = renderApp("/paiva/2027-01-12?piste=SWITCH", { who: "123" });

        await user.click(await screen.findByRole("button", { name: "SWITCH 12.00–13.00, vapaa" }));
        const book = within(panel()).getByRole("button", { name: "Varaa SWITCH 12.00–13.00" }) as HTMLButtonElement;
        expect(book.disabled).toBe(true);

        await user.click(within(within(panel()).getByRole("group", { name: "Switchin käyttötapa" })).getByLabelText("TV"));
        expect(book.disabled).toBe(false);
        await user.click(book);
        await waitFor(() => expect(api.calls("POST", "/api/v1/varaukset")).toHaveLength(1));
        expect((api.calls("POST", "/api/v1/varaukset")[0]!.body as { kayttotapa: string }).kayttotapa).toBe("tv");

        await user.click(screen.getByRole("button", { name: "PC-1" }));
        await user.click(await screen.findByRole("button", { name: "PC-1 12.00–13.00, vapaa" }));
        expect(within(panel()).queryByRole("group", { name: "Switchin käyttötapa" })).toBeNull();
    });

    it("kriteeri 26: hylkäys näytetään valinnan kohdalla, ja valinta säilyy", async () => {
        const api = new FakeApi();
        api.reject("POST", "/api/v1/varaukset", 422, "liian-pitka");
        api.reject("POST", "/api/v1/varaukset", 409, "paivakiintio-taynna");
        const { user } = renderApp("/paiva/2027-01-12?piste=PC-3", { who: "123", api });

        await user.click(await screen.findByRole("button", { name: "PC-3 9.00–10.00, vapaa" }));
        for (const next of ["10.00–11.00", "11.00–12.00", "12.00–13.00", "13.00–14.00"]) await user.click(cell(`PC-3 ${next}, vapaa`));
        await user.click(within(panel()).getByRole("button", { name: "Varaa PC-3 9.00–14.00" }));

        expect((await within(panel()).findByRole("alert")).textContent).toContain("Varaus on liian pitkä.");
        expect(within(panel()).getByText(duration("5 h"))).toBeTruthy();

        await user.click(within(panel()).getByRole("button", { name: "Varaa PC-3 9.00–14.00" }));
        await waitFor(() => expect(within(panel()).getByRole("alert").textContent).toContain("Päivän kiintiö on täynnä."));
        expect(currentPath()).toBe("/paiva/2027-01-12?piste=PC-3");
    });

    it("kriteeri 47: alkua ja loppua siirretään aikayksikön verran, ja paneeli näyttää käytetyn ajan", async () => {
        const { api, user } = renderApp("/paiva/2027-01-12?piste=PC-4", { who: "123" });

        await user.click(await screen.findByRole("button", { name: "PC-4 10.00–11.00, vapaa" }));
        await user.click(within(panel()).getByRole("button", { name: "Alku 15 min myöhemmin" }));
        await user.click(within(panel()).getByRole("button", { name: "Loppu 15 min myöhemmin" }));
        await user.click(within(panel()).getByRole("button", { name: "Loppu 15 min myöhemmin" }));

        expect(within(panel()).getByText("10.15")).toBeTruthy();
        expect(within(panel()).getByText("11.30")).toBeTruthy();
        expect(await within(panel()).findByText("Kesto 1 h 15 min · kiintiöstä jäljellä 4 h / 4 h")).toBeTruthy();
        expect(within(panel()).queryByRole("textbox")).toBeNull();
        expect(panel().querySelector('input[type="time"]')).toBeNull();

        await user.click(within(panel()).getByRole("button", { name: "Varaa PC-4 10.15–11.30" }));
        await waitFor(() => expect(api.calls("POST", "/api/v1/varaukset")).toHaveLength(1));
        expect(api.calls("POST", "/api/v1/varaukset")[0]!.body).toMatchObject({
            alku: "2027-01-12T10:15:00+02:00",
            loppu: "2027-01-12T11:30:00+02:00",
        });
    });

    it("kriteeri 47: ennen asetuksia ±-painikkeet ovat pois käytöstä, mutta valinnan voi varata", async () => {
        const api = new FakeApi();
        api.fail("GET", "/api/v1/asetukset", 500);
        const { user } = renderApp("/paiva/2027-01-12?piste=PC-4", { who: "123", api });

        await user.click(await screen.findByRole("button", { name: "PC-4 10.00–11.00, vapaa" }));
        expect((within(panel()).getByRole("button", { name: "Alku … min myöhemmin" }) as HTMLButtonElement).disabled).toBe(true);
        expect((within(panel()).getByRole("button", { name: "Loppu … min aiemmin" }) as HTMLButtonElement).disabled).toBe(true);

        await user.click(within(panel()).getByRole("button", { name: "Varaa PC-4 10.00–11.00" }));
        await waitFor(() => expect(api.calls("POST", "/api/v1/varaukset")).toHaveLength(1));
    });

    it("kriteeri 47: paneeli ei peitä valittua tuntia: tunti vieritetään paneelin yläpuolelle", async () => {
        // jsdom ei laske asettelua, joten testi antaa paneelille ja valitulle tunnille sijainnit kuten selain 800 px korkealla näytöllä.
        const rect = (top: number, height: number) =>
            ({ top, bottom: top + height, height, left: 0, right: 0, width: 0, x: 0, y: top }) as DOMRect;
        vi.spyOn(HTMLElement.prototype, "getBoundingClientRect").mockImplementation(function (this: HTMLElement) {
            if (this.getAttribute("aria-label") === "Valittu aika") return rect(640, 140);
            if (this.hasAttribute("data-slot")) return rect(700, 64);
            return rect(0, 0);
        });
        const scrollBy = vi.spyOn(window, "scrollBy").mockImplementation(() => undefined);
        const { user } = renderApp("/paiva/2027-01-12", { who: "123", width: 1280 });

        await user.click(await screen.findByRole("button", { name: "SWITCH 10.00–11.00, vapaa" }));

        await waitFor(() => expect(scrollBy).toHaveBeenCalledWith({ top: 700 + 64 - 640 + 8, behavior: "smooth" }));
        vi.restoreAllMocks();
    });

    it("kriteeri 48: varattu, tapahtuman, huollon tai mennyt tunti ei ole valittavissa; osittain varatusta ja kuluvasta tunnista valitaan vapaa osa", async () => {
        vi.setSystemTime(new Date(START + 5 * minute));
        const api = new FakeApi();
        api.addBooking("PC-1", USER_456, local("2027-01-11", "10:00"), local("2027-01-11", "10:30"));
        api.addBooking("PC-2", USER_456, local("2027-01-11", "12:00"), local("2027-01-11", "13:00"));
        api.addEvent("Turnaus", local("2027-01-11", "14:00"), local("2027-01-11", "16:00"));
        api.stations.find((station) => station.tunnus === "PC-5")!.tila = "huollossa";
        const { user } = renderApp("/paiva/2027-01-11", { who: "123", api, width: 1280 });

        expect((await screen.findByRole("button", { name: "PC-1 7.00–8.00, mennyt" })).hasAttribute("disabled")).toBe(true);
        expect(cell("PC-2 12.00–13.00, varattu").disabled).toBe(true);
        expect(cell("PC-3 14.00–15.00, varattu").disabled).toBe(true);
        expect(cell("PC-5 9.00–10.00, huollossa").disabled).toBe(true);

        await user.click(cell("PC-1 8.00–9.00, osittain vapaa"));
        expect(screen.getByText("Valittu 8.15–9.00")).toBeTruthy();

        await user.click(cell("PC-1 10.00–11.00, osittain vapaa"));
        expect(screen.getByText("Valittu 10.30–11.00")).toBeTruthy();
    });

    it("kriteeri 48: aikaisin valittava hetki tulee rajapinnasta (aikaisinAlku) eikä selaimen kellosta", async () => {
        // Selaimen kello 8.05 pyöristyisi 8.15:een, mutta rajapinta sanoo 8.45.
        vi.setSystemTime(new Date(START + 5 * minute));
        const later = new FakeApi();
        later.aikaisinAlku = local("2027-01-11", "08:45");
        const first = renderApp("/paiva/2027-01-11", { who: "123", api: later, width: 1280 });

        await first.user.click(await screen.findByRole("button", { name: "PC-1 8.00–9.00, osittain vapaa" }));
        expect(screen.getByText("Valittu 8.45–9.00")).toBeTruthy();
        first.unmount();

        // Selaimen kello on 20 min edellä palvelinta: rajapinnan 8.00 ratkaisee, eikä tunti 8–9 ole osittain mennyt.
        vi.setSystemTime(new Date(START + 20 * minute));
        const earlier = new FakeApi();
        earlier.aikaisinAlku = local("2027-01-11", "08:00");
        const second = renderApp("/paiva/2027-01-11", { who: "123", api: earlier, width: 1280 });

        await second.user.click(await screen.findByRole("button", { name: "PC-1 8.00–9.00, vapaa" }));
        expect(screen.getByText("Valittu 8.00–9.00")).toBeTruthy();
    });

    it("kriteeri 49: kapealla näytöllä piste kerrallaan ja tunnit allekkain; valittu piste säilyy osoitteessa", async () => {
        const first = renderApp("/paiva/2027-01-12", { width: 375 });

        const stations = await screen.findByRole("group", { name: "Pelipiste" });
        expect(within(stations).getAllByRole("button")).toHaveLength(8);
        expect(within(stations).getByRole("button", { name: "PC-1" }).getAttribute("aria-pressed")).toBe("true");
        const hours = screen.getByRole("list", { name: "Pisteen PC-1 tunnit" });
        expect(within(hours).getAllByRole("listitem")).toHaveLength(9);
        expect(within(hours).getByText("7.00")).toBeTruthy();
        expect(screen.queryByRole("list", { name: "Päivän tuntiruudukko" })).toBeNull();

        await first.user.click(within(stations).getByRole("button", { name: "PS5" }));
        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-12?piste=PS5"));
        expect(screen.getByRole("list", { name: "Pisteen PS5 tunnit" })).toBeTruthy();
        first.unmount();

        renderApp("/paiva/2027-01-12?piste=PS5", { width: 1280 });
        expect(await screen.findByRole("list", { name: "Päivän tuntiruudukko" })).toBeTruthy();
        expect(screen.queryByRole("group", { name: "Pelipiste" })).toBeNull();
    });

    it("kriteeri 49: Vapaana nyt -näkymän Varaa vie päivän ruudukkoon piste valittuna", async () => {
        const { user } = renderApp("/", { who: "123" });

        const card = (await screen.findByRole("heading", { level: 2, name: "PC-3" })).closest("article")!;
        await user.click(within(card).getByRole("link", { name: "Varaa" }));

        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-11?piste=PC-3"));
        expect(await screen.findByRole("list", { name: "Pisteen PC-3 tunnit" })).toBeTruthy();
    });

    it("kriteeri 46: tunnin voi valita ja varata näppäimistöllä", async () => {
        const { api, user } = renderApp("/paiva/2027-01-12?piste=PC-6", { who: "123" });
        const target = await screen.findByRole("button", { name: "PC-6 13.00–14.00, vapaa" });

        for (let step = 0; step < 80 && document.activeElement !== target; step++) await user.tab();
        expect(document.activeElement).toBe(target);
        await user.keyboard("{Enter}");
        const book = within(panel()).getByRole("button", { name: "Varaa PC-6 13.00–14.00" });
        book.focus();
        await user.keyboard("{Enter}");

        await waitFor(() => expect(api.calls("POST", "/api/v1/varaukset")).toHaveLength(1));
        expect(api.bookings.some((booking) => booking.kayttaja === USER_123 && booking.pelipiste === "PC-6")).toBe(true);
    });
});

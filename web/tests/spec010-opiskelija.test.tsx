import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { FakeApi, local, START, USER_123 } from "./FakeApi";
import { renderApp } from "./render";

const minute = 60_000;

function bookingCard(text: string): HTMLElement {
    return screen.getByRole("heading", { level: 3, name: text }).closest("article")!;
}

describe("spec 010", () => {
    function withBookings(): FakeApi {
        const api = new FakeApi();
        api.addBooking("PC-2", USER_123, local("2027-01-11", "07:30"), local("2027-01-11", "09:00"));
        api.addBooking("PC-4", USER_123, local("2027-01-11", "10:00"), local("2027-01-11", "11:00"));
        return api;
    }

    it("kriteeri 27: omat varaukset näyttää tulevat ja käynnissä olevat sekä päivän käytetyn ajan ja jäljellä olevan kiintiön", async () => {
        renderApp("/omat", { who: "123", api: withBookings() });

        expect(await screen.findByText("Käytetty tänään 2 h 30 min · Jäljellä 1 h 30 min / 4 h")).toBeTruthy();
        // Käytetty aika ja varaukset tulevat eri pyynnöistä, joten listaa odotetaan erikseen.
        const running = (await screen.findByRole("heading", { level: 2, name: "Käynnissä nyt" })).parentElement!;
        const upcoming = screen.getByRole("heading", { level: 2, name: "Tulevat varaukset" }).parentElement!;
        expect(within(running).getByText("ma 11.1.2027 · klo 7.30–9.00 (1 h 30 min)")).toBeTruthy();
        expect(within(upcoming).getByText("ma 11.1.2027 · klo 10.00–11.00 (1 h)")).toBeTruthy();
    });

    it("kriteeri 28: alkamattoman varauksen voi perua vahvistuksen jälkeen, ja alkaneella ei ole peru-painiketta", async () => {
        const api = withBookings();
        const { user } = renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-4" });

        expect(within(bookingCard("PC-2")).queryByRole("button", { name: "Peru varaus" })).toBeNull();
        await user.click(within(bookingCard("PC-4")).getByRole("button", { name: "Peru varaus" }));
        const dialog = screen.getByRole("dialog");
        expect(dialog.textContent).toContain("Perutaanko varaus pisteelle PC-4?");
        await user.click(within(dialog).getByRole("button", { name: "Peru varaus" }));

        await waitFor(() => expect(screen.queryByRole("heading", { level: 3, name: "PC-4" })).toBeNull());
        expect(api.calls("DELETE", `/api/v1/varaukset/${api.bookings[1]!.id}`)).toHaveLength(1);
        expect(screen.getByText("Varaus peruttu.")).toBeTruthy();
    });

    it("kriteeri 29: alkamattoman varauksen voi pidentää, ja lista päivittyy", async () => {
        const api = withBookings();
        const { user } = renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-4" });

        await user.click(within(bookingCard("PC-4")).getByRole("button", { name: "Pidennä" }));
        const end = screen.getByLabelText("Uusi päättymisaika") as HTMLInputElement;
        expect(end.value).toBe("11:00");
        await user.clear(end);
        await user.type(end, "11:30");
        await user.click(screen.getByRole("button", { name: "Tallenna pidennys" }));

        await waitFor(() => expect(api.calls("PATCH", `/api/v1/varaukset/${api.bookings[1]!.id}`)).toHaveLength(1));
        expect(api.calls("PATCH", "/api/v1/varaukset/" + api.bookings[1]!.id)[0]!.body).toEqual({
            pelipiste: null,
            alku: null,
            loppu: "2027-01-11T11:30:00+02:00",
            kayttotapa: null,
        });
        expect(await within(bookingCard("PC-4")).findByText("ma 11.1.2027 · klo 10.00–11.30 (1 h 30 min)")).toBeTruthy();
    });

    it("kriteeri 29: alkamattoman varauksen voi siirtää toiselle pisteelle, ja lista päivittyy", async () => {
        const api = withBookings();
        const { user } = renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-4" });

        await user.click(within(bookingCard("PC-4")).getByRole("button", { name: "Siirrä" }));
        const form = screen.getByRole("form", { name: "Siirrä varaus" });
        await waitFor(() => expect(within(form).getAllByRole("option").length).toBeGreaterThan(8));
        await user.selectOptions(within(form).getByLabelText("Pelipiste"), "PC-3");
        await user.click(within(form).getByRole("button", { name: "Tallenna siirto" }));

        await waitFor(() => expect(api.calls("PATCH", `/api/v1/varaukset/${api.bookings[1]!.id}`)).toHaveLength(1));
        expect(api.calls("PATCH", `/api/v1/varaukset/${api.bookings[1]!.id}`)[0]!.body).toEqual({
            pelipiste: "PC-3",
            alku: "2027-01-11T10:00:00+02:00",
            loppu: "2027-01-11T11:00:00+02:00",
            kayttotapa: null,
        });
        expect(await screen.findByRole("heading", { level: 3, name: "PC-3" })).toBeTruthy();
        expect(screen.queryByRole("heading", { level: 3, name: "PC-4" })).toBeNull();
    });

    it("kriteeri 30: käynnissä olevan varauksen voi lopettaa etuajassa, ja uusi loppu näkyy", async () => {
        vi.setSystemTime(new Date(START + 5 * minute));
        const api = withBookings();
        const { user } = renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-2" });

        await user.click(within(bookingCard("PC-2")).getByRole("button", { name: "Lopeta nyt" }));
        await user.click(within(screen.getByRole("dialog")).getByRole("button", { name: "Lopeta nyt" }));

        await waitFor(() => expect(api.calls("POST", `/api/v1/varaukset/${api.bookings[0]!.id}/lopetus`)).toHaveLength(1));
        expect(await within(bookingCard("PC-2")).findByText("ma 11.1.2027 · klo 7.30–8.15 (45 min)")).toBeTruthy();
        expect(within(bookingCard("PC-2")).getByText("Lopetettu etuajassa: 7.30–8.15")).toBeTruthy();
        // spec 003 kriteeri 12: lopetettua ei lopeteta uudelleen, joten painike poistuu.
        expect(within(bookingCard("PC-2")).queryByRole("button", { name: "Lopeta nyt" })).toBeNull();
    });

    it("kriteeri 50: varauksen painikkeet tulevat rajapinnan toiminnoista, kun selaimen kello on palvelimen kelloa edellä", async () => {
        // Selaimen kellon mukaan PC-4 (10.00–11.00) on alkanut ja PC-2 (7.30–9.00) päättynyt, palvelimen kellon (8.00) mukaan ei.
        vi.setSystemTime(new Date(local("2027-01-11", "10:05")));
        const api = withBookings();
        api.serverNow = START;
        renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-4" });

        const pc4 = bookingCard("PC-4");
        expect(within(pc4).getByRole("button", { name: "Peru varaus" })).toBeTruthy();
        expect(within(pc4).getByRole("button", { name: "Siirrä" })).toBeTruthy();
        expect(within(pc4).getByRole("button", { name: "Pidennä" })).toBeTruthy();
        expect(within(pc4).queryByRole("button", { name: "Lopeta nyt" })).toBeNull();
        expect(within(bookingCard("PC-2")).getByRole("button", { name: "Lopeta nyt" })).toBeTruthy();
    });

    it("kriteeri 50: kun palvelimen kello on varauksen alun jälkeen mutta selaimen ei, varauksella on vain lopeta-painike", async () => {
        const api = withBookings();
        api.serverNow = local("2027-01-11", "10:05");
        renderApp("/omat", { who: "123", api });
        await screen.findByRole("heading", { level: 3, name: "PC-4" });

        const pc4 = bookingCard("PC-4");
        expect(within(pc4).getByRole("button", { name: "Lopeta nyt" })).toBeTruthy();
        expect(within(pc4).queryByRole("button", { name: "Peru varaus" })).toBeNull();
        expect(within(pc4).queryByRole("button", { name: "Siirrä" })).toBeNull();
        expect(within(pc4).queryByRole("button", { name: "Pidennä" })).toBeNull();
    });

    it("kriteeri 31: oma tili vaihtaa näyttönimen, tapahtumailmoitukset, kielen ja teeman", async () => {
        const { api, user } = renderApp("/oma", { who: "123" });

        const name = (await screen.findByLabelText("Näyttönimi")) as HTMLInputElement;
        await waitFor(() => expect(name.value).toBe("Pelaaja 123"));
        await user.clear(name);
        await user.type(name, "Pelaaja Uusi");
        await user.click(screen.getByRole("button", { name: "Tallenna" }));
        await waitFor(() => expect(api.calls("PUT", "/api/v1/oma/nayttonimi")[0]?.body).toEqual({ nayttonimi: "Pelaaja Uusi" }));

        const notifications = screen.getByLabelText("Ilmoitukset tapahtumista sähköpostiin") as HTMLInputElement;
        expect(notifications.checked).toBe(true);
        await user.click(notifications);
        await waitFor(() => expect(api.calls("PUT", "/api/v1/oma/ilmoitukset")[0]?.body).toEqual({ tapahtumat: false }));
        await waitFor(() => expect(notifications.checked).toBe(false));

        await user.click(screen.getByRole("button", { name: "Tumma" }));
        expect(document.documentElement.classList.contains("dark")).toBe(true);

        await user.click(screen.getByRole("button", { name: "English" }));
        await waitFor(() => expect(api.calls("PUT", "/api/v1/oma/kieli")[0]?.body).toEqual({ kieli: "en" }));
        expect(await screen.findByRole("heading", { level: 1, name: "My account" })).toBeTruthy();
    });

    it("kriteeri 32: pelitoiveen voi lähettää, ja lista näyttää toiveet toivojan näyttönimellä", async () => {
        const { api, user } = renderApp("/toiveet", { who: "123" });

        await user.type(await screen.findByLabelText("Pelin nimi"), "Tekken 8");
        await user.type(screen.getByLabelText("Perustelu"), "Turnauksiin PS5:lle.");
        await user.click(screen.getByRole("button", { name: "Lähetä toive" }));

        await waitFor(() =>
            expect(api.calls("POST", "/api/v1/pelitoiveet")[0]?.body).toEqual({ peli: "Tekken 8", perustelu: "Turnauksiin PS5:lle." }),
        );
        expect(await screen.findByRole("heading", { level: 3, name: "Tekken 8" })).toBeTruthy();
        expect(screen.getByText("Toivonut: Pelaaja 123")).toBeTruthy();
        expect(screen.getByText("Kiitos! Toive on tallennettu.")).toBeTruthy();
    });

    it("kriteeri 33: vikailmoituksessa piste valitaan listasta, kuvaus kirjoitetaan ja 201 näyttää kuittauksen", async () => {
        const { api, user } = renderApp("/vikailmoitus", { who: "123" });

        const station = (await screen.findByLabelText("Pelipiste")) as HTMLSelectElement;
        await waitFor(() => expect(within(station).getAllByRole("option")).toHaveLength(9));
        await user.selectOptions(station, "PC-3");
        await user.type(screen.getByLabelText("Kuvaus viasta"), "Hiiri ei toimi.");
        await user.click(screen.getByRole("button", { name: "Lähetä" }));

        expect(await screen.findByText("Kiitos! Admin näkee ilmoituksen.")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/vikailmoitukset")[0]!.body).toEqual({ pelipiste: "PC-3", kuvaus: "Hiiri ei toimi." });
    });

    it("kriteeri 34: opiskelija ei näe hallintaa, ja suora osoite /admin näyttää Ei oikeutta -näkymän", async () => {
        const first = renderApp("/", { who: "123", width: 1280 });
        await screen.findAllByText("Pelaaja 123");
        expect(screen.queryByRole("navigation", { name: "Hallinta" })).toBeNull();
        expect(screen.queryByRole("link", { name: "Yleiskuva" })).toBeNull();
        first.unmount();

        const { api } = renderApp("/admin", { who: "123" });
        expect(await screen.findByRole("heading", { level: 1, name: "Ei oikeutta" })).toBeTruthy();
        expect(api.calls("GET", "/api/v1/kayttoaste")).toHaveLength(0);
    });
});

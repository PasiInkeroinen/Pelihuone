import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ruleCodes } from "../src/api/errors";
import { iconNames } from "../src/components/iconNames";
import { en } from "../src/i18n/en";
import { fi } from "../src/i18n/fi";
import fontsCss from "../src/theme/fonts.css?raw";
import { FakeApi, local, START, USER_456 } from "./FakeApi";
import { currentPath, renderApp, type Who } from "./render";

const minute = 60_000;

describe("spec 010", () => {
    it("kriteeri 1: sovellus avautuu suomeksi, kielivalitsin vaihtaa englantiin ja valinta säilyy uudelleenlatauksessa", async () => {
        const first = renderApp("/");
        expect(await screen.findByRole("heading", { level: 1, name: "Vapaana nyt" })).toBeTruthy();

        await first.user.click(screen.getByRole("button", { name: "EN" }));
        expect(await screen.findByRole("heading", { level: 1, name: "Available now" })).toBeTruthy();
        expect(document.documentElement.lang).toBe("en");

        first.unmount();
        renderApp("/");
        expect(await screen.findByRole("heading", { level: 1, name: "Available now" })).toBeTruthy();
    });

    it("kriteeri 2: kirjautuneen kielen vaihto lähettää PUT /api/v1/oma/kieli { kieli: en }", async () => {
        const { api, user } = renderApp("/", { who: "123" });
        await screen.findByText("Pelaaja 123");

        await user.click(screen.getByRole("button", { name: "EN" }));

        await waitFor(() => expect(api.calls("PUT", "/api/v1/oma/kieli")).toHaveLength(1));
        expect(api.calls("PUT", "/api/v1/oma/kieli")[0]!.body).toEqual({ kieli: "en" });
    });

    it("kriteeri 3: järjestelmän tumma asetus avaa tumman teeman, valitsin vaihtaa vaaleaan ja valinta säilyy", async () => {
        const first = renderApp("/", { dark: true });
        await screen.findByRole("heading", { level: 1, name: "Vapaana nyt" });
        expect(document.documentElement.classList.contains("dark")).toBe(true);

        await first.user.click(screen.getByRole("button", { name: "Vaihda vaaleaan teemaan" }));
        expect(document.documentElement.classList.contains("dark")).toBe(false);

        first.unmount();
        renderApp("/", { dark: true });
        await screen.findByRole("heading", { level: 1, name: "Vapaana nyt" });
        expect(document.documentElement.classList.contains("dark")).toBe(false);
    });

    it("kriteeri 4: kapealla näytöllä on alavalikko ja leveällä sivuvalikko", async () => {
        const narrow = renderApp("/", { width: 375 });
        const bottom = await screen.findByRole("navigation", { name: "Päävalikko" });
        expect(within(bottom).getByRole("link", { name: "Lisää" })).toBeTruthy();
        expect(screen.queryByRole("complementary")).toBeNull();
        narrow.unmount();

        renderApp("/", { width: 1280 });
        const sidebar = await screen.findByRole("complementary");
        expect(within(sidebar).getByRole("link", { name: "Tietoa tilasta" })).toBeTruthy();
        expect(within(sidebar).queryByRole("link", { name: "Lisää" })).toBeNull();
    });

    const views: [string, Who][] = [
        ["/", null],
        ["/paiva/2027-01-11", "123"],
        ["/kartta", null],
        ["/tila", null],
        ["/pelit", null],
        ["/tiedotteet", null],
        ["/tapahtumat", null],
        ["/kirjaudu", null],
        ["/varaa", "123"],
        ["/omat", "123"],
        ["/oma", "123"],
        ["/toiveet", "123"],
        ["/vikailmoitus", "123"],
        ["/admin", "900"],
        ["/admin/tapahtumat", "900"],
        ["/admin/pelipisteet", "900"],
        ["/admin/asetukset", "900"],
        ["/admin/kayttajat", "900"],
        ["/admin/sisalto", "900"],
        ["/admin/palaute", "900"],
    ];

    it.each(views)("kriteeri 4: näkymää %s ei tarvitse vierittää vaakasuunnassa 375 px:n näytöllä", async (path, who) => {
        const { container } = renderApp(path, { who, width: 375 });
        await screen.findByRole("heading", { level: 1 });
        await waitFor(() => expect(screen.queryByRole("status", { name: "" })?.textContent ?? "").not.toBe("Ladataan…"));

        // Kiinteä leveys yli näytön pakottaisi vaakavierityksen; taulukoita ei käytetä, vaan listat rivittyvät.
        const tooWide = [...container.querySelectorAll<HTMLElement>("*")].filter((element) => {
            const match = /(?:^|\s)(?:min-)?w-\[(\d+(?:\.\d+)?)(px|rem)\]/.exec(element.getAttribute("class") ?? "");
            return match !== null && Number(match[1]) * (match[2] === "rem" ? 16 : 1) > 375;
        });
        expect(tooWide).toEqual([]);
        expect(container.querySelector("table")).toBeNull();
    });

    it("kriteeri 46: jokainen kuvake on fontin osajoukossa, joten kuvakkeen nimi ei näy tekstinä painikkeessa", () => {
        // scripts/fontit.ps1 kirjoittaa fonttiin kootut kuvakkeet fonts.css:n alkuun; lista vanhenee, jos skriptiä ei ajeta.
        const included = /\/\* ikonit: ([a-z0-9_,]+) \*\//.exec(fontsCss)?.[1]?.split(",") ?? [];
        expect([...included].sort()).toEqual([...iconNames].sort());
    });

    it("kriteeri 5: fi.ts:llä ja en.ts:llä on samat avaimet, ja jokaisella syy-tunnuksella on käännös molemmilla kielillä", () => {
        expect(Object.keys(en).sort()).toEqual(Object.keys(fi).sort());
        for (const code of ruleCodes) {
            expect(fi).toHaveProperty([`virhe.${code}`]);
            expect(en).toHaveProperty([`virhe.${code}`]);
        }
    });

    const bookingPath = "/paiva/2027-01-12?piste=PC-4";

    /** Valitsee tunnin ruudukosta ja varaa sen (kriteerit 24 ja 47). */
    async function submitBooking(user: ReturnType<typeof renderApp>["user"], slot: string, book: string) {
        await user.click(await screen.findByRole("button", { name: slot }));
        await user.click(screen.getByRole("button", { name: book }));
    }

    it("kriteeri 6: hylkäys näytetään syy-tunnuksen käännöksellä suomeksi", async () => {
        const api = new FakeApi();
        api.reject("POST", "/api/v1/varaukset", 409, "paallekkainen-varaus", { viesti: "PC-4 on jo varattu klo 10.00–11.00." });
        const { user } = renderApp(bookingPath, { who: "123", api });

        await submitBooking(user, "PC-4 10.00–11.00, vapaa", "Varaa PC-4 10.00–11.00");

        expect((await screen.findByRole("alert")).textContent).toContain("Piste on jo varattu tälle ajalle.");
    });

    it("kriteeri 6: hylkäys näytetään syy-tunnuksen käännöksellä englanniksi", async () => {
        const api = new FakeApi();
        api.reject("POST", "/api/v1/varaukset", 409, "paallekkainen-varaus", { viesti: "PC-4 on jo varattu klo 10.00–11.00." });
        // Kirjautuneen kieli tulee tililtä (sääntö 31).
        api.users[0]!.kieli = "en";
        const { user } = renderApp(bookingPath, { who: "123", api, language: "en" });

        await submitBooking(user, "PC-4 10:00–11:00, free", "Book PC-4 10:00–11:00");

        expect((await screen.findByRole("alert")).textContent).toContain("This station is already booked for that time.");
    });

    it("kriteeri 6: tuntemattomalle syylle näytetään rajapinnan viesti", async () => {
        const api = new FakeApi();
        api.reject("POST", "/api/v1/varaukset", 422, "uusi-tuntematon-syy", { viesti: "Rajapinnan oma selitys." });
        const { user } = renderApp(bookingPath, { who: "123", api });

        await submitBooking(user, "PC-4 10.00–11.00, vapaa", "Varaa PC-4 10.00–11.00");

        expect((await screen.findByRole("alert")).textContent).toContain("Rajapinnan oma selitys.");
    });

    it("kriteeri 7: hetki 08:00Z näytetään pelihuoneen ajassa suomeksi 10.00 ja englanniksi 10:00", async () => {
        const api = new FakeApi();
        api.addBooking("PC-1", USER_456, START - 30 * minute, local("2027-01-11", "10:00"));
        expect(new Date(local("2027-01-11", "10:00")).toISOString()).toBe("2027-01-11T08:00:00.000Z");

        const first = renderApp("/", { api });
        expect(await screen.findByText("Varattu klo 10.00 asti")).toBeTruthy();
        first.unmount();

        renderApp("/", { api, language: "en" });
        expect(await screen.findByText("Booked until 10:00")).toBeTruthy();
    });

    it("kriteeri 8: verkkovirhe näyttää yleisen virheen ja painikkeen Yritä uudelleen, eikä sovellus kaadu", async () => {
        const api = new FakeApi();
        api.failNetwork("GET", "/api/v1/saatavuus/nyt");
        const { user } = renderApp("/", { api });

        const alert = await screen.findByRole("alert");
        expect(alert.textContent).toContain("Jokin meni pieleen");
        await user.click(within(alert).getByRole("button", { name: "Yritä uudelleen" }));

        expect(await screen.findByRole("heading", { level: 2, name: "PC-1" })).toBeTruthy();
        expect(screen.queryByRole("alert")).toBeNull();
    });

    it("kriteeri 8: 500 näyttää yleisen virheen ja painikkeen Yritä uudelleen", async () => {
        const api = new FakeApi();
        api.fail("GET", "/api/v1/saatavuus/nyt", 500);
        const { user } = renderApp("/", { api });

        const alert = await screen.findByRole("alert");
        expect(alert.textContent).toContain("Jokin meni pieleen");
        await user.click(within(alert).getByRole("button", { name: "Yritä uudelleen" }));
        expect(await screen.findByRole("heading", { level: 2, name: "SWITCH" })).toBeTruthy();
    });

    it("kriteeri 9: 401 istunto-vanhentunut poistaa istunnon, vie kirjautumiseen ja kirjautumisen jälkeen takaisin samaan näkymään", async () => {
        const { api, user } = renderApp("/", { who: "123" });
        await screen.findByText("Pelaaja 123");
        api.expiredSessions.add("istunto-123");

        await user.click(screen.getByRole("link", { name: "Omat" }));

        await waitFor(() => expect(currentPath()).toBe("/kirjaudu?paluu=%2Fomat"));
        expect(window.localStorage.getItem("pelihuone.istunto")).toBeNull();

        await user.type(await screen.findByLabelText("Sähköposti"), "pelaaja123@edu.xamk.fi");
        await user.click(screen.getByRole("button", { name: "Lähetä koodi" }));
        await user.type(await screen.findByLabelText("Kirjautumiskoodi"), "123456");
        await user.click(screen.getByRole("button", { name: "Kirjaudu" }));

        await waitFor(() => expect(currentPath()).toBe("/omat"));
        expect(await screen.findByRole("heading", { level: 1, name: "Omat varaukset" })).toBeTruthy();
    });
});

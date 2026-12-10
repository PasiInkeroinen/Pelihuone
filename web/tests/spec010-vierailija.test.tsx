import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { FakeApi, local, START, USER_123, USER_456 } from "./FakeApi";
import { currentPath, renderApp } from "./render";

const minute = 60_000;
const stationCodes = ["PC-1", "PC-2", "PC-3", "PC-4", "PC-5", "PC-6", "PS5", "SWITCH"];

function card(code: string): HTMLElement {
    return screen.getByRole("heading", { level: 2, name: code }).closest("article")!;
}

describe("spec 010", () => {
    it("kriteeri 10: vapaana nyt näyttää kahdeksan pistettä tiloineen eikä nimiä", async () => {
        const api = new FakeApi();
        api.addBooking("PC-2", USER_123, START - 30 * minute, local("2027-01-11", "10:00"));
        api.addBooking("PC-1", USER_456, local("2027-01-11", "12:00"), local("2027-01-11", "13:00"));
        api.stations.find((station) => station.tunnus === "PC-5")!.tila = "huollossa";
        renderApp("/", { api });

        await screen.findByRole("heading", { level: 2, name: "SWITCH" });
        expect(screen.getAllByRole("article")).toHaveLength(8);
        for (const code of stationCodes) expect(card(code)).toBeTruthy();

        expect(within(card("PC-1")).getByText("Vapaa klo 12.00 asti")).toBeTruthy();
        expect(within(card("PC-1")).getByText("Vapaa")).toBeTruthy();
        expect(within(card("PC-2")).getByText("Varattu klo 10.00 asti")).toBeTruthy();
        expect(within(card("PC-2")).getByText("Varattu")).toBeTruthy();
        expect(within(card("PC-3")).getByText("Vapaa klo 16.00 asti")).toBeTruthy();
        expect(within(card("PC-5")).getAllByText("Huollossa").length).toBeGreaterThan(0);
        expect(screen.getByText("6 / 8 pelipistettä vapaana juuri nyt")).toBeTruthy();
        expect(screen.queryByText("Pelaaja 123")).toBeNull();
    });

    it("kriteeri 11: käynnissä oleva tapahtuma näkyy nimellä ja loppuajalla, ja pisteet näkyvät varattuina", async () => {
        const api = new FakeApi();
        api.addEvent("Mario Kart -ilta", START - 60 * minute, local("2027-01-11", "10:00"));
        renderApp("/", { api });

        expect(await screen.findByText("Tapahtuma käynnissä: Mario Kart -ilta, päättyy klo 10.00")).toBeTruthy();
        for (const code of stationCodes) {
            expect(within(card(code)).getByText("Varattu")).toBeTruthy();
            expect(within(card(code)).getByText("Varattu klo 10.00 asti")).toBeTruthy();
        }
    });

    it("kriteeri 13: huonekartta näyttää pisteet sijaintiensa mukaan pohjapiirroksen päällä ja sijoittamattoman kartan alla", async () => {
        const api = new FakeApi();
        api.images.push({
            id: "kuva-1",
            laji: "pohjapiirros",
            kuvateksti: "Tila D104",
            tyyppi: "image/png",
            koko: 100,
            lisatty: "2027-01-01T08:00:00Z",
            osoite: "/api/v1/kuvat/kuva-1",
        });
        renderApp("/kartta", { api });

        const map = await screen.findByRole("group", { name: "Pelihuoneen kartta" });
        expect(map.style.backgroundImage).toContain("/api/v1/kuvat/kuva-1");
        const pc4 = within(map).getByText("PC-4").closest("div")!;
        expect(pc4.style.gridColumn).toBe("4");
        expect(pc4.style.gridRow).toBe("1");
        expect(within(map).queryByText("SWITCH")).toBeNull();

        const unplaced = screen.getByRole("heading", { name: "Sijoittamattomat pelipisteet" }).parentElement!;
        expect(within(unplaced).getByText("SWITCH")).toBeTruthy();
    });

    it("kriteeri 14: tietoa tilasta näyttää säännöt, sijainnin, kuvat ja Discord-linkin uuteen välilehteen", async () => {
        const api = new FakeApi();
        api.images.push({
            id: "kuva-2",
            laji: "tila",
            kuvateksti: "Konsolinurkkaus",
            tyyppi: "image/jpeg",
            koko: 100,
            lisatty: "2027-01-01T08:00:00Z",
            osoite: "/api/v1/kuvat/kuva-2",
        });
        renderApp("/tila", { api });

        expect(await screen.findByText(/1\. Varaa piste etukäteen\./)).toBeTruthy();
        expect(screen.getByText("D-rakennus, 1. kerros")).toBeTruthy();
        expect(screen.getByRole("img", { name: "Konsolinurkkaus" }).getAttribute("src")).toBe("/api/v1/kuvat/kuva-2");
        const discord = screen.getByRole("link", { name: "Liity Discordiin" });
        expect(discord.getAttribute("href")).toBe("https://discord.gg/pelihuone");
        expect(discord.getAttribute("target")).toBe("_blank");
        expect(discord.getAttribute("rel")).toBe("noopener noreferrer");
    });

    it("kriteeri 15: pelit näkyvät asennuksineen: alusta, palvelu ja oma tili tai koulun tili", async () => {
        const api = new FakeApi();
        api.games.push({
            id: "peli-1",
            nimi: "Rocket League",
            kuvaus: "Autopalloa.",
            asennukset: [
                { alusta: "pc", palvelu: "Epic Games", omaTili: true },
                { alusta: "ps5", palvelu: "PlayStation Store", omaTili: false },
            ],
        });
        renderApp("/pelit", { api });

        expect(await screen.findByRole("heading", { level: 2, name: "Rocket League" })).toBeTruthy();
        expect(screen.getByText("PC · Epic Games · Oma tili")).toBeTruthy();
        expect(screen.getByText("PS5 · PlayStation Store · Koulun tili")).toBeTruthy();
    });

    it("kriteeri 16: tiedotteet näkyvät uusin ensin, ja Näytä lisää hakee seuraavan sivun", async () => {
        const api = new FakeApi();
        for (let index = 1; index <= 15; index++)
            api.addNews(`Tiedote ${index}`, `Teksti ${index}`, START - (20 - index) * 24 * 60 * minute);
        const { user } = renderApp("/tiedotteet", { api });

        await screen.findByRole("heading", { level: 2, name: "Tiedote 15" });
        const titles = () => screen.getAllByRole("heading", { level: 2 }).map((heading) => heading.textContent);
        expect(titles()).toHaveLength(10);
        expect(titles()[0]).toBe("Tiedote 15");
        expect(titles()[9]).toBe("Tiedote 6");

        await user.click(screen.getByRole("button", { name: "Näytä lisää" }));
        await screen.findByRole("heading", { level: 2, name: "Tiedote 1" });
        expect(titles()).toHaveLength(15);
        expect(api.calls("GET", "/api/v1/tiedotteet?sivu=2")).toHaveLength(1);
        expect(screen.queryByRole("button", { name: "Näytä lisää" })).toBeNull();
    });

    it("kriteeri 17: tulevat tapahtumat näkyvät listana", async () => {
        const api = new FakeApi();
        api.addEvent("CS2-turnaus", local("2027-01-18", "12:00"), local("2027-01-18", "16:00"), "Joukkueet Discordissa.");
        api.addEvent("Mario Kart -ilta", local("2027-01-12", "14:00"), local("2027-01-12", "16:00"));
        renderApp("/tapahtumat", { api });

        await screen.findByRole("heading", { level: 2, name: "Mario Kart -ilta" });
        const headings = screen.getAllByRole("heading", { level: 2 });
        expect(headings).toHaveLength(2);
        expect(headings[0]!.textContent).toContain("Mario Kart -ilta");
        expect(headings[1]!.textContent).toContain("CS2-turnaus");
        expect(screen.getByText("ma 18.1.2027 · 12.00–16.00")).toBeTruthy();
        expect(screen.getByText("Joukkueet Discordissa.")).toBeTruthy();
    });

    it("kriteeri 18: vierailija ei näe varaamista, omia varauksia eikä hallintaa; vapaan pisteen kohdalla on Kirjaudu varataksesi", async () => {
        const first = renderApp("/", { width: 1280 });
        await screen.findByRole("heading", { level: 2, name: "PC-1" });
        expect(screen.queryByRole("link", { name: "Omat" })).toBeNull();
        expect(screen.queryByRole("link", { name: "Varaa" })).toBeNull();
        expect(screen.queryByRole("navigation", { name: "Hallinta" })).toBeNull();
        expect(within(card("PC-1")).getByRole("link", { name: "Kirjaudu varataksesi" })).toBeTruthy();
        first.unmount();

        renderApp("/admin");
        await waitFor(() => expect(currentPath()).toBe("/kirjaudu?paluu=%2Fadmin"));
    });

    it("kriteeri 18: suora osoite varaamiseen vie vierailijan kirjautumiseen", async () => {
        renderApp("/varaa");
        await waitFor(() => expect(currentPath()).toBe("/kirjaudu?paluu=%2Fvaraa"));
        expect(screen.queryByRole("heading", { name: "Varaa pelipiste" })).toBeNull();
    });

    it("kriteeri 19: sähköposti pyytää koodin, koodi kirjaa sisään, istunto tallentuu ja käyttäjä palaa näkymään, josta tuli", async () => {
        const { api, user } = renderApp("/");
        await screen.findByRole("heading", { level: 2, name: "PC-1" });
        await user.click(within(card("PC-1")).getByRole("link", { name: "Kirjaudu varataksesi" }));
        await waitFor(() => expect(currentPath()).toBe("/kirjaudu?paluu=%2Fpaiva%2F2027-01-11%3Fpiste%3DPC-1"));

        await user.type(screen.getByLabelText("Sähköposti"), "pelaaja123@edu.xamk.fi");
        await user.click(screen.getByRole("button", { name: "Lähetä koodi" }));
        expect(api.calls("POST", "/api/v1/kirjautuminen/koodi")[0]!.body).toEqual({ sahkoposti: "pelaaja123@edu.xamk.fi" });

        await user.type(await screen.findByLabelText("Kirjautumiskoodi"), "123456");
        await user.click(screen.getByRole("button", { name: "Kirjaudu" }));
        expect(api.calls("POST", "/api/v1/kirjautuminen")[0]!.body).toEqual({ sahkoposti: "pelaaja123@edu.xamk.fi", koodi: "123456" });

        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-11?piste=PC-1"));
        expect(window.localStorage.getItem("pelihuone.istunto")).toMatch(/^istunto-uusi-/);
        expect(await screen.findByRole("list", { name: "Pisteen PC-1 tunnit" })).toBeTruthy();
    });

    it("kriteeri 20: 403 domain-ei-sallittu näytetään käännettynä", async () => {
        const { user } = renderApp("/kirjaudu");
        await user.type(await screen.findByLabelText("Sähköposti"), "matti@gmail.com");
        await user.click(screen.getByRole("button", { name: "Lähetä koodi" }));

        expect((await screen.findByRole("alert")).textContent).toContain("Vain oppilaitoksen sähköpostiosoitteella voi kirjautua.");
    });

    it("kriteeri 20: 429 liian-monta-pyyntoa kertoo odotusajan otsakkeesta Retry-After", async () => {
        const api = new FakeApi();
        api.reject("POST", "/api/v1/kirjautuminen/koodi", 429, "liian-monta-pyyntoa", { headers: { "Retry-After": "300" } });
        const { user } = renderApp("/kirjaudu", { api, language: "en" });
        await user.type(await screen.findByLabelText("Email"), "pelaaja123@edu.xamk.fi");
        await user.click(screen.getByRole("button", { name: "Send code" }));

        expect((await screen.findByRole("alert")).textContent).toContain("Too many code requests. Try again in 5 min.");
    });

    it("kriteeri 21: 401 koodi-virheellinen näyttää viestin ja tyhjentää koodikentän", async () => {
        const { user } = renderApp("/kirjaudu");
        await user.type(await screen.findByLabelText("Sähköposti"), "pelaaja123@edu.xamk.fi");
        await user.click(screen.getByRole("button", { name: "Lähetä koodi" }));
        const code = (await screen.findByLabelText("Kirjautumiskoodi")) as HTMLInputElement;
        await user.type(code, "999999");
        await user.click(screen.getByRole("button", { name: "Kirjaudu" }));

        expect((await screen.findByRole("alert")).textContent).toContain("Koodi on väärä tai vanhentunut.");
        expect(code.value).toBe("");
        expect(window.localStorage.getItem("pelihuone.istunto")).toBeNull();
    });

    it("kriteeri 22: käyttäjä ilman näyttönimeä ja hyväksyntää ohjataan aloitukseen ennen varaamista", async () => {
        const { api, user } = renderApp("/varaa", { who: "456" });

        await waitFor(() => expect(currentPath()).toBe("/aloitus?paluu=%2Fvaraa"));
        expect(await screen.findByText(/2\. Pidä tila siistinä\./)).toBeTruthy();
        const accept = screen.getByRole("button", { name: "Hyväksy ja jatka" }) as HTMLButtonElement;

        await user.type(screen.getByLabelText("Näyttönimi"), "Pelaaja 456");
        expect(accept.disabled).toBe(true);
        await user.click(screen.getByLabelText("Olen lukenut säännöt ja hyväksyn ne"));
        await user.click(accept);

        // /varaa ohjaa päivän tuntiruudukkoon, jossa varataan (kriteeri 24).
        await waitFor(() => expect(currentPath()).toBe("/paiva/2027-01-11"));
        expect(api.calls("PUT", "/api/v1/oma/nayttonimi")[0]!.body).toEqual({ nayttonimi: "Pelaaja 456" });
        expect(api.calls("POST", "/api/v1/oma/saannot-hyvaksytty")).toHaveLength(1);
        expect(await screen.findByRole("heading", { level: 1, name: "Päivä" })).toBeTruthy();
    });

    it("kriteeri 23: kirjaudu ulos lähettää uloskirjautumisen, poistaa istunnon ja näyttää vierailijan näkymän", async () => {
        const { api, user } = renderApp("/oma", { who: "123" });
        await user.click(await screen.findByRole("button", { name: "Kirjaudu ulos" }));

        await waitFor(() => expect(api.calls("POST", "/api/v1/uloskirjautuminen")).toHaveLength(1));
        await waitFor(() => expect(window.localStorage.getItem("pelihuone.istunto")).toBeNull());
        expect(currentPath()).toBe("/");
        expect(await screen.findByRole("heading", { level: 1, name: "Vapaana nyt" })).toBeTruthy();
        expect(screen.getAllByRole("link", { name: "Kirjaudu" }).length).toBeGreaterThan(0);
        expect(screen.queryByRole("link", { name: "Omat" })).toBeNull();
    });
});

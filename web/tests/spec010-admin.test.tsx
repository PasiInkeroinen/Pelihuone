import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { FakeApi, local, START, USER_123 } from "./FakeApi";
import { currentPath, renderApp } from "./render";

const minute = 60_000;

function row(text: string, selector = "li"): HTMLElement {
    return screen.getByText(text).closest(selector) as HTMLElement;
}

async function confirm(name: string) {
    const dialog = await screen.findByRole("dialog");
    fireEvent.click(within(dialog).getByRole("button", { name }));
}

describe("spec 010", () => {
    it("kriteeri 35: yleiskuva näyttää kuluvan viikon käyttöasteen pisteittäin ja päivittäin sekä ilmoitusten määrän, ja Lähetä uudelleen kutsuu rajapintaa", async () => {
        const api = new FakeApi();
        api.notifications.push(
            {
                id: "i1",
                laji: "esto",
                tila: "odottaa",
                yritykset: 0,
                luotu: "2027-01-11T05:00:00Z",
                aihe: "Esto",
                vastaanottaja: "Pelaaja 123",
            },
            {
                id: "i2",
                laji: "vikailmoitus",
                tila: "odottaa",
                yritykset: 0,
                luotu: "2027-01-11T05:00:00Z",
                aihe: "Vika",
                vastaanottaja: "Admin 900",
            },
            {
                id: "i3",
                laji: "tapahtuma-jarjestetty",
                tila: "epaonnistunut",
                yritykset: 3,
                luotu: "2027-01-11T05:00:00Z",
                aihe: "Tapahtuma",
                vastaanottaja: "Pelaaja 123",
            },
        );
        const { user } = renderApp("/admin", { who: "900", api });

        expect(await screen.findByText("Ilmoitukset: 2 odottaa, 1 epäonnistui")).toBeTruthy();
        await screen.findByRole("heading", { level: 2, name: "Käyttöaste pelipisteittäin" });
        expect(api.calls("GET", "/api/v1/kayttoaste")[0]!.path).toBe("/api/v1/kayttoaste?alku=2027-01-11&loppu=2027-01-17");
        expect(within(row("PC-2")).getByText("2,2 %")).toBeTruthy();
        expect(within(row("11.1.")).getByText("5,6 %")).toBeTruthy();
        expect(within(row("16.1.")).getByText("Suljettu")).toBeTruthy();
        expect(screen.getByRole("button", { name: "Tämä viikko" }).getAttribute("aria-pressed")).toBe("true");

        await user.click(screen.getByRole("button", { name: "Edellinen viikko" }));
        await waitFor(() => expect(api.calls("GET", "/api/v1/kayttoaste?alku=2027-01-04&loppu=2027-01-10")).toHaveLength(1));

        await user.click(screen.getByRole("button", { name: "Lähetä uudelleen" }));
        expect(await screen.findByText("Lähetetty 3, epäonnistui 0.")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/ilmoitukset/laheta")).toHaveLength(1);
        expect(await screen.findByText("Ilmoitukset: 0 odottaa, 0 epäonnistui")).toBeTruthy();
    });

    it("kriteeri 36: tapahtuman järjestäminen näyttää perutut varaukset, ja tulevan tapahtuman voi perua", async () => {
        const api = new FakeApi();
        api.addBooking("PC-1", USER_123, local("2027-01-11", "14:00"), local("2027-01-11", "15:30"));
        api.addBooking("PC-4", USER_123, local("2027-01-11", "09:00"), local("2027-01-11", "10:00"));
        const { user } = renderApp("/admin/tapahtumat", { who: "900", api });

        await user.type(await screen.findByLabelText("Nimi"), "Mario Kart -ilta");
        fireEvent.change(screen.getByLabelText("Alkaa"), { target: { value: "14:00" } });
        fireEvent.change(screen.getByLabelText("Päättyy"), { target: { value: "16:00" } });
        await user.click(screen.getByRole("button", { name: "Luo tapahtuma" }));

        const result = await screen.findByText("Tapahtuma Mario Kart -ilta luotu.");
        const status = result.closest("[role=status]") as HTMLElement;
        expect(within(status).getByText("Peruttiin 1 varausta.")).toBeTruthy();
        expect(within(status).getByText("PC-1 · 14.00–15.30")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/tapahtumat")[0]!.body).toEqual({
            nimi: "Mario Kart -ilta",
            kuvaus: "",
            alku: "2027-01-11T14:00:00+02:00",
            loppu: "2027-01-11T16:00:00+02:00",
        });

        const eventId = api.events[0]!.id;
        await user.click(await screen.findByRole("button", { name: "Peru tapahtuma Mario Kart -ilta" }));
        await confirm("Peru");
        expect(await screen.findByText("Tapahtuma Mario Kart -ilta peruttu.")).toBeTruthy();
        expect(api.calls("DELETE", `/api/v1/tapahtumat/${eventId}`)).toHaveLength(1);
        expect(api.events).toHaveLength(0);
    });

    it("kriteeri 50: tapahtuman peru-painike näkyy rajapinnan toimintojen mukaan, kun selaimen kello on palvelimen kelloa edellä", async () => {
        // Selaimen kellon (10.05) mukaan tapahtuma on alkanut, palvelimen kellon (8.00) mukaan ei.
        vi.setSystemTime(new Date(local("2027-01-11", "10:05")));
        const api = new FakeApi();
        api.serverNow = START;
        api.addEvent("Aamupäivän turnaus", local("2027-01-11", "10:00"), local("2027-01-11", "12:00"));
        renderApp("/admin/tapahtumat", { who: "900", api });

        expect(await screen.findByRole("button", { name: "Peru tapahtuma Aamupäivän turnaus" })).toBeTruthy();
    });

    it("kriteeri 50: tapahtuman peru-painiketta ei ole, kun rajapinta ei anna toimintoa peru, vaikka selaimen kello on ennen alkua", async () => {
        const api = new FakeApi();
        api.serverNow = local("2027-01-11", "10:05");
        api.addEvent("Aamupäivän turnaus", local("2027-01-11", "10:00"), local("2027-01-11", "12:00"));
        renderApp("/admin/tapahtumat", { who: "900", api });

        expect(await screen.findByText("Aamupäivän turnaus")).toBeTruthy();
        expect(screen.queryByRole("button", { name: "Peru tapahtuma Aamupäivän turnaus" })).toBeNull();
    });

    it("kriteeri 37: pelipisteen voi lisätä, asettaa huoltoon ja käyttöön, sijoittaa kartalle ja poistaa; 409 pisteella-varauksia näytetään", async () => {
        const api = new FakeApi();
        api.addBooking("PC-4", USER_123, local("2027-01-12", "10:00"), local("2027-01-12", "11:00"));
        const { user } = renderApp("/admin/pelipisteet", { who: "900", api });

        await user.type(await screen.findByLabelText("Tunnus"), "PC-7");
        await user.click(screen.getByRole("button", { name: "Lisää" }));
        expect(await screen.findByText("Piste PC-7 lisätty.")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/pelipisteet")[0]!.body).toEqual({ tunnus: "PC-7", alusta: "pc" });

        await user.click(await screen.findByRole("button", { name: "Aseta PC-1 huoltoon" }));
        expect(await screen.findByText("PC-1 on nyt huollossa.")).toBeTruthy();
        expect(api.calls("PATCH", "/api/v1/pelipisteet/PC-1/tila")[0]!.body).toEqual({ tila: "huollossa" });
        await user.click(await screen.findByRole("button", { name: "Ota PC-1 käyttöön" }));
        expect(await screen.findByText("PC-1 on nyt käytössä.")).toBeTruthy();

        await user.selectOptions(screen.getByLabelText("Sijoitettava piste"), "PC-7");
        await user.click(screen.getByRole("button", { name: "Ruutu sarake 2, rivi 2" }));
        expect(await screen.findByText("PC-7 sijoitettu ruutuun (2, 2).")).toBeTruthy();
        expect(api.calls("PATCH", "/api/v1/pelipisteet/PC-7/sijainti")[0]!.body).toEqual({ x: 2, y: 2 });

        await user.click(screen.getByRole("button", { name: "Poista PC-4" }));
        await confirm("Poista");
        expect((await screen.findByRole("alert")).textContent).toContain("Pisteellä on tulevia varauksia, joten sitä ei voi poistaa.");

        await user.click(screen.getByRole("button", { name: "Poista PC-6" }));
        await confirm("Poista");
        expect(await screen.findByText("PC-6 poistettu.")).toBeTruthy();
        expect(api.calls("DELETE", "/api/v1/pelipisteet/PC-6")).toHaveLength(1);
    });

    it("kriteeri 38: asetuksissa muokataan aukioloaikoja, poikkeuspäiviä ja varausasetuksia; 422 virheelliset-asetukset näytetään", async () => {
        const { api, user } = renderApp("/admin/asetukset", { who: "900" });

        const opens = (await screen.findByLabelText("Maanantai aukeaa")) as HTMLInputElement;
        expect(opens.value).toBe("07:00");
        fireEvent.change(opens, { target: { value: "08:00" } });
        await user.click(screen.getByLabelText("Lauantai"));
        fireEvent.change(screen.getByLabelText("Lauantai aukeaa"), { target: { value: "10:00" } });
        fireEvent.change(screen.getByLabelText("Lauantai sulkeutuu"), { target: { value: "14:00" } });
        await user.click(screen.getByRole("button", { name: "Tallenna aukioloajat" }));
        expect(await screen.findByText("Aukioloajat tallennettu.")).toBeTruthy();
        const hours = api.calls("PUT", "/api/v1/asetukset/aukioloajat")[0]!.body as Record<string, unknown>;
        expect(hours.maanantai).toEqual({ aukeaa: "08:00", sulkeutuu: "16:00" });
        expect(hours.lauantai).toEqual({ aukeaa: "10:00", sulkeutuu: "14:00" });
        expect(hours.sunnuntai).toBeUndefined();

        fireEvent.change(screen.getByLabelText("Poikkeuspäivä"), { target: { value: "2027-12-24" } });
        await user.click(screen.getByRole("button", { name: "Lisää poikkeuspäivä" }));
        expect(await screen.findByText("Poikkeuspäivä tallennettu.")).toBeTruthy();
        expect(api.calls("PUT", "/api/v1/asetukset/poikkeuspaivat/2027-12-24")[0]!.body).toEqual({});
        expect(screen.getByText("pe 24.12.2027 · Suljettu")).toBeTruthy();

        await user.click(screen.getByRole("button", { name: "Poista poikkeuspäivä pe 24.12.2027" }));
        expect(await screen.findByText("Poikkeuspäivä poistettu.")).toBeTruthy();

        const minimum = screen.getByLabelText("Vähimmäiskesto (min)") as HTMLInputElement;
        await user.clear(minimum);
        await user.type(minimum, "300");
        await user.click(screen.getByRole("button", { name: "Tallenna varausasetukset" }));
        expect((await screen.findByRole("alert")).textContent).toContain("Asetukset ovat ristiriidassa keskenään.");
        expect(api.calls("PUT", "/api/v1/asetukset/varausasetukset")[0]!.body).toEqual({
            aikayksikko: 15,
            vahimmaiskesto: 300,
            enimmaiskesto: 240,
            paivakiintio: 240,
            varaushorisonttiPaivina: 60,
        });
    });

    it("kriteeri 39: käyttäjän voi hakea, antaa roolin ja estää; eston perumat varaukset ja voimassa olevat estot näkyvät, ja eston voi poistaa", async () => {
        const api = new FakeApi();
        api.addBooking("PC-1", USER_123, local("2027-01-12", "10:00"), local("2027-01-12", "11:00"));
        const { user } = renderApp("/admin/kayttajat", { who: "900", api });

        expect(await screen.findByText("Ei voimassa olevia estoja.")).toBeTruthy();
        await user.type(screen.getByLabelText("Näyttönimi tai sähköpostiosoite"), "pelaaja");
        await user.click(screen.getByRole("button", { name: "Hae" }));
        expect(await screen.findByText("Pelaaja 123")).toBeTruthy();
        expect(api.calls("GET", "/api/v1/kayttajat")[0]!.path).toBe("/api/v1/kayttajat?haku=pelaaja&sivu=1&koko=50");

        await user.selectOptions(screen.getByLabelText("Käyttäjän Pelaaja 123 rooli"), "admin");
        await user.click(screen.getByRole("button", { name: "Anna rooli" }));
        expect(await screen.findByText("Rooli annettu käyttäjälle Pelaaja 123.")).toBeTruthy();
        expect(api.calls("PUT", `/api/v1/kayttajat/${USER_123}/rooli`)[0]!.body).toEqual({ rooli: "admin" });

        await user.click(screen.getByRole("button", { name: "Estä" }));
        const form = screen.getByRole("form", { name: "Esto" });
        fireEvent.change(within(form).getByLabelText("Eston alkuaika"), { target: { value: "09:00" } });
        fireEvent.change(within(form).getByLabelText("Eston loppupäivä"), { target: { value: "2027-01-13" } });
        fireEvent.change(within(form).getByLabelText("Eston loppuaika"), { target: { value: "16:00" } });
        await user.type(within(form).getByLabelText("Syy"), "Siivous laiminlyöty.");
        await user.click(within(form).getByRole("button", { name: "Vahvista esto" }));

        expect(await screen.findByText("Esto perui 1 varausta.")).toBeTruthy();
        expect(screen.getByText("PC-1 · ti 12.1.2027 · 10.00–11.00")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/estot")[0]!.body).toEqual({
            kayttaja: USER_123,
            alku: "2027-01-11T09:00:00+02:00",
            loppu: "2027-01-13T16:00:00+02:00",
            syy: "Siivous laiminlyöty.",
        });

        const list = screen.getByRole("heading", { level: 2, name: "Voimassa olevat estot" }).parentElement!;
        expect(await within(list).findByText("Syy: Siivous laiminlyöty.")).toBeTruthy();
        const suspensionId = api.suspensions[0]!.id;
        await user.click(within(list).getByRole("button", { name: "Poista käyttäjän Pelaaja 123 esto" }));
        expect(await screen.findByText("Käyttäjän Pelaaja 123 esto poistettu.")).toBeTruthy();
        expect(api.calls("DELETE", `/api/v1/estot/${suspensionId}`)).toHaveLength(1);
        expect(await within(list).findByText("Ei voimassa olevia estoja.")).toBeTruthy();
    });

    it("kriteeri 39: käyttäjän voi hakea osoitteella, eikä osoite näy tuloksissa", async () => {
        const { api, user } = renderApp("/admin/kayttajat", { who: "900" });
        await user.type(await screen.findByLabelText("Näyttönimi tai sähköpostiosoite"), "pelaaja123@edu.xamk.fi");
        await user.click(screen.getByRole("button", { name: "Hae" }));

        expect(await screen.findByText("Pelaaja 123")).toBeTruthy();
        expect(api.calls("GET", "/api/v1/kayttajat")[0]!.path).toBe("/api/v1/kayttajat?sahkoposti=pelaaja123%40edu.xamk.fi&sivu=1&koko=50");
        expect(document.body.textContent).not.toContain("@edu.xamk.fi");
    });

    it("kriteeri 40: säännöistä julkaistaan uusi versio huomautuksen kanssa", async () => {
        const { api, user } = renderApp("/admin/sisalto", { who: "900" });

        expect(await screen.findByText(/Uusi versio pitää hyväksyä/)).toBeTruthy();
        const text = screen.getByLabelText("Sääntöjen teksti") as HTMLTextAreaElement;
        await waitFor(() => expect(text.value).toContain("Varaa piste etukäteen."));
        await user.type(text, "\n3. Ei ruokaa.");
        await user.click(screen.getByRole("button", { name: "Julkaise uusi sääntöversio" }));

        expect(await screen.findByText("Sääntöjen versio 2 julkaistu.")).toBeTruthy();
        expect((api.calls("PUT", "/api/v1/saannot")[0]!.body as { teksti: string }).teksti).toContain("3. Ei ruokaa.");
    });

    it("kriteeri 40: pelejä lisätään, muokataan ja poistetaan", async () => {
        const { api, user } = renderApp("/admin/sisalto", { who: "900" });
        await user.click(await screen.findByRole("button", { name: "Pelit" }));

        await user.type(await screen.findByLabelText("Pelin nimi"), "Valorant");
        // Palvelu on pakollinen (rajapinta.md, Peli), joten tyhjä kenttä estää lähetyksen.
        expect((screen.getByRole("button", { name: "Lisää peli" }) as HTMLButtonElement).disabled).toBe(true);
        await user.type(screen.getByLabelText("Asennuksen 1 palvelu (esim. Steam)"), "Riot Client");
        await user.click(screen.getByLabelText("Asennus 1: pelataan omalla tilillä"));
        await user.click(screen.getByRole("button", { name: "Lisää peli" }));
        expect(await screen.findByText("Peli Valorant lisätty.")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/pelit")[0]!.body).toEqual({
            id: null,
            nimi: "Valorant",
            kuvaus: "",
            asennukset: [{ alusta: "pc", palvelu: "Riot Client", omaTili: true }],
        });

        await user.click(await screen.findByRole("button", { name: "Muokkaa Valorant" }));
        const name = screen.getByLabelText("Pelin nimi") as HTMLInputElement;
        await user.clear(name);
        await user.type(name, "Valorant 2");
        await user.click(screen.getByRole("button", { name: "Tallenna" }));
        expect(await screen.findByText("Peli Valorant 2 tallennettu.")).toBeTruthy();
        expect(api.requests.filter((request) => request.method === "PUT" && request.path.startsWith("/api/v1/pelit/"))).toHaveLength(1);

        await user.click(await screen.findByRole("button", { name: "Poista Valorant 2" }));
        await confirm("Poista");
        expect(await screen.findByText("Peli Valorant 2 poistettu.")).toBeTruthy();
        expect(api.games).toHaveLength(0);
    });

    it("kriteeri 40: tiedotteita julkaistaan ja poistetaan", async () => {
        const { api, user } = renderApp("/admin/sisalto", { who: "900" });
        await user.click(await screen.findByRole("button", { name: "Tiedotteet" }));

        await user.type(await screen.findByLabelText("Otsikko"), "Huoltokatko");
        await user.type(screen.getByLabelText("Teksti"), "PC-5 huollossa.");
        await user.click(screen.getByRole("button", { name: "Julkaise tiedote" }));
        expect(await screen.findByText("Tiedote Huoltokatko julkaistu.")).toBeTruthy();
        expect(api.calls("POST", "/api/v1/tiedotteet")[0]!.body).toEqual({
            id: null,
            otsikko: "Huoltokatko",
            teksti: "PC-5 huollossa.",
            julkaistu: null,
        });

        await user.click(await screen.findByRole("button", { name: "Poista Huoltokatko" }));
        await confirm("Poista");
        expect(await screen.findByText("Tiedote Huoltokatko poistettu.")).toBeTruthy();
        expect(api.news).toHaveLength(0);
    });

    it("kriteeri 40: kuvia ja pohjapiirros ladataan ja poistetaan; 422 virheellinen-kuva näytetään", async () => {
        const { api } = renderApp("/admin/sisalto", { who: "900" });
        const user = userEvent.setup({ applyAccept: false });
        await user.click(await screen.findByRole("button", { name: "Kuvat" }));

        await user.upload(await screen.findByLabelText("Kuvatiedosto"), new File(["teksti"], "muistio.txt", { type: "text/plain" }));
        await user.click(screen.getByRole("button", { name: "Lataa" }));
        expect((await screen.findByRole("alert")).textContent).toContain("Tiedosto ei ole JPEG-, PNG- tai WebP-kuva.");

        await user.upload(
            screen.getByLabelText("Kuvatiedosto"),
            new File([new Uint8Array([137, 80, 78, 71])], "kartta.png", { type: "image/png" }),
        );
        await user.selectOptions(screen.getByLabelText("Laji"), "pohjapiirros");
        await user.type(screen.getByLabelText("Kuvateksti"), "Tila D104");
        await user.click(screen.getByRole("button", { name: "Lataa" }));
        expect(await screen.findByText("Kuva ladattu.")).toBeTruthy();
        const form = api.calls("POST", "/api/v1/kuvat")[1]!.body as FormData;
        expect(form.get("laji")).toBe("pohjapiirros");
        expect(form.get("kuvateksti")).toBe("Tila D104");
        expect((form.get("tiedosto") as File).name).toBe("kartta.png");
        expect(await screen.findByRole("img", { name: "Tila D104" })).toBeTruthy();

        await user.click(screen.getByRole("button", { name: "Poista Tila D104" }));
        await confirm("Poista");
        expect(await screen.findByText("Kuva poistettu.")).toBeTruthy();
        expect(api.images).toHaveLength(0);
    });

    it("kriteeri 41: palaute näyttää vikailmoitukset ja pelitoiveet uusin ensin", async () => {
        const api = new FakeApi();
        api.faultReports.push(
            { id: "v1", pelipiste: "PS5", kuvaus: "Ohjain takeltelee.", ilmoittaja: "Pelaaja 123", luotu: "2027-01-05T09:20:00Z" },
            { id: "v2", pelipiste: "PC-5", kuvaus: "Tuuletin pitää ääntä.", ilmoittaja: "Pelaaja 123", luotu: "2027-01-07T11:45:00Z" },
        );
        api.gameRequests.push(
            { id: "t1", peli: "Overcooked", perustelu: "Nelinpeli.", toivoja: "Pelaaja 123", luotu: "2027-01-03T10:00:00Z" },
            { id: "t2", peli: "Tekken 8", perustelu: "Turnaukset.", toivoja: "Pelaaja 123", luotu: "2027-01-06T10:00:00Z" },
        );
        renderApp("/admin/palaute", { who: "900", api });

        const faults = await screen.findByRole("list", { name: "Vikailmoitukset" });
        await within(faults).findByText("PC-5");
        expect(
            within(faults)
                .getAllByRole("listitem")
                .map((item) => item.textContent),
        ).toEqual([expect.stringContaining("PC-5"), expect.stringContaining("PS5")]);
        expect(within(faults).getByText("to 7.1.2027 13.45 · Pelaaja 123")).toBeTruthy();
        const requests = screen.getByRole("list", { name: "Pelitoiveet" });
        expect(
            within(requests)
                .getAllByRole("listitem")
                .map((item) => item.textContent),
        ).toEqual([expect.stringContaining("Tekken 8"), expect.stringContaining("Overcooked")]);
    });

    it("kriteeri 42: admin avaa päivänäkymästä kenen tahansa varauksen ja perua sen", async () => {
        const api = new FakeApi();
        const booking = api.addBooking("PC-4", USER_123, local("2027-01-11", "10:00"), local("2027-01-11", "11:00"));
        const { user } = renderApp("/paiva/2027-01-11?piste=PC-4", { who: "900", api });

        await user.click(await screen.findByRole("link", { name: "Varattu 10.00–11.00 · Pelaaja 123" }));
        await waitFor(() => expect(currentPath()).toBe(`/varaus/${booking.id}`));
        expect(await screen.findByText("Varaaja: Pelaaja 123")).toBeTruthy();

        await user.click(screen.getByRole("button", { name: "Peru varaus" }));
        await confirm("Peru varaus");
        expect(await screen.findByText("Varaus peruttu.")).toBeTruthy();
        expect(api.calls("DELETE", `/api/v1/varaukset/${booking.id}`)).toHaveLength(1);
        expect(booking.perumisenSyy).toBe("admin");
    });

    it("kriteeri 42: admin siirtää toisen varauksen", async () => {
        const api = new FakeApi();
        const booking = api.addBooking("PC-4", USER_123, local("2027-01-11", "10:00"), local("2027-01-11", "11:00"));
        const { user } = renderApp(`/varaus/${booking.id}`, { who: "900", api });

        await user.click(await screen.findByRole("button", { name: "Siirrä" }));
        const form = screen.getByRole("form", { name: "Siirrä varaus" });
        await waitFor(() => expect(within(form).getAllByRole("option").length).toBeGreaterThan(8));
        fireEvent.change(within(form).getByLabelText("Alkaa"), { target: { value: "12:00" } });
        fireEvent.change(within(form).getByLabelText("Päättyy"), { target: { value: "13:00" } });
        await user.click(within(form).getByRole("button", { name: "Tallenna siirto" }));

        expect(await screen.findByText("Varaus päivitetty.")).toBeTruthy();
        expect(screen.getByText("ma 11.1.2027 · klo 12.00–13.00 (1 h)")).toBeTruthy();
    });

    it("kriteeri 42: admin lopettaa toisen käynnissä olevan varauksen", async () => {
        vi.setSystemTime(new Date(START + 20 * minute));
        const api = new FakeApi();
        const booking = api.addBooking("PC-2", USER_123, local("2027-01-11", "07:30"), local("2027-01-11", "09:00"));
        const { user } = renderApp(`/varaus/${booking.id}`, { who: "900", api });

        await user.click(await screen.findByRole("button", { name: "Lopeta nyt" }));
        await confirm("Lopeta nyt");
        expect(await screen.findByText("Lopetettu etuajassa: 7.30–8.30")).toBeTruthy();
        expect(api.calls("POST", `/api/v1/varaukset/${booking.id}/lopetus`)).toHaveLength(1);
    });
});

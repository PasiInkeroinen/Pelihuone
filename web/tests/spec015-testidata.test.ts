import { describe, expect, it } from "vitest";
import { floorPlanPng, seedTestData } from "../scripts/testidata.ts";
import { FakeApi } from "./FakeApi";

function withTestAccounts(): FakeApi {
    const api = new FakeApi();
    api.saannot = null;
    api.testAccounts = [
        { tunnus: "opiskelija", nayttonimi: "Testiopiskelija", rooli: "opiskelija" },
        { tunnus: "opiskelija2", nayttonimi: "Testiopiskelija 2", rooli: "opiskelija" },
        { tunnus: "admin", nayttonimi: "Testiadmin", rooli: "admin" },
    ];
    return api;
}

const seed = (api: FakeApi, log: string[] = []) =>
    seedTestData({ baseUrl: "http://localhost:5011", fetchFn: api.fetch, log: (line) => log.push(line) });

function snapshot(api: FakeApi) {
    return {
        games: api.games.length,
        news: api.news.length,
        events: api.events.length,
        bookings: api.bookings.length,
        requests: api.gameRequests.length,
        faults: api.faultReports.length,
        images: api.images.length,
        exceptions: api.poikkeuspaivat.length,
        suspensions: api.suspensions.length,
        rulesVersion: api.saannot?.versio,
    };
}

describe("spec 015", () => {
    it("kriteeri 11: testidata luodaan rajapinnan kautta testikäyttäjinä", async () => {
        const api = withTestAccounts();
        const report = await seed(api);

        expect(report.skipped).toEqual([]);
        expect(api.saannot?.versio).toBe(1);
        const testUsers = api.users.filter((user) => user.sahkoposti.endsWith("@testikayttaja.invalid"));
        expect(testUsers.map((user) => user.hyvaksytty)).toEqual([1, 1, 1]);
        expect(api.games.map((game) => game.nimi)).toContain("Mario Kart 8 Deluxe");
        expect(api.games.every((game) => (game.asennukset as { palvelu: string }[]).every((item) => item.palvelu.length > 0))).toBe(true);
        expect(api.news).toHaveLength(4);
        expect(api.events.map((event) => event.nimi)).toEqual(["Mario Kart -ilta", "CS2-opiskelijaturnaus"]);
        expect(api.gameRequests).toHaveLength(2);
        expect(api.faultReports).toHaveLength(2);
        expect(api.stations.every((station) => station.sijainti !== null)).toBe(true);
        expect(api.stations.find((station) => station.tunnus === "PC-5")!.tila).toBe("huollossa");
        expect(api.images.map((image) => image.laji)).toEqual(["pohjapiirros"]);
        expect(api.poikkeuspaivat.map((item) => item.paiva)).toEqual(["2027-12-24", "2027-12-31"]);
        expect(api.suspensions).toHaveLength(1);

        // Varaukset kuuluvat testikäyttäjille ja osuvat tuleville arkipäiville; tämän päivän varaus, koska kello on 8.00.
        const owners = new Set(testUsers.map((user) => user.id));
        expect(api.bookings.length).toBeGreaterThanOrEqual(8);
        expect(api.bookings.every((booking) => owners.has(booking.kayttaja) && booking.alku > Date.now())).toBe(true);
        expect(api.bookings.find((booking) => booking.pelipiste === "SWITCH")!.kayttotapa).toBe("kasikonsoli");
        const posted = api.calls("POST", "/api/v1/varaukset").map((request) => (request.body as { alku: string }).alku);
        expect(posted).toContain("2027-01-12T10:00:00+02:00");
        expect(posted).toContain("2027-01-11T13:00:00+02:00");
        expect(posted.every((alku) => !alku.startsWith("2027-01-16") && !alku.startsWith("2027-01-17"))).toBe(true);
    });

    it("kriteeri 11: tapahtumat ovat vähintään viikon päässä eivätkä peru testivarauksia", async () => {
        const api = withTestAccounts();
        await seed(api);

        expect(api.events.every((event) => event.alku >= Date.parse("2027-01-18T00:00:00+02:00"))).toBe(true);
        expect(api.bookings.every((booking) => booking.tila === "voimassa")).toBe(true);
    });

    it("kriteeri 12: toinen ajo ei luo kaksoiskappaleita", async () => {
        const api = withTestAccounts();
        await seed(api);
        const first = snapshot(api);

        const log: string[] = [];
        const again = await seed(api, log);

        expect(again.created).toEqual([]);
        expect(again.skipped).toEqual([]);
        expect(snapshot(api)).toEqual(first);
        expect(log).toEqual([]);
    });

    it("kriteeri 12: rajapinnan hylkäämä kohde ohitetaan ja kerrotaan, eikä ajo kaadu", async () => {
        const api = withTestAccounts();
        api.reject("POST", "/api/v1/varaukset", 409, "paivakiintio-taynna");
        const log: string[] = [];

        const report = await seed(api, log);

        expect(report.skipped).toHaveLength(1);
        expect(report.skipped[0]).toContain("409 paivakiintio-taynna");
        expect(log.some((line) => line.includes("ohitettu (409 paivakiintio-taynna)"))).toBe(true);
        expect(api.events).toHaveLength(2);
    });

    it("kriteeri 13: ilman testikäyttäjiä komento pysähtyy virheeseen eikä muuta mitään", async () => {
        const api = new FakeApi();

        await expect(seed(api)).rejects.toThrow("Testikäyttäjät eivät ole käytössä");
        expect(api.requests.filter((request) => request.method !== "GET")).toEqual([]);
    });

    it("kriteeri 11: pohjapiirros on kelvollinen PNG", () => {
        const png = floorPlanPng(64, 36);

        expect([...png.subarray(0, 8)]).toEqual([137, 80, 78, 71, 13, 10, 26, 10]);
        expect(new TextDecoder().decode(png.subarray(12, 16))).toBe("IHDR");
        expect(new DataView(png.buffer, png.byteOffset).getUint32(16)).toBe(64);
        expect(new TextDecoder().decode(png.subarray(png.length - 8, png.length - 4))).toBe("IEND");
    });
});

// Komento `npm run testidata` (spec 015 kriteerit 11–13): luo testidatan käynnissä olevaan API:in testikäyttäjinä.
// Osoite: ympäristömuuttuja PELIHUONE_URL, oletus http://localhost:5011. Node ajaa TypeScript-tiedoston suoraan.
import { seedTestData } from "./testidata.ts";

const baseUrl = process.env.PELIHUONE_URL ?? "http://localhost:5011";
console.log(`Testidata: ${baseUrl}`);

try {
    const report = await seedTestData({ baseUrl, fetchFn: fetch, log: (line) => console.log(line) });
    console.log(`\nLuotiin ${report.created.length}, ohitettiin ${report.skipped.length}.`);
    if (report.created.length === 0 && report.skipped.length === 0) console.log("Testidata oli jo valmiina.");
} catch (error) {
    console.error(`\nVirhe: ${error instanceof Error ? error.message : String(error)}`);
    process.exitCode = 1;
}

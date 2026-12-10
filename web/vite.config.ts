import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

// Kehityksessä /api ohjataan API:lle; käännös menee API:n wwwroot-kansioon, josta API jakaa sen (ADR 0006).
export default defineConfig({
    plugins: [react(), tailwindcss()],
    server: {
        proxy: { "/api": "http://localhost:5011" },
    },
    build: {
        outDir: "../src/Pelihuone.Api/wwwroot",
        emptyOutDir: true,
    },
    test: {
        environment: "jsdom",
        setupFiles: ["./tests/setup.ts"],
        include: ["tests/**/*.test.ts", "tests/**/*.test.tsx"],
        // fonts.css luetaan testissä tekstinä (kuvakkeiden osajoukko); muut tyylit eivät ole testeissä mukana.
        css: { include: [/fonts\.css/] },
        // Selaimen aikavyöhyke on testeissä toinen kuin pelihuoneen, jotta näkyvä aika todistetusti lasketaan Europe/Helsinki-ajassa (spec 010 kriteeri 7).
        env: { TZ: "America/New_York" },
    },
});

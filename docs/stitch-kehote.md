# Stitch-kehote

Ulkoasu suunnitellaan Google Stitchillä ([ADR 0006](adr/0006-kayttoliittyma-reactilla.md), spec 010). Tämä tiedosto sisältää kehotteet, joilla näkymät generoidaan, ja ohjeen mallin tuomiseen repoon.

## Näin käytät

1. Täytä alla kohtaan **Xamkin värit** värikoodit Xamkin graafisesta ohjeistosta (havainnot.md, Avoimet kysymykset). Jos niitä ei vielä ole, jätä paikkamerkit: värit vaihdetaan myöhemmin yhdessä tiedostossa (`web/src/theme/tokens.css`).
2. Avaa Stitch ja luo projekti "Pelihuone".
3. Liitä ensin **Yhteinen pohja** ja sitten **Erä 1**. Generoi sekä mobiili- että työpöytäversio. Kun tulos on hyvä, jatka erillä 2 ja 3 samassa projektissa, jotta tyyli pysyy samana.
4. Pyydä jokaisesta näkymästä myös tumma teema ("Create a dark mode variant of this screen").
5. Tuo malli repoon jommallakummalla tavalla:
    - **MCP (suositus):** repon `.mcp.json` yhdistää Stitchin MCP-palvelimen (`https://stitch.googleapis.com/mcp`) Claude Codeen, kun ympäristömuuttujassa `STITCH_API_KEY` on Stitchin API-avain (Stitch → profiilikuva → Stitch settings → API key → Create key). Avain ei kuulu repoon.
    - **Vienti:** vie jokainen näkymä koodina (HTML + Tailwind) ja tallenna kansioon `web/design/<erä>/<näkymä>.html`.

Stitchin koodi on lähtökohta: data, tekstit ja värit korvataan toteutuksessa rajapinnalla, sanakirjoilla ja tokeneilla (ADR 0006).

## Xamkin värit

```
PRIMARY        = <Xamkin pääväri, esim. #______>
PRIMARY_DARK   = <tumman teeman pääväri>
ACCENT         = <korostusväri>
SURFACE_LIGHT  = <vaalean teeman tausta>
SURFACE_DARK   = <tumman teeman tausta>
FONT           = <Xamkin fontti tai lähin Google Fonts -vastine>
```

## Yhteinen pohja

```
Design a responsive web app called "Pelihuone" for a university campus game room
(Xamk, South-Eastern Finland University of Applied Sciences). Students book one
gaming station (6 PCs: PC-1 … PC-6, one PS5, one Nintendo Switch) for a time slot;
admins organize tournaments that reserve the whole room. Anyone can see what is
free right now and today.

Platform: mobile-first web app that also works on desktop. Output HTML with
Tailwind CSS.

Visual style:
- Use the Xamk brand palette: primary {PRIMARY}, accent {ACCENT}, light surface
  {SURFACE_LIGHT}, dark surface {SURFACE_DARK}, font {FONT}. Clean, calm,
  student-friendly, not "gamer neon".
- Provide both a light and a dark theme with the same layout.
- Define colors as named design tokens (primary, accent, surface, surface-muted,
  text, text-muted, free, busy, maintenance, danger) so they can be swapped later.
- Station status must never rely on color alone: always show a text label and an
  icon ("Vapaa", "Varattu", "Huollossa").
- Accessible: WCAG 2.1 AA contrast, visible focus states, labels on every input,
  large touch targets on mobile.

App shell:
- Mobile: top bar with app name, language toggle "FI | EN" and theme toggle;
  bottom navigation with 4–5 items (Nyt, Päivä, Kartta, Omat, Lisää).
- Desktop: left sidebar with the same items plus admin section when the user is
  an admin.
- Shared components: status chip, station card, day timeline, error banner with
  "Yritä uudelleen" button, empty state, loading skeleton, confirmation dialog,
  toast for success.

All UI text is in Finnish (the default language). Use realistic example data:
opening hours Mon–Fri 7.00–16.00, weekends closed; booking length 30 min – 4 h;
daily quota 4 h; times shown as "10.00–11.00".
```

## Erä 1: Julkiset näkymät

```
Using the same design system, create these screens (mobile and desktop):

1. "Vapaana nyt" (home): grid/list of 8 station cards. Each card: station code,
   platform icon (PC / PS5 / Switch), status chip, "Vapaa klo 14.00 asti" or
   "Varattu klo 11.00 asti". If a tournament is running, a banner at the top:
   "Turnaus käynnissä klo 16.00 asti" and all stations shown busy. Below: latest
   news (2 items) and upcoming events. For visitors, free cards show a button
   "Kirjaudu varataksesi".
2. "Päivä": date picker (prev/next day), opening hours of the day, horizontal
   timeline per station (07–16) showing booked blocks and free gaps; tapping a
   free gap opens booking. Closed day shows "Suljettu". Events shown as a band
   over all stations.
3. "Huonekartta": floor plan image as background with station markers placed on
   a grid; each marker shows code and status. Stations without a position are
   listed under the map.
4. "Tietoa tilasta": room rules as plain text, location text, photo gallery,
   Discord button "Liity Discordiin".
5. "Pelit": list of games; each shows installations (platform, service like
   "Steam", "Oma tili" or "Koulun tili").
6. "Tiedotteet" and "Tapahtumat": simple lists, newest first, "Näytä lisää".
7. "Kirjaudu": two steps. Step 1: email field "Xamk-sähköposti", button
   "Lähetä koodi". Step 2: 6-digit code input, "Kirjaudu", link "Lähetä uusi
   koodi". Error banner examples: "Vain Xamkin osoitteilla voi kirjautua.",
   "Liian monta pyyntöä. Yritä uudelleen 5 minuutin päästä."
```

## Erä 2: Opiskelijan näkymät

```
Using the same design system, create these screens for a logged-in student:

1. "Aloitus" (first login): set display name ("Näyttönimi"), read room rules,
   checkbox "Olen lukenut säännöt", button "Hyväksy ja jatka".
2. "Varaa" (bottom sheet on mobile, dialog on desktop): station, date, start and
   end time (15-minute steps), for Switch a required choice "TV" / "Käsikonsoli",
   summary "Käytät tänään 1 h 30 min / 4 h". Error example inside the form:
   "Piste on jo varattu tälle ajalle."
3. "Omat varaukset": upcoming and ongoing bookings as cards with actions
   "Siirrä", "Pidennä", "Peru" (not started) and "Lopeta nyt" (ongoing).
   Header shows today's used time and remaining quota.
4. "Oma tili": display name, language (Suomi / English), theme (Vaalea / Tumma /
   Järjestelmä), toggle "Ilmoitukset tapahtumista sähköpostiin", "Kirjaudu ulos".
5. "Pelitoiveet": form (game name, reason) and list of wishes with the wisher's
   display name.
6. "Vikailmoitus": choose station from a list, description, "Lähetä"; success
   message "Kiitos! Admin näkee ilmoituksen."
```

## Erä 3: Adminin näkymät

```
Using the same design system, create admin screens (desktop first, but usable
on mobile):

1. "Yleiskuva": date range picker (default this week), usage per station as a
   bar chart (percent of opening hours), usage per day, counts of bookings and
   cancellations by reason, tournament hours; a card "Ilmoitukset: 2 odottaa,
   1 epäonnistui" with button "Lähetä uudelleen".
2. "Tapahtumat": create form (name, description, start, end); after creation a
   list "Peruttiin 3 varausta" (station, time); list of upcoming events with
   "Peru".
3. "Pelipisteet": table of stations (code, platform, status) with actions
   "Huoltoon", "Käyttöön", "Poista"; add form (code, platform); a grid editor
   where tapping a cell places the selected station.
4. "Asetukset": opening hours per weekday (open/close time or closed),
   exception days list with add/remove, booking settings (time unit, min/max
   length, daily quota, booking horizon in days).
5. "Käyttäjät": search by display name or email, result rows (display name,
   role, "Estetty 13.1. asti"), actions "Anna rooli", "Estä" (start, end,
   reason); list of active suspensions with "Poista esto".
6. "Sisältö": tabs "Säännöt" (text editor, note "Uusi versio pitää hyväksyä"),
   "Pelit" (add/edit/delete with installations), "Tiedotteet" (publish/delete),
   "Kuvat" (upload room photos and one floor plan, delete).
7. "Palaute": fault reports and game wishes, newest first.
```


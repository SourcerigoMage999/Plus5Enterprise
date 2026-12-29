# Phase 12.1 — Vizualna provjera 8.1

**PASS** · [Izvornik](canonical.png) · [Desktop](homework-desktop-1536x1024.png) · [Mobitel](homework-mobile-390x844.png) · [Mjerenja](measurements.json)

Izvor je učiteljski PNG 8.1 iz paketa „Za programera - novo”. SHA-256 kopije je u mjerenjima.
Stvarna prijava sintetičkog učitelja, migrirani SQL Server i GET pregleda s šest dodjela.
Koristili smo Edge, hr-HR i America/Los_Angeles za provjeru neovisnosti poslovne zone.
Bez zamjene odgovora, promjena DOM-a ili poslovnih upisa. Na obje širine nakon snimanja
otvoren je tab Kasne i uspoređen broj prikazanih redaka sa stvarnim filtriranim odgovorom.

| Prikaz | Širina dokumenta / prikaza | API | Preklapanje akcija i profila | Greške |
| --- | --- | --- | --- | --- |
| 1536 × 1024 | 1536 / 1536 | 200 | nema | 0 |
| 390 × 844 | 390 / 390 | 200 | nema | 0 |

## Usporedba s 8.1

Na desktopu su zadržani žuti odabir modula, putanja, naslov, pretraga i filtri ispod profila,
šest tabova s plavom aktivnom crtom, središnji redovi s datumima, kontekstom, statusom i napretkom
te desni Brzi pregled i Rokovi. Mobilni prikaz slaže tabove u dva reda, polja u kartice i sažetak
ispod popisa. Snimka prikazuje početak stranice.

Grupni primjer 3/6 odvojeno prikazuje jedan rad za pregled, jednu predaju sa zakašnjenjem i
prekoračen rok s radovima koji nedostaju. Nacrt prikazuje crticu. SA pravila određuju tab Za pregled,
168-satni prozor i radne brojače. Sekcija Rokovi otvara filtrirani popis. Izrada, detalj, izbornik
akcija, rezultati, vrijeme predaje i graf tema čekaju vlastite podatke i odobrenja.

Runner je [phase121.mjs](../../../frontend/tests/visual/phase121.mjs). Traži izoliranu bazu i
sintetičke podatke iz SeedHomeworkAsync, lokalni Playwright, Edge i varijable iz zaglavlja skripte.
Pristupne podatke dostavlja isključivo lokalni proces.

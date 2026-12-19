# Phase 11.1 — Visual acceptance za 7.1 Povijest sati

**PASS — 2026-12-14.** Stvarni Edge, redovna Teacher prijava i čitanje stvarnih završnih
zapisa iz izolirane razvojne SQL baze. Scenarij prikazuje održani i poništeni sat te
skrivenu Deferred točnost. Globalni ulaz vodi kroz Ploču. Iz retka je otvoren postojeći
10.5 zapis završetka i potvrđen povratak u povijest.

| Dokaz | Viewport | Document scroll width / client width | History GET |
| --- | --- | --- | --- |
| [Desktop](lesson-history-desktop-1536x1024.png) | 1536 × 1024 | 1536 / 1536 | 200 |
| [Mobile](lesson-history-mobile-390x844.png) | 390 × 844 | 390 / 390 | 200 |

Nula browser grešaka i poslovnih upisa u snimanom scenariju. Kontrole pretrage, filtara
i pripreme sata ne preklapaju globalni profil. [Mjerenja](measurements.json).

## Usporedba s canonicalom

[Canonical 7.1](canonical.png) iz učiteljskog paketa zadržan je u izvornom obliku.
SHA-256 `245c3a37907d7774ba1fca0f0fd3155b68a1b304963d81b4909e0384149ecb88`.
Očuvani su breadcrumb, istaknuti datum, red s kontekstom, trajanje, cilj, točnost,
akcija otvaranja zapisa, donja paginacija i desni Brzi pregled. Mobilni prikaz slaže
redak i metrike u stupce unutar širine ekrana, a Brzi pregled ispod popisa.

Odobrene razlike uključuju postojeći PLUS 5 shell i DS-001 akcije, dva stvarna retka
demo povijesti, audit oznaku za poništeni sat i tekstualnu Deferred točnost. Brzi pregled
koristi potvrđene brojače i trajanje. Prosjek točnosti kroz više sati, rangirane teme i
izvedeni uvidi čekaju zasebne definicije. „Otvori zapis sata” privremeno koristi 10.5
odredište. Zaseban detalj 7.2, budući korisni linkovi i akcije izvan 11.1 čekaju svoje faze.

# Phase 10.3 — Visual acceptance

**PASS.** Edge je učitao stvarni frontend, prijavio testnog Teachera i otvorio
dijagnostiku preko imena učenika na Ploči. Obje snimke prikazuju stvarne Quick Check
pokušaje i commitani ispravak iz izolirane SQL baze. Testni podaci nastali su kroz
postojeće Phase 10.2 runtime servise. Tijekom browser provjere dijagnostika je izvršila
samo čitanje. Povratak na Ploču potvrđen je na obje rezolucije.

| Snimka | `scrollWidth / clientWidth` | Prikaz |
|---|---|---|
| [Desktop 1536 × 1024](student-diagnostic-desktop-1536x1024.png) | `1536 / 1536` | Kontekst, odabrana aktivnost, sažetak i proširena povijest pokušaja s ispravkom. |
| [Mobile 390 × 844](student-diagnostic-mobile-390x844.png) | `390 / 390` | Vertikalno složeni odgovori i ispravak, uz početak drugog segmenta. Fokus snimke je na pokušajima pa je mobilni viewport pomaknut prema dolje. |

[Mjerenja](measurements.json) bilježe HTTP 200, nula browser grešaka, nula poslovnih
upisa iz browsera i odsutnost preklapanja između akcija ekrana i globalnog profila.

## Usporedba s canonical ekranom 6.3

[Canonical PNG](canonical.png) je neizmijenjena kopija izvornog `6.3 Pregled rada pojedinog učenika.png`.
SHA-256 `699fc74b5e7470c509b669fe827514e557e96b4dc40c4e74b74f6047cafd1a78`.

Desktop zadržava putanju, naglasak na odabranom učeniku i aktivnosti, glavni prikaz
odgovora te desni sažetak i brze akcije. Mobilni raspored slaže sadržaj u jednu kolonu.
Postojeći PLUS 5 shell i pravilo DS-001 određuju poziciju profila i odmak akcija.

V1 koristi proširive kartice grupirane prema točnom materijalu i zadatku. Kartice
prikazuju predane pokušaje i ispravke koje dijagnostika smije vidjeti. Canonical tabovi
za hintove, vrijeme odgovaranja i bilješke, prikaz ključa odgovora i objašnjenja,
pregled prethodnih sati, nove intervencije te kontrole sažetka i završetka sata
pripadaju širem source scenariju izvan odobrene granice Phase 10.3.

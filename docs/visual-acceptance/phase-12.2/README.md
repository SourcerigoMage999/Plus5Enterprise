# Phase 12.2 · Vizualna provjera ekrana 8.2

[Izvorni prikaz 8.2](canonical.png) · [Desktop](homework-desktop-1536x1024.png) · [Mobilni prikaz](homework-mobile-390x844.png) · [Mjerenja i SHA-256 izvora](measurements.json)

U oba prikaza učitelj se prijavio kroz stvarnu prijavu u Edgeu, iz 8.1 otvorio uređivač, odabrao dvoje učenika iz iste grupe i unio naslov, cilj, upute za rad u bilježnici i rok. Snimke prikazuju odabir prije potvrde. Nakon snimanja učitelj je otvorio poslužiteljski pregled, potvrdio dodjelu i vidio novu zadaću u 8.1. Dvije stvarne dodjele na izoliranoj SQL bazi s testnim podacima. [Scenarij](../../../frontend/tests/visual/phase122.mjs) zahtijeva zasebnu testnu bazu i Teacher račun. Koristi stvarni API bez presretanja ili zamjene DOM-a.

| Prikaz | Širina dokumenta / prikaza | Preklapanje s profilom | Pregled / aktivacija | Povratak |
| --- | --- | --- | --- | --- |
| 1536 × 1024 | 1536 / 1536 | 0 | 200 / 200 | PASS |
| 390 × 844 | 390 / 390 | 0 | 200 / 200 | PASS |

Greške preglednika 0. Obje snimke počinju na vrhu stranice. Donja polja dostupna su vertikalnim pomicanjem.

## Usporedba s 8.2

Naslov, istaknuta navigacija, akcije ispod profila, primatelji, sadržaj i desni pregled prate predložak. Na mobitelu su akcije u dva reda, a pregled slijedi obrazac. U odnosu na PNG, zajednička navigacija ima veći logotip i profil, grupni odabir prikazuje stvarne članove, a glavni gumb vodi na obvezni pregled. Odabran je tekstualni način rada. Biblioteka se otvara na zahtjev. Rok i upute su u istom odjeljku. Prikaz znanja proizlazi iz postojećih referenci zadatka. Izrada materijala koristi postojeći editor. Obavijesti i automatska vidljivost čekaju zasebnu odluku.

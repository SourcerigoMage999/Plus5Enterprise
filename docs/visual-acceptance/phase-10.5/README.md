# Phase 10.5 — Visual acceptance

Edge je sa stvarnom Teacher prijavom otvorio završetak sata s Ploče. Izolirana SQL
baza sadržavala je Ready plan, djelomično izvedenu aktivnost, preskočenu aktivnost
i korigirani Quick Check. Snimke prikazuju pregled prije potvrde, s isključenim
odabirom Evidencea. Nakon mobilne snimke browser je potvrdio završetak, otvorio
sačuvani zapis, izvršio poništavanje uz dvije potvrde i učitao originalni zapis s
oznakom poništavanja. Oba POST-a vratila su HTTP 200.

| Snimka | `scrollWidth / clientWidth` | Prikaz |
|---|---|---|
| [Desktop 1536 × 1024](lesson-closure-desktop-1536x1024.png) | `1536 / 1536` | Usporedba plana i izvedbe, zaključni obrazac i opcionalni Evidence odabir u dva stupca. |
| [Mobile 390 × 844](lesson-closure-mobile-390x844.png) | `390 / 390` | Jedna kolona. Viewport je pomaknut do Evidence odabira. |

[Mjerenja](measurements.json) bilježe HTTP 200 na oba pregleda, nula browser grešaka
i odsutnost preklapanja akcija s profilom. Preview je read-only. Dva poslovna
upisa pripadaju namjerno izvršenom testnom scenariju završetka i poništavanja.

## Usporedba s canonical ekranom 6.5

[Canonical PNG](canonical.png) je neizmijenjena kopija izvornog
`6.5 Završetak sata.png`. SHA-256 `b5769923f4d6ffa147a5dc7bd8776e0986ca7cb93e3bd3b362599d20a05c5e63`.

V1 zadržava putanju s Ploče, obavijest da sat još traje, usporedbu planiranih i
izvedenih aktivnosti, status cilja i završne bilješke. Desni stupac služi za
eksplicitni Evidence odabir. Vremenske mjere i grupni rezultati dostupni su preko
detaljnog sažetka 10.4. Završna akcija je uz obavezne potvrde na kraju obrasca.
Domaća zadaća je tekstualni prijedlog, a follow-up spremljena namjera.

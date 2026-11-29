# Phase 10.2 visual acceptance

Snimke prikazuju stvarno izvođenje planirane aktivnosti na PLUS 5 Ploči. Učiteljska prijava
i čitanje stanja išli su kroz stvarni API i SQL Server. Na desktopu je pokrenuta postojeća
aktivnost, a mobilni prikaz oporavio je isto spremljeno stanje. Tijekom snimanja nije bilo
dodatnih poslovnih upisa, presretanja API-ja ni izmjena DOM-a.

- [Desktop 1536×1024](activity-runtime-desktop-1536x1024.png)
- [Mobile 390×844](activity-runtime-mobile-390x844.png)
- [Canonical 6.2 Aktivnosti na ploči](canonical.png)
- [Mjerenja](measurements.json)

Desktop zadržava timeline lijevo, radnu zonu u sredini i kontekst sudionika desno.
Na mobilnom prikazu stupci se slažu okomito. Screenshot je pomaknut do radne zone kako bi
se vidjele kontrole aktivne faze. Document overflow, preklapanje header akcija i browser
greške nisu zabilježeni.

Canonical prikazuje Quick Check s rezultatima grupe. Lokalna snimljena aktivnost nema
pridruženi procjenjivi materijal pa prikazuje stvarno stanje bez rezultata. Quick Check,
odgođeni feedback i odvojeni grupni Attempts pokriveni su ciljanim frontend i SQL testovima.
Detaljna dijagnostika, sažetak i završetak sata još pripadaju kasnijim fazama.

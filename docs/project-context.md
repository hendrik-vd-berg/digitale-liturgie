# Projectcontext — Digitale Liturgie

## Doel en gebruikers

Digitale Liturgie is een webapp van de Gereformeerde Kerk Urk waarmee blinde en slechtziende bezoekers de liturgie van kerkdiensten kunnen meelezen, bijvoorbeeld op een smartphone of tablet. De ontwikkelaar is zelf blind en is ook een primaire gebruiker, en is ervaren C#/.NET-ontwikkelaar.

Live versie: <https://liturgie.gku-pkn.nl>.

## Richting voor de nieuwe versie

- De nieuwe versie wordt gebouwd op .NET 11 / ASP.NET Core 11.
- De live versie mag worden geraadpleegd om bestaand gedrag en functionaliteit te begrijpen.
- De huidige technische opzet is geen blauwdruk: ontwerp de nieuwe versie kritisch en modern, met zo min mogelijk historische bagage.
- Toegankelijk gebruik voor blinde en slechtziende mensen is een productvereiste, geen latere polish.
- Afkondigingen zijn sinds kort ook beschikbaar via het GKU-portaal. De integratie daarvan is een aanleiding voor de nieuwe versie en kan uitbreiding van `GKUPortaalClient` vereisen.
- De Bijbel- en liedbundelrepositories zijn overgenomen en naar .NET 11 bijgewerkt. Verwachting is dat ze grotendeels direct herbruikbaar zijn; dit is nog niet inhoudelijk of technisch gevalideerd.
- Oude service-/factorycode staat in `DigitaleLiturgie/Services/` en de oude interpreters staan in `LiturgieOnderdeelInterpretation/`. Deze code is beschikbaar als functionele referentie; de nieuwe architectuur hoeft de oude structuur niet over te nemen.

## Huidige startbestanden (waargenomen)

De solution bevat `DigitaleLiturgie` (Razor Pages), `GKUPortaalClient`, `BijbelRepository`, `LiedbundelsRepository`, `LiturgieOnderdeelInterpretation` en `Models`. De webapp is nog de standaard Razor Pages-startpagina. `GKUPortaalClient` bevat al DTO's en API-aanroepen voor diensten en dagen. Er zijn geen testprojecten aangetroffen. Dit bestand is de eerste projectdocumentatie voor de nieuwe versie.

Dit is een inventarisatie van de huidige startbestanden, geen keuze voor de uiteindelijke architectuur. De live versie is alleen referentie voor gedrag; technische keuzes worden opnieuw beoordeeld.

## Interpretatie van liederen en schriftlezingen: aangetroffen oude code

De services in `DigitaleLiturgie/Services/` laten de huidige gegevensstroom zien:

- `DienstModelFactory` bewaart de ruwe verwijzingen `ScriptureReading` en `ScriptureText` bij de dienstgegevens en gebruikt `SchriftlezingInterpreter` om deze om te zetten naar een of meer boek-/hoofdstuk-/versbereiken.
- `LiturgieOnderdeelModelFactory` haalt bijbelverzen uit `BijbelRepository` aan de hand van die bereiken. De ruwe verwijzingen vormen de kopteksten van de tekstblokken.
- Liederen worden afzonderlijk verwerkt via `LiedInterpreter` en `LiedbundelsRepository`.
- De oude factory maakt Bijbelteksten eerst aan en liederen daarna in aparte verzamelingen; deze code bouwt dus niet zelf de uiteindelijke afwisseling van liederen en schriftlezingen. De nieuwe afgesproken plaatsing na het vierde lied is een presentatielaag-/samenstelregel.
- Als het ophalen van een geïnterpreteerd tekstblok of lied een exception geeft, logt de factory die en laat dat volledige onderdeel weg. De oorspronkelijke dienstverwijzing blijft wel behouden. Dit is waargenomen oud gedrag, geen besluit voor de nieuwe versie.

De parser zelf staat in `LiturgieOnderdeelInterpretation/SchriftlezingInterpreter.cs`. Deze zoekt boeknamen op basis van `BijbelRepository.BijbelboekNamen`, herkent enkele afkortingen/aliassen en zet gevonden hoofdstuk-/versverwijzingen om naar gestructureerde bereiken. `DienstModelFactory` bewaart daarnaast de oorspronkelijke tekst van `ScriptureReading` en `ScriptureText` in het dienstenmodel, zodat toelichtende tekst bij de verwijzing in het overzicht kan blijven staan. De parser bouwt de volledige lezing alleen op voor de herkende verwijzingen.

In de oude factory wordt een fout bij het ophalen van een tekstblok gelogd en wordt dat blok weggelaten; de ruwe verwijzing in de dienstgegevens blijft wel bestaan. **Besluit nieuwe versie:** als een Bijbelverwijzing niet kan worden geïnterpreteerd of de volledige tekst niet kan worden opgehaald, blijft de rest van de dienst bruikbaar en wordt duidelijk gemeld dat de volledige tekst ontbreekt. De ruwe verwijzing blijft zichtbaar. Als een liedtekst niet kan worden gevonden, blijft de rest van de dienst eveneens beschikbaar en wordt gemeld dat de liedtekst ontbreekt. De precieze meldingen worden bij implementatie bepaald. Testdekking voor deze oude interpretercode is niet aangetroffen.

## Architectuurbesluit: servergerenderde Razor Pages

De nieuwe webweergave wordt gebouwd met server-gerenderde Razor Pages en minimale JavaScript. De gebruikersstromen zijn vooral lezen: diensten tonen, historisch zoeken met GET-filters, afkondigingen open-/dichtklappen en een HTML-bestand downloaden. Server-rendering biedt schermlezers direct volledige HTML en houdt browsernavigatie eenvoudig; een SPA-laag is voor de huidige vereisten niet nodig.

Bootstrap-componenten die bij de Razor-webapp beschikbaar zijn, mogen worden gebruikt waar ze passen. De ontwikkelaar verwacht dat de standaardcomponenten goed toegankelijk zijn; de concrete gekozen componenten en hun gebruik worden alsnog binnen de WCAG-toetsing gevalideerd. Het bestaande Razor Pages-skelet is niet op zichzelf de reden voor deze keuze.

## Deployment

- De app draait uiteindelijk als Docker-container op de server die `https://liturgie.gku-pkn.nl` bedient.
- De ontwikkelaar bouwt en publiceert de containerimage naar Docker Hub.
- De beheerder op de server haalt de nieuwe versie op en zet die in productie.
- Er is geen aparte staging-/testserver; de ontwikkelaar test lokaal voordat een image wordt gepubliceerd.
- Gebruik versie-tags voor Docker Hub-images, zodat de uitgerolde versie herkenbaar en terug te draaien is. Een `latest`-tag kan daarnaast als snelkoppeling worden bijgewerkt. De precieze naamgeving is nog niet vastgelegd.

## Live versie: eerste inspectie

Gecontroleerd op 21 november 2026; dit is een momentopname, geen diagnose van de oorzaak.

- De startpagina geeft HTTP 200 en biedt routes naar Bethelkerk, Petrakerk, De Poort en historisch zoeken.
- De routes `/Bethelkerk`, `/Petrakerk` en `/Poort` gaven bij een test met de suffix `.json` alle drie HTTP 500. De actuele-dienstroutes mét suffix gaven via de API HTTP 404; de suffix is inmiddels verwijderd en de huidige broncode vraagt de routes zonder suffix op. De waargenomen 500 kwam dus voort uit die test met de onjuiste suffix.
- `/Zoek` geeft HTTP 200. De pagina biedt filters voor kerkgebouw, jaar en maand; de resultaten zijn ingedeeld met de kolommen Tijdstip, Voorganger, Schriftlezing en Tekst.
- De algemene navigatie biedt ook bediening voor grotere/kleinere tekst en hoog contrast.

Deze waarnemingen kunnen helpen bestaand gebruikersgedrag en gewenste functionaliteit te inventariseren, maar leggen niet vast dat de nieuwe versie dezelfde pagina-indeling of implementatie moet volgen.

## Startpagina en doelgroep

- De startpagina behoudt de huidige eerste stap: de gebruiker kiest één van de drie kerkgebouwen om de liturgie te openen. Presenteer de keuze als drie responsive cards met een foto van het kerkgebouw, een duidelijke naam en een bruikbare link; behoud toetsenbordbediening en een duidelijke focusweergave. De foto’s zijn afkomstig van de officiële GKU-pkn-site: [Bethelkerk](https://www.gku-pkn.nl/kerkgebouwen-gku/bethelkerk/), [Petrakerk](https://www.gku-pkn.nl/kerkgebouwen-gku/petrakerk/) en [De Poort](https://www.gku-pkn.nl/kerkgebouwen-gku/kerkelijk-centrum-de-poort/). De geselecteerde foto’s staan lokaal in `DigitaleLiturgie/wwwroot/images/kerken/`, zodat de startpagina tijdens gebruik niet afhankelijk is van externe afbeeldingsverzoeken. Voor Bethel en Petra zijn bredere beelden uit de GKU-slider gebruikt; de regenboogfoto van De Poort blijft behouden. De zichtbare kerknaam moet de linknaam leveren; gebruik een lege alt-tekst voor een foto die daarbij alleen decoratief is. De Bethel- en Petrakerk-kaarten gebruiken bredere foto’s van de officiële site; geef alle kaartfoto’s in de UI dezelfde responsieve hoogte en snijd ze passend bij zodat de Poortfoto niet kleiner oogt. Houd rond de welkomsttekst voldoende responsieve zijmarge.
- De startpagina moet duidelijk maken voor wie de app is en wat die biedt. De ontwikkelaar keurt de huidige introductietekst goed om over te nemen:

  > Wanneer u moeite heeft om uit een papieren Bijbel, Psalmboek of liedbundel te lezen, kunt u hier de liturgie van de huidige of eerstvolgende dienst in digitale vorm lezen. Kies hieronder één van de kerkgebouwen waarvan u de liturgie wilt lezen.
- De nieuwe versie moet instelbare tekstgrootte en contrastmodi bieden. Dit zijn belangrijke functies voor slechtziende gebruikers. De functionaliteit blijft; de oude technische implementatie is geen voorbeeld of randvoorwaarde en wordt niet onderzocht.
- Tekstvergroting geldt alleen voor de inhoudelijke tekst, niet voor navigatie en bediening. Gebruik duidelijke labels voor de knoppen om tekst te vergroten en te verkleinen, plus een knop om direct naar de standaardtekstgrootte terug te keren.
- **Besluit voor tekstgroottes:** standaard 100%, verhogen/verkleinen in stappen van 25 procentpunten tot maximaal 400% (125%, 150%, 175%, …, 400%). De voorkeur blijft bewaard; inhoud moet op alle stappen terugvloeien zonder horizontaal scrollen.
- Contrastmodi veranderen tekstkleur en achtergrond van het inhoudelijke leesvlak. Navigatie en bedieningsknoppen blijven in de GKU-basisweergave, met voldoende contrast.
- Contrastkeuzes: GKU-standaard; nachtmodus; zwart op wit; wit op zwart; blauw op geel; geel op blauw; geel op zwart; zwart op geel. De GKU-standaard is de beginweergave en moet altijd opnieuw gekozen kunnen worden. De contraststand wordt gekozen via één compacte, duidelijk gelabelde selector in plaats van losse knoppen per stand; een keuze wordt direct toegepast, zonder aparte bevestigingsknop.
- **Voorgestelde leesvlakpaletten** (voorgrond/tekst, achtergrond): GKU-geïnspireerd `#333333` / `#FFFFFF` (12,63:1); nachtmodus `#F5F5F5` / `#121212` (17,18:1); wit op zwart `#FFFFFF` / `#000000` (21:1); zwart op wit `#000000` / `#FFFFFF` (21:1); blauw op geel `#000080` / `#FFFF00` (14,91:1); geel op blauw `#FFFF00` / `#000080` (14,91:1); geel op zwart `#FFFF00` / `#000000` (19,56:1); zwart op geel `#000000` / `#FFFF00` (19,56:1). De GKU-palet is een toegankelijke benadering, geen exacte reproductie van alle kleuren van de huisstijl.
- De genoemde tekst-/achtergrondparen zijn berekend met de WCAG-sRGB-contrastformule en halen elk minimaal 4,5:1 voor gewone tekst (WCAG 2.2 SC 1.4.3 AA). Dit bewijst niet op zichzelf dat de pagina conform is: toets ook links, focus, bediening, niet-tekstuele componenten en de werkelijk gerenderde combinaties; voor niet-tekstuele bedieningselementen geldt onder meer SC 1.4.11.
- Tekst- en contrastbediening worden per pagina in een herkenbare sectie ‘Weergave’ gegroepeerd. Op smalle schermen, zoals doorgaans op smartphones, is die sectie standaard ingeklapt; op brede schermen is ze standaard zichtbaar. Kies de breakpoint op basis van beschikbare viewportbreedte met responsive Bootstrap-ondersteuning, niet via detectie van het apparaatstype. Toets de bediening met toetsenbord en schermlezer.
- De gekozen tekstgrootte en contrastinstelling blijven bewaard voor een volgend bezoek. De manier en reikwijdte van bewaren zijn nog geen implementatiebesluiten. De instellingen werken onafhankelijk: teruggaan naar de GKU-contraststand verandert de tekstgrootte niet.
- Tekstvergroting moet vloeiend terugvloeien binnen de beschikbare schermbreedte. Ook bij zeer grote letters mag de gebruiker niet horizontaal hoeven scrollen om regels te lezen; extra verticaal scrollen is acceptabel.
- WCAG 2.2 AA 1.4.4 vereist dat tekst tot 200% kan worden vergroot zonder verlies van inhoud of functionaliteit. WCAG 2.2 AA 1.4.10 vereist voor verticaal scrollende inhoud reflow zonder tweedimensionaal scrollen bij een breedte van 320 CSS-pixels (equivalent aan 400% zoom op een 1280 CSS-pixel viewport). WCAG stelt geen maximum in voor een optionele vergrotingsbediening van de app. Test de eigen tekstvergroting én browserzoom op kleine schermen; extra verticale scroll is acceptabel.
- De website <https://www.gku-pkn.nl> is de visuele merk-/stijlreferentie. Toegankelijkheid, leesbaarheid en bruikbaar contrast gaan vóór het exact kopiëren van de vormgeving.
- De footer vermeldt `&copy; Copyright 2026, Gereformeerde Kerk Urk, Nederland`; de naam Gereformeerde Kerk Urk linkt naar <https://www.gku-pkn.nl>.
- De GKU-geïnspireerde weergave is de standaard voor nieuwe bezoekers. De gebruiker kan vanuit elke contrastmodus terugkeren naar die standaardweergave; de gekozen voorkeur blijft bewaard.
- **Toegankelijkheidsdoel:** volg de meest recente toepasselijke W3C-aanbevelingen. Bij controle op 21 november 2026 is WCAG 2.2 niveau AA de meest recente toetsbare W3C-aanbeveling; WCAG 3.0 is op dat moment een Working Draft en vervangt WCAG 2.2 niet. Controleer bij implementatie opnieuw de W3C-status. Bronnen: [WCAG 2.2](https://www.w3.org/TR/WCAG22/), [WCAG 2.2 SC 1.4.3 Contrast (Minimum)](https://www.w3.org/TR/WCAG22/#contrast-minimum), [WCAG 2.2 SC 1.4.11 Non-text Contrast](https://www.w3.org/TR/WCAG22/#non-text-contrast) en [WCAG 3.0](https://www.w3.org/TR/wcag-3.0/).

## Lokale huidige versie: eerste functionele inspectie

Gecontroleerd via `https://localhost:7008` op 21 november 2026. Dit is de door de ontwikkelaar lokaal gestarte huidige versie en staat los van de eerder gecontroleerde live-host.

- De startpagina biedt keuzes voor Bethelkerk, Petrakerk, De Poort en historisch zoeken.
- De drie kerkpagina's gaven HTTP 200 en toonden ieder de eerstvolgende dienst (op dat moment zondag 22 november 2026 om 10:00 uur).
- Een dienstpagina bevat dienstdatum/-tijd, kerk, voorganger en organist; waar beschikbaar ook thema. Daarna volgen collecte, schriftlezing en tekst, liederen met coupletten en de volledige tekst van de schriftlezingen.
- De algemene navigatie bevat links naar de andere kerkpagina's en historische diensten. Er zijn ook bedieningselementen voor tekstgrootte en hoog contrast.
- In de geïnspecteerde HTML waren `header`, `nav`, `main` en `footer` aanwezig. De hoofdtitel van een dienstpagina was een `h3`, zonder `h1` of `h2`; lied- en lezingkoppen waren `h4`. Er waren geen inklapbare afkondigingen in de getoonde dienstrespons.
- De zoekpagina bevat een GET-formulier met kerk-, jaar- en maandfilters en een resultatentabel. Een gesimuleerde formulieraanvraag voor Bethelkerk, januari 2025 gaf lokaal en op de live site HTTP 200 met 9 resultaten. Aanvragen met filters leeg of deels ingevuld gaven lokaal HTTP 200 en de instructie om filters te gebruiken. De HTML-respons zelf is klein (circa 14–17 KB); deze HTTP-controles testen niet of Chrome de pagina goed rendert.

Dit beschrijft alleen wat op dat moment via de lokale pagina's werd getoond. Het is een functionele referentie, geen verplichting om de bestaande indeling of headingniveaus over te nemen. Voor de nieuwe versie is een duidelijke koppenstructuur, beginnend met een passende paginatitel, een aandachtspunt voor toetsenbord- en schermlezergebruik.

## Bekend browserprobleem in de oude applicatie

Bij het activeren van de knop Zoeken sluit Google Chrome volgens de ontwikkelaar volledig af, zowel op de lokaal gestarte oude versie als op de live site. Dit is gemeld met zowel JAWS als NVDA. Dezelfde zoekfunctie blijft werken in Safari op iPhone en in Microsoft Edge. De oorzaak is niet onderzocht.

Dit probleem is buiten scope voor de oude applicatie en wordt niet verder onderzocht of opgelost. Alleen als Chrome ook bij de nieuwe versie crasht, pakken we het daar op. De eerdere HTTP-controle bevestigde alleen dat de server geldige zoekresultaten terugstuurt; deze stelde de browsercrash niet vast.

## GKU-portaal-API: eerste controle

De bestaande `GKUPortaalClient` stelt de basis-URL in via configuratie `GkuPortaalApi:Url`. De code vraagt onder andere deze routes op:

- `services/current/{kerkId}` voor de actuele dienst (zonder `.json`-suffix);
- `services/{serviceId}` voor een dienst op ID;
- `days?churchId={id}&startDate={dd-MM-yyyy}&endDate={dd-MM-yyyy}` voor dagen/diensten in een periode.

De enum-ID's zijn `Poort = 1`, `Petrakerk = 2` en `Bethelkerk = 3`.

Een rechtstreekse HTTP-controle op `https://gku-api.gku-pkn.nl` liet zien:

- `GET /services/current/1.json`, `/2.json` en `/3.json` geeft HTTP 404;
- dezelfde routes zonder `.json` geven HTTP 200 en JSON met de actuele diensten;
- `GET /services/{id}` geeft HTTP 200;
- een periodeaanvraag via de `days`-route geeft HTTP 200.

De ontwikkelaar had de `.json`-suffix zelf al verwijderd; de HTTP 500 ontstond toen destijds met de suffixed route werd getest. De suffix-route geeft via de API 404. De huidige broncode in deze repository gebruikt in `ApiClient.GetAsync(Kerk)` de juiste route zonder suffix.

Volgens de ontwikkelaar geeft `services/current/{churchId}` de huidige dienst terug als die er is, anders de eerstvolgende dienst. De kerkpagina toont dus de dienst die de portal voor die kerk als huidig/eerstvolgend aanmerkt; de gebruiker hoeft niet zelf tussen meerdere diensten te kiezen. Als het portaal de dienst niet kan leveren, toont de app een duidelijke foutmelding in plaats van verouderde dienstgegevens.

Voor de nieuwe versie moet het actuele API-contract worden vastgesteld en getest; neem de bestaande routevorm niet automatisch over. Dit is geen implementatiebesluit over de nieuwe client.

## Historische diensten en afkondigingen: eerste API-controle

### Historische diensten

De bestaande `GetDaysAsync`-route (`days?churchId=...&startDate=...&endDate=...`) werkt ook voor historische periodes. Rechtstreekse controles voor januari 2020 en januari 2025 gaven HTTP 200 en diensten per dag. Een dienst-ID uit de historische lijst kon daarna met `GET /services/{serviceId}` worden opgehaald (controle: `/services/6485`, HTTP 200). De `GKUPortalClient` bevat dus al ondersteuning voor deze API-opvraag.

**Productvereiste:** zoeken naar diensten uit het verleden moet in de eerste versie van de nieuwe app beschikbaar zijn, met filters voor kerk, jaar en maand zoals in de huidige versie. Bij openen worden het huidige jaar en de huidige maand ingevuld; de gebruiker hoeft alleen nog een kerk te kiezen. Zodra alle filters zijn ingevuld, wordt direct gezocht; een aparte zoekknop is overbodig. Vorige/volgende-maandnavigatie vernieuwt de resultaten eveneens direct. Resultaten tonen tijdstip, voorganger, Schriftlezing en tekstverwijzing zoals in de huidige versie, met een responsieve indeling, chronologisch van vroeg naar laat op datum en tijd. De huidige code en API lijken de benodigde opvraag grotendeels te ondersteunen. Paginering, maximale periodegrootte en uitzonderlijke datumgrenzen zijn niet onderzocht.

Een dienst uit de zoekresultaten opent in de huidige app een volledige liturgiepagina via `/Dienst/{serviceId}`. Dit is gecontroleerd met dienst 6485 (Bethelkerk, 1 januari 2025): zowel lokaal als op de live site gaf de route HTTP 200 en toonde dienstgegevens, liederen en Bijbelteksten. Een expliciete link terug naar de resultaten is niet nodig; de gebruiker kan de browser-terugknop gebruiken.

### Afkondigingen

De opgegeven route `GET /announcements/today/{churchId}` werkt voor kerk-ID's 1, 2 en 3 en gaf bij controle HTTP 200 met een lege lijst. Toevoegen van `?test=true` gaf voor alle drie HTTP 200 met dezelfde zes voorbeelditems. De voorbeeldobjecten bevatten onder andere `id`, `title`, `text`, `dayId`, `announcementTypeId`, `displayMomentId` en `churchIds`. In de voorbeelddata zijn de ID's negatief, `dayId` is `0`, `day` is `null` en `churchIds` is leeg; betekenis van de enumvelden en filtering per kerk is daarmee niet vastgesteld. De `test=true`-respons is voorbeelddata en geen bewijs dat productie-afkondigingen of kerkfiltering zich hetzelfde gedragen.

#### Verkenning van mogelijke historische afkondigingsroutes

Voor Bethelkerk op 15 november 2026 gaf `days?churchId=3&startDate=15-11-2026&endDate=15-11-2026` `dayId=1397` terug. De voorgestelde route `/announcements/day/1397/{kerkId}` gaf voor kerk-ID's 1, 2 en 3 HTTP 404. Ook enkele nabije routevormen (`/announcements/day/1397`, `/announcements/day/3/1397`, `/announcements/1397/3`, `/announcements/3/1397` en queryvarianten met `dayId=1397`) leverden geen openbare historische lijst op: de meeste gaven 404; `/announcements` en `/announcements/1397` gaven HTTP 401 zonder authenticatie. De betekenis van de 401-respons is niet vast te stellen zonder API-contract of geldige autorisatie; ook `GET /announcements?dayId=1397&churchId=3` gaf HTTP 401. Dit bewijst dus niet dat historische afkondigingen bestaan of ontbreken.

De API-routes en voorbeeldrespons zijn deels verkend; de volledige afkondigingscontracten, betekenis van velden, sortering en foutgedrag blijven open. De gebruiker wil bij het ophalen van een dienst via `services/current/{churchId}` of `services/{serviceId}` ook `announcements/today/{churchId}` opvragen. Volgens de huidige kennis van de gebruiker bevat iedere afkondiging een `dayId` dat overeenkomt met de `dayId` van `services/current/{churchId}` voor dezelfde dienstdag; een afwijkende `dayId` duidt volgens deze verwachting op een andere dag. Dit moet nog worden gecontroleerd zodra de API echte, niet-lege afkondigingen levert. De voorbeeldrespons (`dayId=0`, `day=null`) bevestigt de relatie niet. Als de controle slaagt, koppelt de app afkondigingen op gelijke `dayId`; historische afkondigingen zijn nog niet aangetoond.

## Liturgie lezen, afkondigingen en bewaren

### Op de liturgiepagina

- Afkondigingen worden aangeboden op dezelfde pagina als de liturgie van de dienst, alleen wanneer hun `dayId` overeenkomt met de `dayId` van de opgehaalde dienst. Deze koppelregel wordt nog met niet-lege productiegegevens gecontroleerd; een afwijkende `dayId` betekent volgens de huidige verwachting een andere dag.
- Bij een overeenkomstige `dayId` staan de GKU-portaalafkondigingen onder de dienstgegevens en vóór het eerste lied. Het gaat doorgaans om aangekondigde activiteiten die vóór de dienst op de beamer worden getoond.
- Deze portaalafkondigingen zijn iets anders dan de mondelinge afkondigingen die na het intochtslied in de kerk worden voorgelezen. Die mondelinge afkondigingen komen niet uit het portaal en worden niet door de app weergegeven.
- Op de webpagina wordt iedere afkondiging als inklapbaar item aangeboden: de titel is zichtbaar en activeren vouwt de tekst open. De bediening moet bruikbaar zijn met toetsenbord, schermlezer en aanraking. Een native HTML-disclosure (`<details>` met `<summary>`) is een kandidaat omdat die zonder eigen JavaScript een semantische open/dicht-bediening biedt; dit moet in de gekozen browsers en schermlezers worden getest.
- Als het portaal de afkondigingen tijdelijk niet kan leveren, blijft de liturgie zichtbaar en krijgt de gebruiker een duidelijke melding dat de afkondigingen niet beschikbaar zijn.
- Als het ophalen slaagt maar geen afkondigingen oplevert met dezelfde `dayId` als de dienst (lege lijst of afwijkende `dayId`), laat de app de afkondigingen en de sectie weg; toon dan geen melding. De gebruiker kan later de pagina herladen om opnieuw te controleren. Een fout bij het ophalen blijft wel een afzonderlijke melding geven.

### Volgorde van liederen en schriftlezingen

De nieuwe versie moet liederen en Bijbellezingen zo veel mogelijk in de volgorde van de dienst tonen. De schriftlezingen en tekstverwijzingen blijven ook bij de dienstgegevens bovenaan zichtbaar, inclusief eventuele verduidelijkende tekst die vanuit het portaal bij de verwijzing is opgegeven (bijvoorbeeld dat het om de gelijkenis van de barmhartige Samaritaan gaat). Die samenvatting blijft staan, ook wanneer de volledige tekst later op de leesplek wordt getoond. De volgorde varieert en is niet altijd exact uit de gegevens af te leiden; onderstaande beschrijving is een vuistregel, geen vast liturgieformat:

- 's Morgens begint de dienst doorgaans met een intochtslied. Daarna worden mondelinge afkondigingen voorgelezen; dit zijn niet de portaalafkondigingen die de app vóór het eerste lied toont. Vervolgens is er een lied. De wetlezing hoeft niet in de digitale tekst te worden opgenomen. Daarna volgen liederen, gebed en/of schriftlezing in een volgorde die per predikant kan verschillen.
- Vuistregel voor de digitale volgorde: behoud de volgorde van de liederen uit het portaal en plaats de schriftlezing en tekstgedeelten na het vierde lied. Als er minder dan vier liederen zijn, plaats ze na het laatste lied; eventuele resterende liederen volgen daarna. Dit is bewust een benadering, omdat de precieze volgorde per dienst en predikant kan variëren.
- Daarna volgen onder meer liederen rondom verkondiging, gebed, collecte en slotzang, gevolgd door de zegen.
- 's Middags is de opbouw vergelijkbaar; in plaats van de wetlezing worden de Twaalf Artikelen gelezen. Ook de tekst van de Twaalf Artikelen hoeft niet in de digitale liturgie te worden opgenomen.

De API levert liederen en schriftlezing/tekst als afzonderlijke gegevens; een exacte samengestelde volgorde kan daardoor niet altijd uit de data worden gehaald. Bij een onzekere plaatsing moet de app dit niet als een gegarandeerd exacte dienstvolgorde presenteren. Liedbundelverzen bevatten betekenisvolle regeleinden; behoud die bij weergave. Coupletten mogen in twee kolommen naast elkaar staan wanneer er genoeg breedte is, maar moeten bij inzoomen of een smal scherm vanzelf onder elkaar terugvloeien.

### Bewaren voor later gebruik / brailleleesregel

- Gebruikers moeten de liturgie kunnen opslaan als een bestand om te lezen met bijvoorbeeld een brailleleesregel. De download is beschikbaar bij zowel de huidige/eerstvolgende dienst als bij historische diensten.
- Het bestand bevat de volledige liturgie en de bijbehorende afkondigingen als er afkondigingen beschikbaar zijn met dezelfde `dayId` als de dienst. Bij een lege lijst of niet-overeenkomende `dayId` worden ze weggelaten.
- Het bestand is een zelfstandige, sobere leesversie zonder site-navigatie of links naar andere diensten. Het gebruikt niet de persoonlijke tekstgrootte- of contrastinstellingen van de website.
- De downloadactie heeft het duidelijke label **‘Download voor brailleleesregel’**.
- De bestandsnaam bevat de kerk en de dienstdatum, zodat meerdere downloads herkenbaar blijven.
- Ook in het bestand zelf is herkenbaar dat het om een leesversie voor een brailleleesregel gaat; de exacte titel in het bestand volgt bij implementatie.
- **Besluit voor de eerste versie:** bied een zelfstandige HTML5-download aan. PDF is nu niet nodig; heroverweeg dit alleen als daar later een concrete gebruikersbehoefte voor blijkt.
- Afkondigingen in de download moeten direct leesbaar zijn, zonder eerst iets te hoeven openklappen. De ontwikkelaar vermoedt dat de ingebouwde lezer van de gebruikte brailleleesregels geen inklapbediening ondersteunt; dit wordt tijdens implementatie met de echte apparatuur getest.


## Scope eerste versie

De scope is beperkt tot de startpagina, actuele/eerstvolgende liturgie, historisch zoeken, datum-passende afkondigingen, een zelfstandige HTML-download voor de brailleleesregel en persoonlijke tekstgrootte-/contrastinstellingen. Er zijn geen andere gebruikersstromen voor de eerste versie afgesproken.

## Open punten voor vervolg

- **GKU-portaal:** controleer met echte, niet-lege data of de `dayId` van een afkondiging overeenkomt met die van `services/current/{churchId}` voor dezelfde dienstdag. Historische afkondigingsroutes, betekenis van enum-/weergavevelden en servervolgorde blijven eveneens open.
- **Contrastkleuren:** controleer de voorgestelde paletten in de daadwerkelijk gerenderde pagina, inclusief links, focus en bediening; pas ze zo nodig aan zonder de bedoelde voorgrond-/achtergrondcombinaties te verliezen.
- **Toegankelijkheidsvalidatie:** toets de nieuwe UI tegen de bij implementatie meest recente toepasselijke W3C-aanbevelingen; test reflow tot 400%, toetsenbord-/schermlezerbediening en de zelfstandige HTML met de echte brailleleesregel.
- **Implementatiedetails:** bepaal de exacte tekst van foutmeldingen, de titel in de brailleleesregel-download en de definitieve Docker Hub-repository/tagnaam.

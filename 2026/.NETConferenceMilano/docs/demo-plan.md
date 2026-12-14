# Piano di implementazione della demo

## Obiettivo

Realizzare la demo per la sessione **EF Core 11 sotto il cofano: modelli, query e scelte per la produzione**, descritta nella [scaletta](scaletta.md).

La solution comprende due Blazor Web App separate e speculari: una con target `net11.0` ed EF Core 11, l'altra con target `net10.0` ed EF Core 10. Aspire orchestra entrambe le applicazioni, collegate a un unico Azure SQL Database già provisionato.

Ogni applicazione contiene tre pagine di esempio, con un pannello che mostra i comandi SQL realmente eseguiti. Il piano descrive attività, dipendenze, risultati verificati e controlli ancora da completare.

## Passaggio ad Azure SQL Database (2026-11-20)

- La ricerca vettoriale EF11 genera SQL con `TOP (...) WITH APPROXIMATE`, ma l'istanza locale SQL Server 2025 CU11 non riconosce questa sintassi; anche la ricerca esatta EF11 con `VectorSearch` fallisce vicino a `TOP_N`. SQL Server 2025 mantiene `VECTOR_SEARCH` in preview e usa la sintassi precedente; la sintassi degli indici vettoriali più recenti è disponibile in Azure SQL Database.
- **Decisione:** usare Azure SQL Database per verificare end-to-end le API vettoriali EF11, senza introdurre un interceptor di compatibilità o sostituire le API con SQL raw nella pagina.
- L'utente ha provisionato Azure SQL Database e configurato `ConnectionStrings:demo` nei user secrets dell'AppHost file-based. Usare la stessa connessione per entrambe le app, mantenendo gli schemi `net10` e `net11`. Il valore in `src\appsettings.json` è soltanto un placeholder; non versionare credenziali.
- L'AppHost usa `AddConnectionString("demo")` per il database esterno: il secondo parametro dell'overload stringa è il nome della variabile d'ambiente, non il valore della connessione.
- L'istanza locale SQL Server 2025 e il volume `efcore11demo-sql-data` restano intatti, ma non vengono avviati nel percorso Azure. Gli step 1 e 3 documentano la precedente verifica locale, non i prerequisiti dell'avvio attuale.
- Prima di migrations e seed verificare con una connessione al database utente: accesso/firewall, Azure SQL Database effettivo, compatibilità `170`, tipi `json` e `vector`, full-text italiano. Un riferimento a una connection string non fornisce un health check SQL.
- Le impostazioni comuni devono essere preparate prima dell'avvio; i controlli preliminari sono verifiche una tantum, non un nuovo bootstrap nell'AppHost. Non trasferire il vecchio `USE [demo]` o abilitare automaticamente `PREVIEW_FEATURES`: il nome fisico può essere diverso e gli indici vettoriali sono GA in Azure SQL secondo la documentazione attuale.
- Mantenere l'orchestrazione esistente: ogni app attende le proprie migrations e poi esegue seed e indicizzazione. Verificare almeno 100 embedding non-NULL per schema, la versione corrente degli indici Azure e tutte le query reali, senza interceptor di compatibilità o sostituzioni SQL raw del percorso EF11.
- Il primo avvio Azure ha applicato quattro migrations per schema e caricato 12 categorie, 110 prodotti con embedding e 300 recensioni. Entrambi gli indici vettoriali riportano versione `4`; i cataloghi full-text hanno 110 elementi e popolazione completata.
- Il secondo avvio ha mantenuto entrambe le app healthy: i log di startup mostrano letture di manifest/conteggi, senza nuovi inserimenti o creazione di indici. Le prove dal browser hanno verificato tutte le modalità delle sei query preparate e i casi complex types/LINQ; le categorie vuote nella proiezione vettoriale EF11 sono state corrette con un join LINQ esplicito dopo la selezione dei candidati.
- La verifica finale comprende 60 casi funzionali e due prove di isolamento fra circuiti. Tutti i risultati mostrano la categoria; le sei ricerche vettoriali esatte hanno gli stessi prodotti, categorie e distanze visualizzate in EF10 ed EF11.
- Preriscaldare Azure SQL e predisporre SQL/risultati acquisiti per problemi di rete. La prova nei tempi del talk e il ripristino distruttivo restano fuori dalla verifica tecnica eseguita.

## Estensioni implementate localmente (2026-11-20)

- **JSON membership:** `tags.json` associa tag ai codici prodotto; catalogo, manifest e mapping tag usano dataset versione 3. La stessa query letterale `Tags.Contains("trekking")` è implementata nelle due pagine LINQ verso SQL: EF10 traduce in `OPENJSON`, EF11 in `JSON_CONTAINS` con compatibilità `170`.
- **Backfill:** le migrations aggiungono `Tags` non nullable con default `[]`. All'avvio, un database con manifest versione 2 viene validato e aggiornato in transazione per codice prodotto; il manifest passa a versione 3 solo dopo il backfill. L'indice vettoriale non viene rimosso o ricreato. Il 20 novembre le migrations e il backfill sono riusciti su Azure: 110 prodotti aggiornati per schema, manifest avanzato a versione 3 e app healthy.
- **Hybrid SQL EF11:** una modalità distinta compone `FreeTextTable`, `VectorSearch` e `FullJoin` in un solo `IQueryable`; la modalità esatta o approssimata dipende dal selettore vettoriale. La RRF esistente resta separata e invariata: la nuova modalità usa rank full-text grezzo e distanza, quindi non è RRF. La proiezione del `FullJoin` usa colonne scalari e rank/distanza nullable, così i candidati su un solo lato non accedono a `.Value` assenti.
- Le traduzioni sono state controllate con `ToQueryString()` usando il tag letterale: EF10 mostra `OPENJSON`, EF11 `JSON_CONTAINS`; le API EF11 `FreeTextTable`, `VectorSearch` e `FullJoin` producono un singolo comando con `FULL JOIN`, `FREETEXTTABLE` e `VECTOR_SEARCH`. Il primo test browser Hybrid SQL ha fallito in materializzazione; dopo la correzione della proiezione nullable, le varianti esatta e approssimata sono state eseguite dal browser e restituiscono risultati. La verifica si concentra sul SQL generato dalle API EF11, non sul confronto dei risultati. La ricerca JSON è stata provata dal browser.

## Topic della demo: catalogo outdoor

Le due app rappresentano lo stesso **catalogo di attrezzatura e contenuti per attività outdoor**: trekking, campeggio e arrampicata. Il tema collega tutte le pagine, senza introdurre domini scollegati per i singoli esempi.

- **Complex types:** codice prodotto (`ProductInfo.Code`) come value object e specifiche strutturate, per esempio marca e peso. La gerarchia `Product` / `PhysicalProduct` / `DigitalProduct` usa una chiave scalare sul tipo base per il mapping TPT, mantenendo il codice univoco, indici su proprietà annidate e JSON.
- **LINQ verso SQL:** prodotti con categoria di riferimento e collezione di recensioni per gli include e le split query; prezzo e valutazioni per gli esempi di massimo/minimo; tag outdoor in una collezione JSON per confrontare `OPENJSON` e `JSON_CONTAINS`.
- **Ricerca:** titoli e descrizioni per il full-text, embedding per la similarità e combinazione delle classifiche per l'ibrida.

Esempi di intenti: «tenda da trekking leggera», «dormire al caldo in montagna» e «attrezzatura per escursioni sotto la pioggia». I casi curati includono corrispondenze lessicali, alternative semanticamente pertinenti e distrattori, per rendere leggibile la differenza tra le modalità di ricerca.

## Decisioni architetturali

- **Due applicazioni indipendenti:** niente Razor Class Library condivisa, repository pattern o service layer per le query degli esempi.
- **Blazor Web App con Interactive Server globale:** le pagine utilizzano direttamente il proprio `DbContext`, con durata limitata alla singola operazione tramite factory; nessun contesto mantenuto per tutta la durata del circuito.
- **Confronto esplicito:** stessi percorsi, struttura visiva, dati iniziali e input nelle due app; badge sempre visibile con versione .NET/EF.
- **Un database Azure condiviso:** schemi distinti `net11` e `net10`, per isolare gli oggetti gestiti dalle due versioni di EF; Aspire non provisiona né elimina questa risorsa.
- **AppHost single-file:** `src\apphost.cs` generato tramite Aspire CLI, senza progetto `Demo.AppHost` né relativo `.csproj`.
- **SQL in pagina:** un `DbCommandInterceptor` acquisisce i comandi SQL completati durante l'operazione e li passa al componente `GeneratedQueryPanel`, inclusi tutti i comandi delle split query.
- **Dati riproducibili:** dati ed embedding precalcolati, nessuna dipendenza runtime da servizi esterni per generare vettori. La demo live richiede connettività verso Azure SQL; il materiale acquisito è l'alternativa offline.
- **Seed essenziale:** dataset ridotto, fixture ed embedding versionati nel repository, controlli di versione e conteggi all'avvio; niente catena di hash o confronto integrale delle righe già caricate.
- **Versioni fissate:** scegliere e documentare versioni compatibili di pacchetti e immagine SQL Server; il target dell'app di confronto rimane `net10.0`, senza subordinare il piano alla versione locale del relativo SDK.

La simmetria riguarda navigazione, casi d'uso e presentazione, non l'uso artificiale delle stesse API: una funzionalità non disponibile in EF10 deve essere dichiarata oppure accompagnata da un'alternativa pre-EF11 chiaramente identificata.

## Struttura prevista

```text
EfCore11Talk.slnx
src\
  apphost.cs
  sqlserver\
    Dockerfile
  Demo.ServiceDefaults\
  Demo.Net11\
  Demo.Net10\
  Demo.Data\
docs\
  scaletta.md
  demo-plan.md
  demo-guide.md
```

- `src\apphost.cs`: orchestrazione delle due app e riferimento al database Azure esterno; direttive e configurazione del file generate tramite Aspire CLI.
- `src\sqlserver\Dockerfile`: immagine SQL Server della precedente verifica locale, conservata ma non utilizzata nel percorso Azure.
- `Demo.ServiceDefaults`: configurazione essenziale di osservabilità e health check, compatibile con entrambi i target; multi-target `net10.0;net11.0` se necessario.
- `Demo.Net11` e `Demo.Net10`: componenti Razor, modelli, `DbContext`, migrations, seed e pannello SQL generato locali all'app.
- `src\Demo.Data`: progetto condiviso per fixture, DTO, lettura e validazione essenziale, senza entità EF, `DbContext` o inserimenti nel database. Le due app includono gli stessi file come contenuto e mantengono il proprio mapping e codice di seed.
- `src\Demo.Data.FixtureGenerator`: utility manuale one-off per preparare gli embedding con Ollama; gli output vengono versionati insieme al catalogo. Non è un prerequisito del normale avvio della demo.
- `docs\demo-guide.md`: guida progressiva con configurazione, avvio, spiegazione delle demo, verifiche e troubleshooting.

L'inizializzazione prevista, da eseguire in fase di implementazione dalla cartella `src`, è:

```powershell
aspire init --language csharp --file-based --non-interactive
```

Il flag `--file-based` evita che la scoperta della solution produca un AppHost basato su progetto. Conservare e versionare la configurazione generata dalla CLI necessaria a individuare `src\apphost.cs`; documentare l'avvio dalla root con selezione esplicita di questo file.

## Database condiviso: rischi e mitigazioni

Un database condiviso è compatibile con la demo, ma richiede di separare proprietà degli oggetti e inizializzazione.

| Rischio | Mitigazione |
|---|---|
| Collisione fra tabelle e indici | Schemi `net11` e `net10`, con mapping esplicito degli oggetti |
| Collisione delle migrations | Tabella `__EFMigrationsHistory` distinta per schema |
| Collisione dei cataloghi full-text, che hanno scope di database | Nomi distinti, per esempio `net11_catalog` e `net10_catalog` |
| Creazione concorrente del database o modifica di impostazioni comuni | Creazione coordinata tramite orchestrazione e inizializzazione serializzata dove necessario |
| Concorrenza fra migrations e seed delle due app | Ogni app modifica solo i propri oggetti; verificare anche lock e operazioni con scope di database, senza assumere che gli schemi eliminino ogni contesa |
| Confronti poco significativi | Seed equivalente, input uguali, nessun carico concorrente durante i confronti |

Ogni schema riceve le proprie migrations prima che l'app corrispondente esegua il seed e renda disponibili le pagine. Per EF11 si usa l'integrazione migrations di Aspire; per EF10 il runner `Demo.Net10.Migrations`, necessario per il target framework, applica soltanto le migrations. Mapping e inserimenti restano nei due progetti web; né il runner né il generatore condiviso eseguono il seed. Non utilizzare `EnsureCreated` insieme alle migrations.

Impostazioni comuni come livello di compatibilità devono essere preparate una sola volta sul database Azure prima dell'avvio. Mantenere `170` uguale nei confronti e coerente con `UseCompatibilityLevel(170)`, senza presentarlo come requisito del tipo `vector`. `PREVIEW_FEATURES` era necessario per la prova locale SQL Server 2025, non va imposto ad Azure SQL Database. I prerequisiti sono controllati una tantum, senza aggiungere un preflight all'AppHost; ogni app mantiene migrations e seed nel proprio schema.

## Seed: quantità, distribuzione e riproducibilità

Il seed è parte dell'implementazione e della readiness della demo, non un caricamento manuale da eseguire durante il talk. La decisione di semplificazione sostituisce il volume iniziale di 2.000 prodotti e 6.000 recensioni con **110 prodotti, 12 categorie e 300 recensioni per schema**, mantenendo tutti i 40 prodotti curati e le 6 query preparate. Il database conterrà due copie equivalenti di questi dati.

| Dati | Quantità prevista per schema | Scopo |
|---|---|---|
| Categorie | 12 | Navigazioni di riferimento e filtri leggibili |
| Prodotti curati | 40, inclusi nei 110 totali | Risultati riconoscibili e casi di ricerca preparati |
| Prodotti di completamento | 70 | Superare il minimo dell'indice e aggiungere alternative e distrattori |
| Recensioni | 300 | Collezioni per split query, conteggi e aggregazioni |
| Embedding dei prodotti | Uno per prodotto ricercabile | Confronto esatto/approssimato e ricerca ibrida |
| Query di ricerca preparate | 6, con embedding associato | Esecuzione offline e riproducibile dei casi del talk |

### Regole del dataset

- Generare o preparare le fixture una sola volta e versionarle; usare identificativi, date, prezzi e ordinamenti stabili, senza dipendere dall'orologio o da casualità non controllata.
- Usare lo script scalare esistente e `Demo.Data.FixtureGenerator` come utility di preparazione manuali, non come pipeline da eseguire ad ogni avvio. Generare con Ollama e `qwen3-embedding:4b` vettori di 1536 dimensioni, verificandone la dimensione effettiva; versionare `catalog.json`, `product-embeddings.f32`, `query-embeddings.f32` ed `embedding-manifest.json` come un unico insieme coerente. Nel normale avvio non attivare Ollama né il generatore.
- Distribuire i prodotti fra le categorie in modo non perfettamente uniforme. Includere prodotti senza recensioni, con poche recensioni e con molte recensioni, mantenendo il totale previsto.
- Prevedere entrambi i sottotipi della gerarchia, valori annidati ricercabili e casi limite realmente usati dalle pagine.
- Curare la rilevanza dei risultati: il riempimento non deve essere composto da semplici duplicati che rendono inutili full-text e ricerca approssimata.
- Utilizzare embedding coerenti di prodotti e query, ottenuti dallo stesso modello e con dimensionalità fissata. Documentarne origine e preparazione; nessuna generazione tramite servizi esterni all'avvio o durante la demo.
- Per i prodotti di completamento è ammessa generazione sintetica deterministica intorno a gruppi tematici, purché dichiarata e distinta dai casi curati: non presentarla come prova della qualità semantica di un modello reale.
- Conservare nel manifest delle fixture versione, conteggi, modello/provider e dimensionalità, eliminando `CatalogSha256`, `ProductEmbeddingsSha256`, `QueryEmbeddingsSha256` e `FixtureHash`. Mantenere controlli essenziali di coerenza dei riferimenti, numero dei vettori, dimensionalità e valori finiti/non nulli, senza hashing crittografico.
- Mantenere il seed idempotente con una riga-manifest per schema: al secondo avvio confrontare versione, metadati essenziali e conteggi delle tabelle, senza ricaricare dal database e confrontare ogni prodotto, recensione o embedding. Rimuovere `VerifyExistingAsync`, `VerifyProduct` e `ReviewKey`; eliminare `FixtureHash` anche da `DemoSeedManifest`.
- Incrementare la versione del dataset ad ogni modifica del catalogo, delle query o degli embedding, anche a conteggi invariati. Senza hash e confronto integrale, modifiche manuali al database che preservano i conteggi non sono rilevate: è un limite accettato per questa demo, non una garanzia di integrità dei dati.
- Se lo schema è vuoto, inserire dati e riga-manifest nella stessa transazione; se contiene dati senza manifest, ha conteggi incoerenti o versione diversa, fallire con istruzioni per un ripristino esplicito, senza cancellazioni o correzioni automatiche.
- Per l'immagine SQL Server verificata nello step 1, creare ciascun indice vettoriale solo dopo aver caricato almeno 100 righe con vettore non-NULL nella tabella indicizzata. Tutti i prodotti del catalogo ridotto devono avere un embedding valido; preferire un margine sopra la soglia invece di scendere sotto 100 prodotti.
- Eseguire il caricamento prima della creazione dell'indice, senza introdurre nuovi meccanismi di batching per il dataset ridotto; escluderlo dai pannelli SQL delle pagine e attendere popolazione full-text e disponibilità dell'indice vettoriale prima di dichiarare la demo pronta.
- Il formato dell'indice provato sulla CU11 non consente DML successivo: con manifest già valido il riavvio deve solo verificare seed e indice, senza tentare insert/update; un cambio dataset richiede ripristino esplicito, rimozione dell'indice, nuovo seed e ricreazione dell'indice.
- Se il manifest è valido ma manca l'indice vettoriale, segnalare l'inizializzazione incompleta e richiedere un ripristino esplicito; non introdurre ricostruzioni automatiche come parte della semplificazione.
- Limitare la UI a risultati paginati o top-N (per esempio 20 prodotti e 10 risultati di ricerca), evitando include sull'intero catalogo.

### Calibrazione: né troppi né troppo pochi

Le quantità ridotte sono una base concreta, non una garanzia preventiva di compatibilità dell'indice vettoriale. Nello step 1 è stato verificato un minimo di 100 vettori non-NULL; durante la validazione del seed provare creazione e interrogazione dell'indice con il catalogo effettivo di 110 prodotti, sopra la soglia minima.

Se il volume non basta, aumentare soltanto il necessario, mantenendo equivalenti i due schemi e registrando il motivo e le quantità finali nel manifest e nella guida. Non ridurre arbitrariamente il dataset se questo rende inutilizzabile la demo approssimata. Verificare anche la durata di bootstrap sulla macchina del relatore, la presenza di candidati significativi nelle tre ricerche e la leggibilità dei risultati; non promettere speedup su questo volume. L'indice viene creato dopo il seed completo e non viene aggiornato con scritture successive durante la demo.

### Esito della review della semplificazione

L'approccio è confermato come proporzionato a una demo, con queste condizioni di implementazione:

- La riduzione dei dati non elimina categorie, sottotipi, query preparate o casi senza/poche/molte recensioni. La bontà dei risultati di ricerca va provata sul catalogo ridotto, non dedotta dai soli conteggi.
- Il manifest rimane un controllo leggero di versione e completamento, non un sistema di verifica crittografica. L'equivalenza dei contenuti fra schemi si controlla durante la validazione del seed, non ad ogni avvio.
- Modificare o rigenerare le migrations del manifest solo dopo averne confermato la mancata applicazione nelle history dei database usati. Se già applicate, aggiungere una migration correttiva senza riscrivere la history; nessun reset automatico del volume condiviso.
- La validazione offline deve caricare anche manifest ed embedding; `Demo.Data.FixtureGenerator --validate` ora controlla l'intero insieme.
- Il generatore resta un'utility di preparazione opzionale; il normale avvio deve funzionare con i soli file versionati, senza avviare servizi AI.

La review ha confermato il piano. La semplificazione del codice, la rigenerazione del catalogo, la validazione offline degli embedding e le prove runtime del seed sono state completate. La verifica funzionale delle query e dei candidati preparati resta negli step 10 e 11.

## Pagine dell'applicazione

### 1. Complex types e indici su proprietà annidate

**Obiettivo:** mostrare le nuove possibilità di mapping e distinguerle dalle funzionalità già esistenti.

- EF11: indice su una proprietà scalare annidata in un complex type e indice su una proprietà di un altro complex type. La chiave primaria della gerarchia TPT resta `Product.Id`; `ProductInfo.Code` ha un indice univoco ma non è una chiave.
- Confronto della configurazione, dello schema risultante e delle query eseguite.
- Esempio TPT con complex type e JSON, usando `Product`/`PhysicalProduct`/`DigitalProduct` del catalogo outdoor.
- EF10: workaround TPT con `ProductCode`, `Brand` e `WeightGrams` appiattiti; le specifiche JSON sono serializzate con un value converter. Il full-text è definito via SQL nelle migrations. È un workaround esplicito rispetto ai complex types e al JSON nativo mappati da EF11.
- Non assumere che gli owned types rendano automaticamente valida ogni combinazione con TPT e JSON: verificare il mapping e, se necessario, mostrare il limite invece di introdurre un esempio non funzionante.
- Pannello con i comandi SQL intercettati durante l'esecuzione; la configurazione del modello e il DDL delle migrations vanno presentati separatamente, senza confonderli con i comandi della query.

### 2. Traduzione LINQ verso SQL

**Obiettivo:** confrontare i comandi SQL effettivamente completati dalle due versioni su una query equivalente.

- Query con filtro per codice, navigazione di riferimento `Category` e collezione `Reviews`; scelta fra `AsSingleQuery` e `AsSplitQuery`.
- Confrontare la rimozione in EF11 della chiave di `Category` ridondante da `ORDER BY` e del join non necessario alla categoria nel comando split che carica le recensioni.
- Il pannello mostra tutti i comandi completati in ordine. Il filtro del codice usa la proprietà scalare in EF10 e `ProductInfo.Code` in EF11.
- Aggiungere `MaxBy`/`MinBy` in EF11 e l'alternativa equivalente EF10 con ordinamento e primo risultato; l'interceptor cattura il comando reale di entrambi i percorsi.
- La pagina misura la durata complessiva di `ToListAsync()`; non è il tempo del singolo comando né un benchmark rigoroso. La selezione split/single serve anche a mostrare i trade-off di roundtrip e consistenza.
- I piani di esecuzione non sono inclusi; non è stato aggiunto un caso utile per mostrare la rimozione di cast.

#### Contains su una collezione JSON

`Product.Tags` è una collezione primitiva mappata in una colonna JSON con il supporto nativo EF, distinta da `Specifications` e dal relativo value converter EF10. La stessa query letterale `Tags.Contains("trekking")` è presente in entrambe le pagine `/linq-sql`: EF10 mostra `OPENJSON` con membership tramite sottoquery; EF11 mostra `JSON_CONTAINS(...)=1` con livello di compatibilità `170`. Il literal è intenzionale: con una variabile catturata il provider attuale usa `OPENJSON`; la stringa non nulla e costante permette a EF11 la traduzione automatica. La proiezione contiene codice, nome e tag, non gli embedding.

Il fixture separato `tags.json` include codici con tag e liste vuote. La verifica locale di traduzione e fixture è riuscita; migrations e backfill versione 2→3 sono stati applicati ad Azure a 110 prodotti per schema, con manifest avanzati alla versione 3. La ricerca sul tag presente è stata provata dal browser; il secondo avvio idempotente ha mantenuto le app healthy senza nuovi inserimenti o ricreazione degli indici. Non è prevista una lista locale in `ids.Contains(product.Id)` né un indice JSON.

### 3. Ricerca

**Obiettivo:** cercare nello stesso catalogo con modalità full-text, vettoriale e ibride chiaramente distinte.

| Modalità | EF Core 11 | EF Core 10 |
|---|---|---|
| Full-text | Catalogo e indice tramite SQL nelle migrations; read model con metadati full-text e funzioni LINQ tabellari con ranking | Catalogo e indice tramite SQL nelle migrations; query parametrizzata con ranking |
| Vettoriale | API EF11 `VectorSearch` per esatta e approssimata (`WithApproximate`); esecuzione da verificare su Azure SQL e indici della versione corrente | Ricerca esatta tramite `VectorDistance`; ricerca approssimata non disponibile nel percorso previsto |
| Ibrida RRF | Baseline: RRF in memoria, basata sulle posizioni dei risultati | Baseline: RRF in memoria, basata sulle posizioni dei risultati |
| Hybrid SQL distinta | `FullJoin` in un solo `IQueryable`; score con rank full-text grezzo e distanza, quindi diverso dalla RRF. Dopo il fix alla proiezione scalare e ai valori nullable, i log confermano il completamento delle varianti esatta e approssimata | Non disponibile |

Prevedere:

- Selettore full-text/vettoriale/ibrida e risultati con ranking o distanza.
- Selezione esatta/approssimata per la ricerca vettoriale EF11 usando `VectorSearch` e `WithApproximate`; il read model non-TPT evita i limiti di traduzione del modello principale. Se la CU fissata non supporta la SQL generata, mostrare il limite senza sostituire silenziosamente l'API con SQL raw.
- Query dimostrative precalcolate, ognuna associata al proprio embedding; non associare un vettore fisso a testo libero arbitrario.
- Stesso modello e dimensionalità per gli embedding dei prodotti e delle query.
- La baseline RRF resta basata sulle posizioni nelle due classifiche; non sommare direttamente rank full-text e distanze vettoriali e non presentare la modalità SQL EF11 come equivalente.
- La modalità EF11 distinta usa `FreeTextTable`/`VectorSearch`/`FullJoin` con chiave e valori di rank/distanza nullable nella proiezione scalare; EF10 mantiene la baseline funzionante. Il primo test Azure ha segnalato una materializzazione non valida sul lato mancante del `FullJoin`; dopo il rebuild completo e il fix dei valori nullable, i log mostrano il completamento di entrambe le varianti.
- Pannello SQL, input utilizzati e spiegazione dei limiti delle diverse modalità.

## Generazione e visualizzazione del SQL

Il pannello di ogni pagina mostra i comandi reader completati intercettati durante l'azione dell'utente, non una traduzione diagnostica stimata.

- Un `DbCommandInterceptor` singleton conserva i comandi solo mentre la pagina ha aperto una cattura per quello specifico `DbContext`; le catture usano `DbContextId` e non raccolgono le query di altre pagine o circuiti.
- Registrare `ReaderExecuted` e `ReaderExecutedAsync` per mostrare in ordine anche i comandi successivi di una split query. Una query che fallisce prima dell'esecuzione, per esempio durante la traduzione, non produce un comando intercettato.
- Passare la lista dei comandi completati e l'eventuale errore al pannello. I parametri non vengono acquisiti: il testo SQL conserva i placeholder del provider.
- Isolare lo stato della query nella pagina/circuito che lo produce, azzerarlo all'inizio dell'operazione e impedire azioni sovrapposte nella stessa pagina.
- Se la traduzione fallisce, mostrare esplicitamente che non è stato completato alcun comando SQL; se l'esecuzione fallisce, mostrare l'errore e gli eventuali comandi già completati.
- Il pannello non mostra durata per comando né valori di parametri. Le misure complessive di `ToListAsync()` sono presentate separatamente e non sono benchmark.

## Documentazione a ogni step

La documentazione è parte del completamento di **ogni attività**, non un lavoro rimandato alla fine.

Ogni step deve aggiornare `docs\demo-guide.md` con:

- Cosa è stato realizzato e quali file o componenti sono coinvolti.
- Decisioni e motivazioni, comprese differenze fra EF10 ed EF11.
- Prerequisiti, configurazione e comandi effettivamente verificati.
- Procedura per riprodurre l'esempio, risultato atteso e limiti noti.
- Verifiche eseguite e problemi ancora aperti, senza dichiarare concluso ciò che non è stato validato.

Aggiornare anche il README quando cambia il percorso di avvio e `docs\scaletta.md` quando cambia la presentazione. Riutilizzare la guida come riferimento centrale, senza creare un documento separato per ogni task o duplicare tutte le istruzioni.

## Piano operativo

### Step 1 — Verificare SQL Server 2025 e le funzionalità richieste

**ID:** `verify-sql2025-image`. **Dipendenze:** nessuna.

- Individuare un'immagine SQL Server 2025 utilizzabile con Aspire e fissarne tag/versione.
- Verificare la disponibilità effettiva del motore full-text nel container; prevedere un'immagine derivata se il componente non è incluso.
- Verificare tipo `vector`, indici vettoriali, ricerca approssimata, livello di compatibilità e abilitazione di `PREVIEW_FEATURES`.
- Controllare i vincoli dell'indice vettoriale nella versione scelta, compresi numero minimo di dati, aggiornabilità e ordine fra seed e creazione dell'indice.

**Verifica:** prova minima delle capacità richieste prima di costruire le pagine.

**Documentazione:** creare `docs\demo-guide.md` con prerequisiti, immagine scelta, matrice delle capacità, requisiti sperimentali e limiti riscontrati.

**Esito verificato:** tag `mcr.microsoft.com/mssql/server:2025-CU11-ubuntu-24.04`, motore `17.0.5065.9`. L'immagine ufficiale non include Full-Text Search; in un container temporaneo l'installazione di `mssql-server-fts` dal repository SQL Server 2025 Ubuntu, seguita dal riavvio, ha abilitato la creazione di catalogo/indice e una query full-text. Il tipo `vector`, `VECTOR_DISTANCE` e la ricerca approssimata con almeno 100 vettori sono stati provati con compatibilità `170` e `PREVIEW_FEATURES` abilitato sul database utente. Su questa CU `VECTOR_SEARCH(..., TOP_N = ...)` funziona; `SELECT TOP (...) WITH APPROXIMATE` non è riconosciuto e l'indice provato rifiuta DML successivo (errore 42231). Alla verifica del 14 novembre 2026 il tag CU11 era il più recente CU individuato nel registry; non assumere che un tag successivo risolva i limiti senza ripetere la prova. Dettagli, digest e comandi sono in `docs\demo-guide.md`.

### Step 2 — Creare solution e applicazioni

**ID:** `scaffold-solution`. **Dipendenze:** nessuna.

- Creare la solution nella root e i tre progetti `Demo.ServiceDefaults`, `Demo.Net11` e `Demo.Net10` sotto `src`.
- Predisporre la cartella `src\sqlserver` per il Dockerfile derivato previsto nello step 3.
- Generare `src\apphost.cs` dalla cartella `src` con `aspire init --language csharp --file-based --non-interactive`; non creare un progetto AppHost.
- Configurare target e pacchetti compatibili, due Blazor Web App con Interactive Server globale e ServiceDefaults.
- Predisporre layout speculari, indicazione della versione e navigazione verso le tre pagine.

**Verifica:** entrambe le app compilano con i target previsti; il file AppHost si trova direttamente in `src` ed è riconosciuto dalla CLI.

**Documentazione:** descrivere struttura, responsabilità dei progetti, versioni e comandi di build verificati.

### Step 3 — Configurare l'orchestrazione Aspire

**ID:** `wire-apphost`. **Dipendenze:** step 1 e 2.

- Configurare un container SQL Server 2025 e un database in `src\apphost.cs`.
- Costruire l'immagine derivata da `mcr.microsoft.com/mssql/server:2025-CU11-ubuntu-24.04`, aggiungendo `mssql-server-fts` dal repository Ubuntu della stessa release e mantenendo allineata la versione del pacchetto con quella del motore. Non installare pacchetti durante il normale avvio del container.
- Usare `WithDockerfile(@"sqlserver")` sulla risorsa SQL Server Aspire, mantenendo la risorsa database e i riferimenti alle app. Aspire costruisce l'immagine derivata dal Dockerfile relativo all'AppHost; non è necessario pre-costruirla o taggarla manualmente.
- Collegare entrambe le app al database con riferimenti e dipendenze di readiness.
- Configurare credenziali senza inserirle nel repository.
- Definire persistenza del volume, responsabile unico per compatibilità `170` e `PREVIEW_FEATURES`, e sequenza di inizializzazione.
- Creare il database con l'integrazione Aspire; in `database.OnResourceReady`, verificare Full-Text Search e applicare compatibilità `170` e `PREVIEW_FEATURES` dopo che il database è sano. Le app con `WaitFor(database)` devono attendere il completamento del callback.

**Verifica:** Aspire costruisce l'immagine derivata, il callback post-readiness completa la configurazione e entrambe le app risultano sane dopo `WaitFor(database)`. I log non riportano `Failed to create database` né l'errore SQL 5011. Il volume persistente è stato mantenuto; il round-trip SQL applicativo verrà verificato con i DbContext degli step 4 e 5.

**Documentazione:** diagramma delle risorse, istruzioni di avvio/arresto, connection string gestite da Aspire e procedura esplicita per ripristinare soltanto i dati della demo.

### Step 4 — Implementare il modello EF Core 11

**ID:** `net11-data-layer`. **Dipendenze:** step 3.

- Creare `DbContext`, modelli, mapping sullo schema `net11` e history dedicata.
- Implementare catalogo prodotti, relazioni necessarie alle query, complex types ed esempio TPT.
- Gestire catalogo e indice full-text con SQL esplicito nelle migrations; mappare le colonne vettoriali con le API disponibili, senza creare l'indice vettoriale nelle migrations perché richiede dati già caricati.
- Preparare migrations e predisposizione del caricamento delle fixture condivise, rispettando i vincoli sugli indici verificati nello step 1; il seed e la creazione post-seed dell'indice sono nello step 6.

**Verifica:** migrations su database vuoto, mapping valido e separazione fra creazione dello schema e indice vettoriale, creato solo dopo il seed.

**Documentazione:** modello, mapping, migrations, origine/dimensionalità degli embedding e sequenza di inizializzazione.

**Esito verificato (2026-11-15):** la migration `20261115100902_InitialNet11` è stata applicata tramite Aspire. I log mostrano alcuni errori di connessione transitori `10054`, recuperati dai retry; poi `ef-database-update` è terminato con successo. Il controllo read-only riporta 1 migration applicata, 0 pending e nessuna modifica al modello. Catalogo e indice full-text sono creati e rimossi con SQL esplicito; le operazioni fuori transazione sono necessarie per il full-text. Il nome esplicito `PK_Products` è stato rimosso dalla chiave TPT e le tabelle usano nomi distinti (`PK_Products`, `PK_DigitalProducts`, `PK_PhysicalProducts`). `Product.Id` resta la chiave scalare TPT; `ProductInfo.Code` ha un indice univoco configurato tramite `ComplexProperty` e `Property` EF11. Lo step 4 è completo. L'indicazione, contingente a quella sessione, di fermarsi prima dello step 5 è superata.

### Step 5 — Implementare il modello EF Core 10

**ID:** `net10-data-layer`. **Dipendenze:** step 3.

- Creare il modello corrispondente sullo schema `net10`, con history e catalogo full-text dedicati.
- Utilizzare workaround supportati per i mapping non disponibili in EF10.
- Creare full-text tramite SQL nelle migrations e mantenere la ricerca vettoriale esatta.
- Predisporre il caricamento delle stesse fixture dell'app EF11, da completare nello step 6.

**Verifica:** migrations indipendenti, mapping equivalente e nessuna modifica agli oggetti `net11`.

**Documentazione:** differenze di configurazione, SQL manuale necessario e matrice delle funzionalità disponibili nelle due app.

**Stato (aggiornato 2026-11-20):** il modello EF10 TPT sullo schema `net10`, la history dedicata, la conversione JSON per le specifiche, gli indici supportati su proprietà scalari e la migration `20261115172254_InitialNet10` sono implementati. L'AppHost .NET11 non può usare `AddEFMigrations` per il progetto EF10: il runner console `net10.0` applica le migration con `Database.MigrateAsync` e `demo-net10` ne attende il completamento. La nota del 15 novembre secondo cui la migration non era ancora applicata e la verifica runtime era pending è superata: la verifica Azure del 20 novembre ha applicato le migrations in entrambi gli schemi e verificato l'avvio end-to-end. Restano da valutare separatamente gli advisory NuGet moderati/alti sul pacchetto transitivo `System.Security.Cryptography.Pkcs 9.0.11`.

### Step 6 — Preparare e caricare il seed della demo

**ID:** `seed-demo-data`. **Dipendenze:** step 4 e 5.

- Ridurre le fixture outdoor in `src\Demo.Data` a circa 100-150 prodotti e circa 300 recensioni per schema, mantenendo 12 categorie, 40 prodotti curati, 6 query e le casistiche descritte nella sezione seed. Fissare i conteggi esatti nello script scalare e nelle costanti di validazione.
- Mantenere fixture scalari, DTO e lettura condivisi in `Demo.Data`, senza aggiungere accesso EF ai dati. Usare `Demo.Data.FixtureGenerator` come utility manuale one-off con Ollama e `qwen3-embedding:4b` a 1536 dimensioni; versionare tutti gli output statici insieme al catalogo e disattivare il percorso di generazione nel normale avvio.
- Rimuovere hashing e relativi campi da DTO, lettura, generazione, output console ed entità `DemoSeedManifest`. Conservare versione, conteggi e metadati essenziali; mantenere scrittura temporanea e pubblicazione dei file per evitare output parziali, senza aggiungere infrastruttura di gestione delle fixture.
- Allineare mapping e migrations del manifest nei due progetti. Verificare le history prima di rigenerare migrations non applicate; se applicate, produrre migrations correttive e aggiornare gli snapshot.
- Implementare il mapping e gli inserimenti separatamente in `Demo.Net10` e `Demo.Net11`, ciascuno nel proprio schema. Su schema vuoto inserire dati e riga-manifest in transazione; su schema già popolato controllare soltanto versione, metadati essenziali, conteggi e presenza dell'indice, rimuovendo i confronti integrali delle righe. In caso di stato incompleto o diverso, fallire con istruzioni per un ripristino esplicito.
- Ordinare l'inizializzazione: migrations/schema, seed completo, verifica leggera dei conteggi e di almeno 100 vettori non-NULL per tabella indicizzata, creazione degli indici vettoriali, attesa della popolazione full-text e infine readiness delle app. Non ricreare automaticamente indici mancanti al riavvio.
- Creare l'indice vettoriale fuori dalle migrations e dopo il seed. Con il formato testato sulla CU11 non eseguire DML dopo la creazione; il ripristino esplicito deve rimuovere prima l'indice e ricrearlo dopo il nuovo caricamento.
- Calibrare il volume soltanto se necessario per far funzionare le demo, senza trasformare il caricamento in un benchmark.

**Verifica:** build dei progetti coinvolti e coerenza fra modelli e migrations; validazione offline dell'intero insieme catalogo/manifest/embedding, non soltanto degli scalari; seed su schemi vuoti e contenuti equivalenti nei due schemi; secondo avvio senza duplicati, scritture o confronto integrale delle righe; errori visibili per versione/conteggi incoerenti, file mancanti o vettori invalidi; almeno 100 embedding non-NULL per indice e creazione/interrogazione dell'indice sul volume ridotto; casi senza/poche/molte recensioni presenti e nessuna readiness anticipata. Verificare i candidati delle query preparate sul dataset ridotto; il controllo completo dalle pagine full-text, esatta, approssimata e ibrida resta negli step 10 e 11. Il normale avvio non deve richiedere né avviare Ollama.

**Documentazione:** origine e distribuzione dei dati, quantità finali, manifest leggero e suoi limiti, incremento della versione a ogni modifica, preparazione manuale e versionamento degli embedding, caricamento, ripristino esplicito e motivazioni di eventuali variazioni del volume.

**Stato attuale (2026-11-20):** il catalogo versione 3 contiene 12 categorie, 110 prodotti (40 curati), 300 recensioni e 6 query; `tags.json` contiene i tag per codice prodotto. DTO, lettura, generazione, manifest EF e seed non usano hash o confronti integrali delle righe. Le migration storiche sono state preservate e le migration correttive `DropFixtureHash` e `RenameDeploymentToProvider` sono state applicate. Gli embedding Ollama (`qwen3-embedding:4b`, 1536 dimensioni) non sono cambiati perché ordine e testi usati per generarli sono invariati; la fixture completa ha superato la validazione offline. L'avvio Azure del 20 novembre ha applicato le migrations tag e completato il backfill versione 2→3 in entrambi gli schemi; la verifica browser delle nuove azioni resta negli step 9b e 10b. `LocalModel:EnableFixtureGenerator` resta disabilitato per default.

### Step 7 — Implementare il pannello SQL intercettato

**ID:** `query-sql-panel`. **Dipendenze:** step 2.

- Implementare `QueryCommandInterceptor` e `GeneratedQueryPanel` in entrambe le app. Il componente mostra la lista ordinata dei comandi completati, un eventuale errore e un reset delegato al chiamante.
- Registrare l'interceptor condiviso ma aprire una cattura solo per il `DbContext` usato dall'azione, senza raccogliere query non correlate.
- Mantenere la lista dei comandi nella pagina/circuito che la produce. Mostrare SQL con i placeholder, senza copiare valori dei parametri o credenziali.
- Il pannello descrive comandi completati, non misura la durata individuale; una traduzione fallita non genera comandi e un comando non completato non viene presentato come eseguito.

**Verifica:** build dei due componenti; verificare query, errore, reset e cattura di tutti i comandi di una split query.

**Documentazione:** registrazione e isolamento della cattura, limiti su parametri e misure, gestione dello stato per pagina/circuito.

**Stato aggiornato (2026-11-20):** `QueryCommandInterceptor` e `GeneratedQueryPanel` sono implementati in entrambe le app. Le build EF10/EF11 sono riuscite; la verifica browser end-to-end su Azure ha incluso 60 casi funzionali e due prove di isolamento fra circuiti, superate. La cattura runtime non è più in attesa di verifica per i percorsi esistenti; l'estensione JSON dello step 9b resta esclusa da queste prove.

### Step 8 — Realizzare la pagina complex types

**ID:** `page-complex-types`. **Dipendenze:** step 4, 5, 6 e 7.

- Implementare la prima pagina in entrambe le app, con configurazioni e limiti chiaramente spiegati.
- Collegare azioni, risultati e pannello SQL.
- Rendere visibili le differenze fra novità EF11 e workaround EF10.

**Verifica:** ogni azione produce i risultati attesi e il pannello mostra i comandi completati; errori e reset restano locali alla pagina/circuito.

**Documentazione:** copione della demo, passaggi riproducibili, mapping confrontati e SQL atteso.

**Stato aggiornato (2026-11-20):** la pagina è implementata in entrambe le app. Il filtro per codice usa `ProductInfo.Code` e proietta proprietà annidate in EF11; in EF10 usa `ProductCode` e materializza la specifica JSON convertita. Il filtro per materiale viene eseguito sul server in EF11. In EF10 l'azione prova intenzionalmente a tradurre `Specifications.Material`, intercetta l'errore previsto da EF Core sui membri di proprietà convertite e mostra che non è stato eseguito alcun comando SQL, senza interrompere il circuito. Le azioni e i casi LINQ/complex types sono stati verificati nel percorso browser end-to-end su Azure; l'estensione JSON dello step 9b è stata verificata separatamente.

### Step 9 — Realizzare la pagina LINQ verso SQL

**ID:** `page-linq-sql`. **Dipendenze:** step 4, 5, 6 e 7.

- Implementare query comparabili con include e split query.
- Aggiungere i casi di traduzione concordati, separando query identiche da alternative equivalenti.
- Mostrare tutti i comandi e identificare le differenze rilevanti senza basarsi solo su stringhe SQL esatte.

**Verifica:** stessi risultati sui seed equivalenti e differenze strutturali del SQL coerenti con la funzionalità mostrata.

**Documentazione:** LINQ utilizzato, lettura del SQL prima/dopo e limiti delle misure prestazionali.

**Stato aggiornato (2026-11-20):** la pagina acquisisce tramite interceptor i comandi completati della query con include e delle operazioni sui prezzi. EF11 usa `MaxByAsync`/`MinByAsync`; EF10 usa ordinamento e primo risultato. Le azioni e i casi LINQ sono stati verificati nel percorso browser end-to-end su Azure. Il confronto JSON `Contains` non fa parte di questa verifica ed è tracciato nello step 9b.

### Step 9b — Aggiungere il confronto JSON_CONTAINS / OPENJSON

**ID:** `page-json-contains`. **Dipendenze:** step 4, 5, 6, 7 e 9. **Stato:** completato; migrations, backfill, azione UI e SQL generato verificati.

- `tags.json` è separato dai dati prodotto e mappa ogni codice a una lista, inclusa la lista vuota; `Demo.Data` lo carica e verifica che i codici coincidano con il catalogo. I due `CatalogSeeder` associano i tag ai rispettivi modelli EF. Il mapping usa `PrimitiveCollection(...).HasColumnType("json")`, senza value converter.
- Le migrations aggiungono la colonna non nullable con default `[]` nei due schemi. Il backfill per database versione 2 controlla conteggi e insieme dei codici, aggiorna i tag in transazione e avanza il manifest a versione 3 dopo il successo. L'indice vettoriale resta intatto e la sua assenza produce un errore esplicito; non viene ricreato automaticamente.
- La pagina `/linq-sql` mostra la membership server-side `Tags.Contains("trekking")` e i relativi risultati SQL nelle due app. Il catalogo è versione 3; embeddings e ordine dei prodotti non sono cambiati.

**Verifica:** solution compilata; validazione offline della fixture completa riuscita; `ToQueryString()` con il literal `trekking` ha prodotto `OPENJSON` in EF10 e `JSON_CONTAINS` in EF11. Su Azure entrambe le migrations sono state applicate e il seeder ha aggiornato i 110 prodotti e i manifest a versione 3; le app sono healthy. La ricerca JSON è stata provata dal browser. Il secondo avvio idempotente è verificato: le app sono rimaste healthy senza nuovi inserimenti o ricreazione degli indici.

**Documentazione:** guida, README, scaletta e piano descrivono mapping, query, differenza SQL e aggiornamento versione 2→3. Non presentare il caso come benchmark.

### Step 10 — Realizzare la pagina ricerca

**ID:** `page-search`. **Dipendenze:** step 4, 5, 6 e 7.

- Implementare selettore full-text/vettoriale/ibrida, input dimostrativi e visualizzazione dei punteggi.
- Implementare la ricerca esatta EF11/EF10 e la ricerca approssimata EF11 tramite `VectorSearch` e `WithApproximate`; mostrare la SQL generata anche in caso di errore del database.
- Verificare le query EF11 su Azure SQL Database, scelto per l'esecuzione end-to-end delle API vettoriali più recenti. Non introdurre un interceptor di compatibilità o sostituire le API con SQL raw nella pagina.
- Gestire esplicitamente modalità non supportate, assenza di risultati e indisponibilità degli indici.
- Attendere il completamento della popolazione full-text prima di dichiarare la demo pronta.
- Non eseguire scritture sulle colonne vettoriali dopo la creazione dell'indice sulla CU11 fissata; il dataset è statico durante la demo.

**Verifica:** ricerca riproducibile, ranking e distanze leggibili, fusione ibrida corretta e pannello diagnostico corrispondente alle query mostrate.

**Documentazione:** modalità, query suggerite, risultati attesi, significato degli score e requisiti delle funzionalità sperimentali.

**Stato aggiornato (2026-11-20):** `/search` è implementata in entrambe le app con query preparate, full-text con ranking, ricerca vettoriale esatta e fusione RRF. EF11 usa `FreeTextTable`, `VectorSearch` e `WithApproximate` tramite un read model semplice dedicato, separato dal modello TPT principale; EF10 mantiene SQL parametrizzato per il full-text e `VectorDistance` per la ricerca esatta. Le prove sul database locale SQL Server 2025 CU11 avevano evidenziato limiti di sintassi per la ricerca vettoriale EF11; non rappresentano il risultato sul database Azure. Su Azure, le sei query preparate sono state eseguite dal browser in tutte le modalità disponibili, incluse `VectorSearch` esatta e `WithApproximate`, senza sostituzioni SQL raw. Dopo aver corretto la proiezione della categoria con un join esplicito, la verifica finale ha confermato categorie presenti in tutte le modalità e risultati esatti equivalenti fra EF10 ed EF11. Gli step 10 e 10b sono completati; la modalità Hybrid SQL EF11 è stata verificata separatamente come generazione di query tramite le nuove API.

### Step 10b — Aggiungere la modalità hybrid SQL EF11

**ID:** `assess-hybrid-fulljoin`. **Dipendenze:** step 10. **Stato:** completato; generazione ed esecuzione Azure verificate.

**Riferimento:** [Hybrid search nelle novità EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew?tabs=fluent-api#hybrid-search).

- Partire dal `SearchReadDbContext` non-TPT esistente. Comporre `FreeTextTable(..., topN: candidateCount)`, join ai prodotti, `FullJoin` con `VectorSearch(...).OrderBy(...).Take(candidateCount)` e, per ANN, `WithApproximate()`. Proiettare prodotti e score di entrambi i lati, gestendo esplicitamente i lati mancanti.
- Uniformare prima **la struttura**, non i numeri dell'esempio: la demo usa cinque candidati per ciascun ramo e cinque risultati finali, mentre l'esempio termina con `Take(10)`. Conservare questi limiti e le sei query/embedding esistenti; distinguere `candidateCount`, limite finale e costante RRF `60`.
- Mantenere codice, nome, categoria, rank full-text e distanza, con join alle categorie nei due rami prima del `FullJoin`; non reintrodurre la navigazione `Value.Category` che ha già prodotto categorie vuote. Gestire candidati presenti su un solo lato. L'ordinamento finale usa lo score; i pareggi non hanno un tie-breaker esplicito perché il provider non ha tradotto l'ordinamento secondario.
- Controllare prima traduzione e poi esecuzione Azure di entrambe le varianti vettoriali. L'obiettivo è **un solo comando SQL completato** con `FULL JOIN`, `FREETEXTTABLE` e `VECTOR_SEARCH`, più `WITH APPROXIMATE` nella variante ANN; non basta `ToQueryString()`. Nessuna chiamata intermedia a `ToListAsync`, SQL raw sostitutivo o interceptor di compatibilità nel candidato EF11.

**Punto di decisione sullo scoring:** l'esempio chiama `RrfScore` la somma di `1 / (k + FullTextRank)` e `1 / (k + VectorDistance)`. Qui `FullTextRank` è il punteggio grezzo SQL (più alto è meglio), non una posizione, e `VectorDistance` è una distanza continua. La formula non è equivalente alla RRF attuale `1 / (60 + posizioneFullText) + 1 / (60 + posizioneVector)` e il reciproco del rank grezzo può invertire la preferenza full-text. Non copiarla come se mantenesse ranking e significato degli score.

- La query unica non calcola posizioni RRF server-side: il percorso implementato è una modalità distinta `Hybrid SQL EF11 (score non RRF)`. La modalità ibrida RRF originale resta disponibile e non viene sostituita; la UI spiega che il punteggio usa rank grezzo e distanza e può produrre un ordine diverso.
- EF10 resta il baseline funzionante con SQL parametrizzato full-text, `VectorDistance` e fusione in memoria; non deve imitare un'API `FullJoin` EF11 assente dal suo target. Uniformare dominio, input e criterio di confronto, non forzare la stessa forma LINQ nelle due versioni.

**Verifica:** `ToQueryString()` e i comandi Azure confermano un singolo comando generato dalle API EF11 `FreeTextTable`, `VectorSearch` e `FullJoin`, con `FULL JOIN`, `FREETEXTTABLE` e `VECTOR_SEARCH`; la variante ANN include `WITH APPROXIMATE`. La query è stata eseguita dal browser e restituisce risultati. I primi tentativi avevano riprodotto `InvalidOperationException` durante la materializzazione; la proiezione corretta usa chiave, rank e distanza nullable e lo score non legge `.Value`. I successivi rebuild e tentativi hanno completato le varianti esatta e approssimata senza la precedente eccezione. La verifica riguarda la traduzione prodotta dalle API della nuova versione, non l'equivalenza o il confronto dei risultati. La query unica non modifica la baseline RRF.

**Documentazione:** piano, guida, README e scaletta registrano le API EF11 usate, la traduzione SQL verificata e la differenza di scoring rispetto alla baseline RRF.

### Step 11 — Validare la demo end-to-end

**ID:** `validate-e2e`. **Dipendenze:** step 8, 9, 9b, 10 e valutazione 10b; se adottata, anche l'implementazione hybrid risultante.

- Verificare una tantum i prerequisiti Azure SQL, poi avviare tramite Aspire e verificare readiness delle due app, senza avviare il container SQL locale.
- Verificare che ciascuna app attenda le proprie migrations e applichi il seed prima degli indici vettoriali.
- Percorrere tutte le pagine su entrambe le versioni.
- Verificare avvio a database vuoto, riavvio con dati persistenti e isolamento dei pannelli SQL fra circuiti.
- Registrare quantità finali del seed e durata del bootstrap, verificando che il dataset basti agli indici senza rallentare inutilmente la presentazione.
- Eseguire build e test mirati per le funzionalità introdotte.
- Provare il flusso della sessione nei tempi della scaletta, predisponendo SQL e risultati acquisiti come alternativa alle demo live.

**Verifica:** nessun percorso richiesto presenta errori non gestiti o fallback silenziosi; funzionalità non disponibili dichiarate nella UI.

**Documentazione:** checklist operativa verificata, troubleshooting, limitazioni e procedura di prova prima della sessione.

**Stato aggiornato (2026-11-20):** completato. La verifica tecnica Azure comprende seed, indici versione `4`, full-text, 60 casi browser e due prove di isolamento. L'avvio successivo ha applicato le migrations tag, completato il backfill versione 3 e mantenuto entrambe le app healthy. La ricerca JSON è stata provata dal browser e la query generata usa `JSON_CONTAINS` in EF11 contro `OPENJSON` in EF10. Dopo la correzione della proiezione, Hybrid SQL è stata provata dal browser: le varianti esatta e approssimata restituiscono risultati e i comandi generati tramite le API EF11 usano `FullJoin`, `FreeTextTable` e `VectorSearch` (con `WithApproximate` per ANN). La validazione si concentra su queste traduzioni e sull'esecuzione del comando, non sull'equivalenza dei risultati. Prova del flusso nei tempi della scaletta e ripristino distruttivo sono fuori dal perimetro del piano; gli advisory NuGet preesistenti su `System.Security.Cryptography.Pkcs 9.0.11` sono separati e non bloccanti.

### Step 12 — Consolidare la documentazione della sessione

**ID:** `docs-update`. **Dipendenze:** step 11.

- Allineare README, guida e scaletta alla demo effettivamente realizzata.
- Verificare collegamenti, comandi, versioni e corrispondenza fra pagine e argomenti del talk.
- Collegare questo piano e la guida dal README.

**Verifica:** una persona può avviare e ripercorrere la demo seguendo la documentazione, senza istruzioni esterne.

**Documentazione:** revisione finale dei materiali già aggiornati a ogni step, non prima stesura a fine implementazione.

**Stato:** completato. README, guida, scaletta e piano sono allineati all'avvio Azure e alle verifiche JSON/Hybrid SQL. Il piano è concluso; prova del talk e ripristino distruttivo restano fuori dal suo perimetro.

## Criteri di completamento

- Dopo la verifica una tantum dei prerequisiti dell'Azure SQL Database esterno, un avvio Aspire rende disponibili le due app dopo migrations, seed e indicizzazione.
- L'AppHost è il file `src\apphost.cs`, generato tramite Aspire CLI, senza progetto AppHost dedicato.
- Un solo database contiene oggetti isolati e seed equivalente nei due schemi.
- Il catalogo outdoor collega tutti gli esempi; quantità e distribuzione del seed sono documentate e sufficienti anche alla ricerca approssimata.
- Gli indici vettoriali Azure sono creati solo dopo il seed e ne viene verificata la versione corrente; EF11 esegue il proprio SQL nativo, incluso `TOP (...) WITH APPROXIMATE`. Il dataset resta statico durante la demo.
- Ogni app ha le tre pagine concordate, con Interactive Server globale.
- Il nuovo esempio JSON confronta la stessa membership server-side: `OPENJSON` in EF10 e `JSON_CONTAINS` in EF11; `tags.json` è aggiornato tramite il backfill esplicito versione 2→3.
- EF11 offre sia la baseline hybrid a due comandi con RRF, sia una modalità SQL a comando singolo con scoring esplicitamente diverso; la generazione del singolo comando tramite `FreeTextTable`, `VectorSearch` e `FullJoin` è verificata su Azure, con `WithApproximate` nella variante ANN.
- Ogni esempio mostra i comandi reader completati associati all'azione e gli eventuali errori; la pagina ricerca distingue l'eventuale SQL diagnostico di una query fallita dai comandi realmente completati.
- Il confronto distingue differenze di EF, workaround e capacità del database.
- Nessun servizio di generazione degli embedding è necessario durante la presentazione; Azure SQL richiede connettività e un'alternativa offline acquisita.
- Ogni step include documentazione e verifica prima di essere considerato completato.

## Riferimenti

- [Novità di EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew)
- [Contains con JSON_CONTAINS in EF11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew#contains-operations-using-json_contains)
- [JSON_CONTAINS: semantica e limiti SQL](https://learn.microsoft.com/sql/t-sql/functions/json-contains-transact-sql?view=azuresqldb-current)
- [Query hybrid con FullJoin nell'esempio EF11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew?tabs=fluent-api#hybrid-search)
- [Breaking changes di EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes)
- [Ricerca vettoriale con SQL Server](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/vector-search)
- [CREATE VECTOR INDEX e disponibilità delle versioni](https://learn.microsoft.com/sql/t-sql/statements/create-vector-index-transact-sql?view=sql-server-ver17)
- [Ricerca full-text con SQL Server](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/full-text-search)

Le API e le capacità sperimentali vanno verificate sulle versioni effettivamente fissate per la demo. Questo piano non presuppone che il solo nome dell'immagine SQL Server garantisca tutte le funzionalità richieste.

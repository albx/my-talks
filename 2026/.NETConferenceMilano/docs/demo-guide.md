# Guida alla demo EF Core 11

## Avvio attuale — Azure SQL Database

Dal 20 novembre 2026 la demo usa un **Azure SQL Database già provisionato**, condiviso dalle app tramite gli schemi `net10` e `net11`. Le sezioni sul container SQL Server 2025 documentano le prove locali precedenti: il container e il volume persistente restano intatti, ma non vengono avviati dall'AppHost attuale.

### Configurazione e prerequisiti

- Configurare `ConnectionStrings:demo` nei user secrets dell'AppHost file-based `src\apphost.cs`. È possibile usare **Imposta parametro** sulla risorsa `demo` del dashboard e salvarlo nei secrets, oppure `dotnet user-secrets set --file .\src\apphost.cs "ConnectionStrings:demo" "<connection string>"`. Non inserire credenziali in `appsettings.json` né nella cronologia condivisa dei comandi; preferire il dashboard per immettere il segreto.
- `AddConnectionString("demo")` legge la configurazione, inclusi i secrets; `.WithReference(database)` fornisce `ConnectionStrings__demo` alle app e al runner EF10. Il valore versionato in `src\appsettings.json` è soltanto un placeholder. Non passare la connessione come secondo parametro di `AddConnectionString`: quel parametro indica il nome della variabile d'ambiente.
- Usare un database dedicato alla demo, non `master`: al primo avvio le migrations creano gli oggetti nei due schemi e le app inseriscono le fixture. L'identità SQL deve poter creare schemi, tabelle, cataloghi full-text e indici, oltre a leggere e inserire i dati della demo. Non utilizzare i comandi dashboard **Drop Database** o **Reset Database** sul database condiviso.
- Verificare una tantum l'accesso dal computer del talk, le regole firewall, compatibilità `170`, tipi nativi `json` e `vector` e full-text italiano (`lcid = 1040`). La connessione verificata usa autenticazione SQL, `Encrypt=True` e `TrustServerCertificate=False`. Nessun pacchetto di autenticazione Entra aggiuntivo è necessario per questo percorso.
- Azure SQL supporta gli indici vettoriali e `VECTOR_SEARCH` GA secondo la documentazione corrente. Non trasferire automaticamente il bootstrap locale `USE [demo]` o `PREVIEW_FEATURES`: il nome fisico del database può essere diverso e la configurazione preview riguarda la prova locale SQL Server 2025.

L'AppHost non aggiunge un preflight permanente né cambia l'ordine di avvio delle due app. Ciascuna app attende le proprie migrations, carica il seed solo sul proprio schema vuoto, crea l'indice vettoriale dopo i dati e attende la popolazione full-text prima di rispondere al health check. La risorsa connection string da sola non verifica la raggiungibilità SQL.

### Comandi dalla root

```powershell
aspire start --non-interactive --apphost .\src\apphost.cs
aspire wait demo-net10 --apphost .\src\apphost.cs
aspire wait demo-net11 --apphost .\src\apphost.cs
aspire describe --apphost .\src\apphost.cs
aspire stop --non-interactive --apphost .\src\apphost.cs
```

Aprire le URL delle app indicate dal dashboard o da `aspire describe`, senza dedurre le porte. L'arresto normale non elimina il database Azure o il volume locale. Ollama resta disabilitato nel normale avvio; non rigenerare gli embedding per cambiare soltanto il database.

### Risultati verificati su Azure (2026-11-20)

Il controllo iniziale ha trovato Azure SQL (`EngineEdition = 5`), compatibilità `170`, tipi `json` e `vector`, full-text installato, lingua italiana e nessuna tabella utente. Il primo avvio ha completato migrations e seed tramite l'orchestrazione esistente.

| Controllo | net10 | net11 |
|---|---|---|
| Migrations applicate | 5 | 5 |
| Categorie / prodotti / recensioni | 12 / 110 / 300 | 12 / 110 / 300 |
| Embedding non-NULL | 110 | 110 |
| Indice `IX_Products_Embedding` | Versione effettiva `4` | Versione effettiva `4` |
| Full-text: stato / elementi | `0` (inattivo) / 110 | `0` (inattivo) / 110 |
| Health dopo l'inizializzazione | Healthy | Healthy |

Le prove interattive in browser hanno verificato 60 casi funzionali e due prove di isolamento fra circuiti: ricerca per codice, filtro materiale (errore intenzionale e gestito in EF10; 16 prodotti in EF11), query singola/split, prezzo massimo/minimo e tutte le sei query preparate nelle modalità allora disponibili. Ogni ricerca ha restituito cinque risultati con categorie valorizzate; full-text e vettoriale mostrano un comando completato, la hybrid RRF due. Sono riuscite anche esatta e approssimata EF11, incluse le ibride RRF con entrambi i percorsi vettoriali, senza SQL raw sostitutivo o interceptor di compatibilità. Per tutte le sei query, le ricerche vettoriali esatte EF10 ed EF11 mostrano gli stessi prodotti, categorie e distanze.

Nel successivo avvio del 20 novembre, le migrations con la colonna `Tags` e il backfill versione 2→3 sono riusciti in entrambi gli schemi: i log mostrano la lettura delle colonne tag, gli aggiornamenti dei prodotti e l'avanzamento del manifest. Entrambe le app sono tornate healthy e la membership JSON è stata verificata dal browser. Il primo tentativo Hybrid SQL ha fallito durante la materializzazione dei candidati presenti su un solo lato; dopo un rebuild completo l'errore si è ripetuto. La proiezione ora usa chiave, rank e distanza nullable e lo score non usa `.Value`; dopo il rebuild successivo, entrambe le varianti sono state eseguite dal browser e i comandi generati dalle API EF11 sono stati completati senza la precedente eccezione.

La split query mostra due comandi in entrambe le app: nel comando delle recensioni il join a `Categories` è presente in EF10 e assente in EF11. Il reset del pannello è stato provato fra le operazioni. Il secondo avvio ha mantenuto entrambe le app healthy; i log di startup mostrano letture dei manifest/conteggi senza nuovi inserimenti o creazione di indici. Non presentare il catalogo di 110 prodotti come un benchmark delle prestazioni ANN.

### Preparazione del talk e limiti

Avviare e interrogare il database prima della sessione, soprattutto se il tier Azure può andare in pausa; controllare firewall e rete dalla macchina effettiva. Conservare SQL e risultati acquisiti per un'alternativa alla demo live. Gli embedding non richiedono servizi esterni durante il talk, ma Azure SQL richiede connettività.

Il ripristino distruttivo, la durata del talk e il cambio di autenticazione non fanno parte delle prove sopra. In caso di manifest o conteggi incoerenti, fermare e ispezionare lo schema: il seed non sovrascrive i dati né ricostruisce automaticamente un indice mancante.

La solution compila, ma EF10 mantiene gli advisory NuGet preesistenti su `System.Security.Cryptography.Pkcs 9.0.11` (NU1902/NU1903). Non sono stati modificati i pacchetti per il passaggio ad Azure SQL; la loro valutazione resta separata.

- [CREATE VECTOR INDEX su Azure SQL](https://learn.microsoft.com/sql/t-sql/statements/create-vector-index-transact-sql?view=azuresqldb-current)
- [VECTOR_SEARCH e sintassi corrente](https://learn.microsoft.com/sql/t-sql/functions/vector-search-transact-sql?view=azuresqldb-current)

## Step 1 — Verifica SQL Server 2025

### Prerequisiti

- Docker con engine Linux su architettura x86-64. Microsoft indica SQL Server Linux container come supportato su host Linux x86-64; il motore Docker usato per la verifica ha riportato `linux x86_64`.
- Per il container, la quickstart Microsoft indica almeno 2 GB di RAM e 2 GB di spazio disco. Sono minimi del motore, non una stima delle risorse necessarie all'intera demo.
- SQL Server 2025 (17.x); la ricerca vettoriale approssimata richiede l'abilitazione delle funzionalità preview a livello database.

### Immagine scelta

Tag fissato per la demo: `mcr.microsoft.com/mssql/server:2025-CU11-ubuntu-24.04`.

Il tag è stato verificato nel registry e scaricato con successo. Il digest restituito dal pull è `sha256:05644dad1266ca3d445d1e8f6d2ebb9a6a03df9a39376e0f7b48917356dca9d9`; il motore ha riportato la versione `17.0.5065.9`. Il Dockerfile dell'immagine derivata fissa sia il tag sia il digest, mentre l'AppHost usa `WithDockerfile` per far costruire l'immagine ad Aspire.

### Matrice delle capacità

| Capacità | Esito sulla build verificata | Requisiti o limiti |
|---|---|---|
| Tipo `vector(n)` | Verificato | Il tipo è disponibile a tutti i livelli di compatibilità; la prova è stata eseguita con livello `170`. |
| Ricerca vettoriale esatta | Disponibile tramite `VECTOR_DISTANCE` | Non richiede un indice approssimato. |
| Indice vettoriale DiskANN e ricerca approssimata | Verificati con 100 vettori non-NULL | In SQL Server 2025 sono funzionalità preview: attivare `PREVIEW_FEATURES` nel database utente. Il minimo documentato per creare l'indice è 100 righe con vettore non-NULL. |
| Sintassi ANN | EF11 genera `VECTOR_SEARCH(...)` con `TOP (...) WITH APPROXIMATE` tramite `VectorSearch().Take(...).WithApproximate()` | La CU11 fissata non ha riconosciuto `WITH APPROXIMATE`; su Azure SQL la nuova sintassi è stata generata ed eseguita con successo. |
| Modifiche dopo la creazione dell'indice | Non supportate dal formato creato in questa prova | Un `INSERT` dopo la creazione dell'indice ha restituito l'errore 42231. Caricare il seed prima di creare l'indice; per sostituire il dataset, eliminare e ricreare l'indice. |
| Full-text nel container ufficiale | Non incluso | `FULLTEXTSERVICEPROPERTY('IsFullTextInstalled')` ha restituito `0`. |
| Full-text con pacchetto aggiunto | Verificato nel container di prova e nell'immagine derivata | Il Dockerfile installa `mssql-server-fts=17.0.5065.9-3`, allineato al motore `17.0.5065.9`. Il controllo di Full-Text nello script di inizializzazione e la readiness delle risorse sono riusciti all'avvio Aspire. |

La prova vettoriale ha impostato `PREVIEW_FEATURES` dopo aver selezionato il database `DemoProbe`: l'impostazione non può essere attivata mentre la sessione usa `master`. `CREATE VECTOR INDEX` ha inoltre richiesto `SET QUOTED_IDENTIFIER ON`. Questi passaggi vanno mantenuti nella sequenza di inizializzazione.

### Verifiche riproducibili

Il container base è stato avviato con il tag sopra, senza volume persistente e con credenziali temporanee non salvate nel repository. Nel database di prova, con livello di compatibilità 170, la sequenza minima per l'indice è:

```sql
ALTER DATABASE DemoProbe SET COMPATIBILITY_LEVEL = 170;
GO
USE DemoProbe;
GO
ALTER DATABASE SCOPED CONFIGURATION SET PREVIEW_FEATURES = ON;
GO
CREATE TABLE dbo.VectorProbe
(
    Id int NOT NULL PRIMARY KEY,
    Embedding vector(3) NOT NULL
);
-- Inserire almeno 100 righe con vettore non-NULL prima di creare l'indice.
SET QUOTED_IDENTIFIER ON;
GO
CREATE VECTOR INDEX IX_VectorProbe_Embedding
ON dbo.VectorProbe (Embedding) WITH (METRIC = 'cosine', TYPE = 'DiskANN');
GO
```

Il test ANN sulla build scelta ha usato la forma legacy documentata:

```sql
DECLARE @query vector(3) = CAST('[0.0,1.0,0.0]' AS vector(3));
SELECT Id, distance
FROM VECTOR_SEARCH
(
    TABLE = dbo.VectorProbe,
    COLUMN = Embedding,
    SIMILAR_TO = @query,
    METRIC = 'cosine',
    TOP_N = 5
)
ORDER BY distance;
```

Per testare il full-text nel container di prova è stato aggiunto il repository SQL Server 2025 per Ubuntu 24.04 e installato `mssql-server-fts`. Il pacchetto è stato allineato alla versione del motore (`17.0.5065.9`); dopo il riavvio sono riusciti la creazione del catalogo e dell'indice full-text e un'interrogazione `CONTAINSTABLE`. Nello step di orchestrazione questa installazione va riprodotta in un'immagine derivata, non eseguita manualmente durante l'avvio della demo.

### Decisioni e limiti per i prossimi step

- Mantenere fissati tag e digest dell'immagine SQL Server base nel Dockerfile derivato; l'AppHost lo userà tramite `WithDockerfile`.
- L'immagine derivata in `src\sqlserver\Dockerfile` aggiunge il pacchetto `mssql-server-fts` allineato al motore; `WithDockerfile(@"sqlserver")` ne delega la build ad Aspire e lo script di inizializzazione controlla la disponibilità di Full-Text.
- Semina e creazione dell'indice vettoriale devono essere serializzate: prima tutti i dati, poi l'indice. Il volume pianificato di 2.000 prodotti supera il minimo di 100, ma va verificato nuovamente sul seed definitivo.
- La build fissata supporta una prova ANN, ma usa una forma legacy e l'indice impedisce DML successivo. Se il provider EF o la demo richiedono la sintassi ANN più recente o aggiornamenti live dei vettori, prima di implementare la pagina ricerca occorre provare una CU che esponga tali capacità e aggiornare tag e risultati di questa sezione.
- La ricerca vettoriale indicizzata è preview in SQL Server 2025; non va presentata come funzionalità GA.

### Riferimenti

- [SQL Server 2025 Linux container quickstart](https://learn.microsoft.com/sql/linux/install-upgrade/quickstart-install-docker?view=sql-server-ver17)
- [SQL Server Full-Text Search su Linux](https://learn.microsoft.com/sql/linux/install-upgrade/setup-full-text-search?view=sql-server-ver17)
- [Configurare i repository SQL Server 2025 per Linux](https://learn.microsoft.com/sql/linux/install-upgrade/change-repo-2025?view=sql-server-ver17)
- [Tipo di dati vector](https://learn.microsoft.com/sql/t-sql/data-types/vector-data-type?view=sql-server-ver17)
- [CREATE VECTOR INDEX: requisiti e versioni dell'indice](https://learn.microsoft.com/sql/t-sql/statements/create-vector-index-transact-sql?view=sql-server-ver17)
- [VECTOR_SEARCH](https://learn.microsoft.com/sql/t-sql/functions/vector-search-transact-sql?view=sql-server-ver17)
- [Impostazioni database-scoped e PREVIEW_FEATURES](https://learn.microsoft.com/sql/t-sql/statements/alter-database-scoped-configuration-transact-sql?view=sql-server-ver17)
- [Tag delle immagini SQL Server in MCR](https://mcr.microsoft.com/en-us/artifact/mar/mssql/server/tags)

## Step 2 — Solution e applicazioni

### Struttura

- `EfCore11Demo.slnx` raccoglie i tre progetti in `src`.
- `Demo.Net10` è una Blazor Web App con target `net10.0`; `Demo.Net11` usa `net11.0`. Entrambe hanno interattività Interactive Server globale, una home comune, il badge di versione e le route placeholder `complex-types`, `linq-sql` e `search`.
- `Demo.ServiceDefaults` centralizza service discovery, resilienza HTTP, OpenTelemetry e gli endpoint di health check. Il progetto targetta `net10.0` ed è referenziato da entrambe le app; la build conferma la compatibilità del riferimento anche da `Demo.Net11`, senza multi-targeting.
- `src\apphost.cs` è l'AppHost C# file-based creato con Aspire CLI 13.6.5; `src\aspire.config.json` lo seleziona. Alla fine dello step 2 era privo di risorse; lo step 3 configura l'orchestrazione descritta di seguito.
- `src\sqlserver\Dockerfile` costruisce l'immagine SQL Server derivata descritta nello step 3.

### Verifiche e comandi

Da root del repository:

```powershell
dotnet build .\EfCore11Demo.slnx
aspire start --non-interactive --apphost .\src\apphost.cs --format Json
aspire ps --format Json
aspire stop --non-interactive --apphost .\src\apphost.cs
```

La build ha completato entrambi i target e ServiceDefaults con zero avvisi e zero errori. La CLI ha riconosciuto e avviato l'AppHost dal percorso indicato; il processo è stato poi arrestato correttamente. Non sono stati aggiunti o avviati container o altri servizi.

## Step 3 — Orchestrazione Aspire e SQL Server

### Immagine e database

- `src\sqlserver\Dockerfile` parte da `mcr.microsoft.com/mssql/server:2025-CU11-ubuntu-24.04`, fissata al digest documentato sopra, e installa `mssql-server-fts=17.0.5065.9-3`. Il Dockerfile ripristina l'utente runtime `mssql`.
- In `src\apphost.cs`, `AddSqlServer("sql").WithDockerfile(@"sqlserver")` mantiene l'integrazione SQL Server tipizzata e usa `src\sqlserver` come contesto. Aspire costruisce l'immagine durante l'avvio; non occorre eseguire un `docker build` o assegnare un tag manualmente.
- La risorsa SQL usa il volume nominato `efcore11demo-sql-data`. Aspire crea il database `demo`; il callback `OnResourceReady` verifica Full-Text e imposta compatibilità `170` e `PREVIEW_FEATURES` quando il database è sano. `WaitFor(database)` impedisce alle app di avviarsi prima che il callback termini.
- Le app `demo-net10` e `demo-net11` ricevono il riferimento al database e attendono la sua readiness. Entrambe espongono il controllo HTTP `/health`; le credenziali SQL sono gestite dall'integrazione Aspire e non sono archiviate nel repository.

```mermaid
flowchart LR
    sql["SQL Server 2025 + Full-Text<br/>volume nominato"] --> demo["Database demo<br/>compatibilità 170 + PREVIEW_FEATURES"]
    demo -->|reference + WaitFor| net10["Demo.Net10"]
    demo -->|reference + WaitFor| net11["Demo.Net11"]
```

### Avvio e verifica

Da root del repository:

```powershell
aspire start --non-interactive --apphost .\src\apphost.cs
aspire wait demo --apphost .\src\apphost.cs
aspire wait demo-net10 --apphost .\src\apphost.cs
aspire wait demo-net11 --apphost .\src\apphost.cs
aspire describe --apphost .\src\apphost.cs
aspire logs --apphost .\src\apphost.cs --search "Failed to create database"
aspire stop --non-interactive --apphost .\src\apphost.cs
```

Il 14 novembre 2026 l'inizializzazione tramite `WithCreationScript` ha restituito SQL 5011 anche con database online e permessi amministrativi; la health check poteva comunque passare perché l'integrazione registrava l'errore senza rilanciarlo. La configurazione è stata spostata in `database.OnResourceReady`, dopo la readiness SQL: il callback ha completato il controllo Full-Text e le impostazioni del database; entrambe le app sono risultate sane e i log non mostrano più `Failed to create database` né SQL 5011. Il volume persistente è rimasto intatto. `aspire wait demo` verifica la health check; l'avvio sano delle app dipendenti verifica anche che `WaitFor` abbia atteso il callback.

Le app hanno i riferimenti e le dipendenze di readiness configurati; gli step 4-6 hanno aggiunto migrations, seed e verifica dell'indice. L'arresto normale dell'AppHost mantiene il volume dati. Il reset dei dati persistenti non è stato eseguito: richiede un'operazione esplicita e non fa parte dell'avvio ordinario.

## Step 4 — Modello EF Core 11 e migration (verificato)

- L'AppHost definisce la risorsa `demo-net11-migrations` tramite `AddEFMigrations("demo-net11-migrations").RunDatabaseUpdateOnStart()`.
- `demo-net11` attende il completamento della risorsa migration con `WaitForCompletion`; `Demo.Net11` non applica più le migration autonomamente all'avvio, evitando due responsabili per l'update.
- La migration `20261115100902_InitialNet11` crea catalogo e indice full-text con SQL esplicito, fuori dalla transazione EF; il `Down` elimina prima l'indice e poi il catalogo.
- L'indice full-text non è mappato nel modello TPT usato dalle migrations, per evitare il delta instabile segnalato da `has-pending-model-changes`. Il read model separato per la ricerca dichiara invece catalogo e indice come metadati per tradurre `FreeTextTable`; non viene usato per generare migrations.
- Per il mapping TPT, la chiave di `Product.Id` non dichiara un nome SQL esplicito. La migration assegna nomi distinti alle PK delle tabelle `Products`, `DigitalProducts` e `PhysicalProducts`.
- `EnableRetryOnFailure()` è configurato per gestire errori transitori di connessione SQL Server.
- La build, gli script `Up`/`Down` e `has-pending-model-changes` sono riusciti. Il 15 novembre 2026 Aspire ha applicato `20261115100902_InitialNet11`; il controllo read-only riporta 1 migration applicata, 0 pending e nessuna modifica al modello.
- I log registrano errori di connessione transitori `10054` prima del completamento; `EnableRetryOnFailure()` ha consentito al comando di proseguire e l'update è terminato con successo. L'avviso EF sulle operazioni non transazionali è atteso per il DDL full-text.
- Lo step 4 è verificato. `RunDatabaseUpdateOnStart` applica automaticamente le migration quando si avvia Aspire.

## Step 5 — Modello EF Core 10 e migration (verificato)

- `Demo.Net10` usa EF Core e il provider SQL Server `10.0.13`; il modello usa lo schema `net10` e la history `net10.__EFMigrationsHistory`.
- La gerarchia conserva il mapping TPT. Poiché EF10 non supporta complex types/JSON su TPT né indici su proprietà annidate di complex types, `ProductCode`, `Brand` e `WeightGrams` sono scalari. `Specifications` resta un value object CLR serializzato in una colonna JSON tramite value converter.
- Gli indici configurati sono su proprietà scalari: nome categoria, codice prodotto univoco, marca, categoria e recensioni. Il full-text è SQL esplicito nella migration: crea `net10_catalog` prima dell'indice su `Products`; il `Down` elimina indice e catalogo.
- L'AppHost usa il runner console `Demo.Net10.Migrations` (`net10.0`) per applicare le migration con `Database.MigrateAsync`; `demo-net10` attende il suo completamento. `AddEFMigrations` non è adatto a questo caso: l'AppHost `net11.0` forza quel framework anche sul comando EF10. `Demo.Net10` registra `DemoDbContext` tramite `AddDbContextFactory` e non applica migration autonomamente.
- La migration `20261115172254_InitialNet10` è stata generata; la build, `has-pending-model-changes` e gli script `Up`/`Down` sono riusciti. La verifica dello script conferma oggetti e history limitati a `net10`, senza riferimenti a `net11`. L'avvio tramite Aspire ha applicato la migration.
- La build segnala advisory NuGet moderati/alti per il pacchetto transitivo `System.Security.Cryptography.Pkcs 9.0.11`; l'aggiornamento è separato dal mapping EF10.
- L'avvio dell'AppHost applica automaticamente le migration. La migration iniziale EF10 e le migration correttive del manifest sono state applicate al database persistente; i controlli di build, modello e script SQL sono descritti nello step 6.

## Step 6 — Fixture e seed EF10/11

- `Demo.Data` contiene il catalogo scalare condiviso (`catalog.json`), il fixture separato `tags.json`, i DTO e la validazione completa. La versione 3 contiene 12 categorie, 110 prodotti (40 curati), 300 recensioni e 6 query; il catalogo include prodotti senza recensioni, con una recensione e con molte recensioni.
- `Demo.Data.FixtureGenerator` genera una tantum gli embedding dei prodotti e delle query tramite Ollama con `qwen3-embedding:4b` a 1536 dimensioni. Scrive `product-embeddings.f32`, `query-embeddings.f32` e `embedding-manifest.json`; rifiuta di sovrascrivere output esistenti e registra versione, modello/provider, dimensioni e conteggi, senza hash. Gli output versionati contengono 110 vettori prodotto e 6 vettori query.
- In `src\appsettings.json`, `LocalModel:EnableFixtureGenerator` è `false` per default. Abilitandolo per la preparazione, Aspire avvia Ollama nel volume `efcore11demo-ollama-data` e registra il generatore come risorsa ad avvio esplicito. La client integration `CommunityToolkit.Aspire.OllamaSharp` riceve endpoint e modello da Aspire; non servono risorse Azure, chiavi o user secrets.
- `Demo.Net10.Data.CatalogSeeder` e `Demo.Net11.Data.CatalogSeeder` mappano e inseriscono separatamente nei rispettivi schemi. Su schema vuoto scrivono categorie, prodotti, recensioni e manifest in una transazione; al riavvio confrontano solo metadati essenziali, conteggi e presenza dell'indice, senza rileggere tutte le righe. Le quantità ridotte non richiedono il batching applicativo precedente.
- Ogni seeder verifica almeno 100 vettori non-null prima di creare l'indice, poi attende la popolazione full-text. Al primo avvio, le migrations e il seed sono stati eseguiti e entrambe le app hanno raggiunto lo stato healthy. Rebuild e avvii successivi di EF10 ed EF11 hanno raggiunto di nuovo healthy, verificando il percorso con manifest, conteggi e indice già presenti.
- Per conservare la history delle migration esistenti, EF10 ed EF11 hanno ciascuno le migration correttive `DropFixtureHash` e `RenameDeploymentToProvider`, generate con i rispettivi tool locali e applicate all'avvio. Gli script SQL e i modelli sono stati verificati; non è stato acquisito un conteggio SQL indipendente. La validazione funzionale delle ricerche e dei candidati preparati resta negli step 10 e 11.
- `Demo.Data.FixtureGenerator --validate` carica e controlla catalogo, manifest ed entrambi i file embedding; la validazione offline della fixture completa generata è riuscita.

Per rigenerare gli embedding, verificare prima lo stato delle migrations del database persistente, abilitare temporaneamente `LocalModel:EnableFixtureGenerator` e avviare Aspire. Al primo avvio Ollama scarica il modello; le app demo non possono completare il seed finché i file embedding non sono presenti. Selezionare `demo-data-fixture-generator` nel dashboard, attendere il completamento, quindi arrestare Aspire, ricostruire `Demo.Net10` e `Demo.Net11` per copiare i file fixture negli output e riportare `EnableFixtureGenerator` a `false` prima del successivo avvio.

Il generatore non sovrascrive i propri output. Per rigenerare esplicitamente, conservare `catalog.json` e rimuovere soltanto i file embedding e manifest generati, compresi eventuali `.tmp` incompleti, quindi rilanciare il generatore. Ogni modifica a catalogo, query o embedding richiede l'incremento della versione del dataset. Il passaggio tag-only da versione 2 a 3 è l'eccezione gestita dal backfill descritto allo step 9b; altri cambiamenti ai dati non vengono applicati automaticamente e richiedono un aggiornamento esplicito del database. Il ripristino distruttivo non è automatico e la relativa procedura SQL non è ancora stata provata.

## Step 7 — Pannello SQL intercettato

Ogni app contiene un `QueryCommandInterceptor` e il componente `GeneratedQueryPanel`. La pagina apre una cattura per il `DbContext` dell'azione; l'interceptor registra `CommandText` quando EF Core completa un comando di lettura e restituisce la lista in ordine al pannello tramite `Commands`. Può inoltre passare un errore tramite `Error` e collegare `OnReset` al metodo che azzera lo stato della pagina. La cattura si chiude al termine dell'operazione e non include query di altri contesti o circuiti.

Il pannello mostra solo comandi di lettura completati con successo. In caso di errore, visualizza l'errore e gli eventuali comandi completati prima di esso; una query non traducibile non produce comandi. L'interceptor acquisisce il testo SQL con i placeholder ma non i valori dei parametri. Non misura la durata per comando; la pagina LINQ verso SQL mostra separatamente la durata complessiva di `ToListAsync()`.

L'interceptor è registrato per l'applicazione ma acquisisce SQL solo mentre esiste una cattura associata al `DbContext` specifico. Le build EF10/EF11 sono riuscite; la cattura runtime di entrambi i comandi split è stata verificata su Azure SQL il 20 novembre 2026.

## Step 8 — Complex types

La pagina `/complex-types` è implementata in entrambe le app con due operazioni e il relativo `GeneratedQueryPanel`:

- **Carica per codice** (`OUT-0001` di default): EF11 filtra su `ProductInfo.Code` e proietta campi di `ProductInfo`, `Details` e `Specifications`. EF10 filtra sulla proprietà scalare `ProductCode`, legge la specifica come valore JSON convertito e ne presenta i campi annidati dopo la materializzazione.
- **Filtra per materiale** (`nylon ripstop` di default): EF11 filtra sul server per `Specifications.Material`, mappato come proprietà annidata del complex type JSON. EF10 prova intenzionalmente lo stesso filtro nella query LINQ: la traduzione fallisce perché EF Core non consente query sui membri di proprietà value-converted. La pagina intercetta e mostra l'errore atteso e specifica che non è stato generato né inviato SQL; l'app e il circuito restano attivi.

Il risultato verificato su Azure SQL il 20 novembre 2026 con i valori iniziali è la tenda `OUT-0001` (Tenda Aliseo 2P, Nordvia, nylon ripstop) nel primo esempio e 16 prodotti nel filtro EF11; EF10 mostra l'errore di traduzione atteso senza un comando intercettato. Le query sono `AsNoTracking`, non caricano la colonna embedding e non aggiungono scritture. Il pannello mostra i comandi di lettura completati, non una rappresentazione diagnostica.

## Step 9 — Traduzione LINQ verso SQL

La pagina `/linq-sql` è implementata in entrambe le app. Il valore iniziale `OUT-0018` (Piumino Sosta Calda, categoria Abbigliamento tecnico, 7 recensioni) carica la navigazione di riferimento `Category` e la collezione `Reviews`; la query può essere eseguita in modalità singola o split. Il filtro usa `ProductCode` in EF10 e `ProductInfo.Code` in EF11, mentre gli include e la selezione della modalità sono equivalenti.

In modalità singola, il pannello mostra il comando completato e consente di confrontare le colonne in `ORDER BY`: EF10 include `Category.Id`, EF11 la rimuove come chiave ridondante della navigazione di riferimento. In modalità split, l'interceptor mostra in ordine sia il comando principale sia quello delle recensioni; il confronto atteso è il join a `Categories` presente nel comando secondario EF10 e rimosso da EF11. Questo è il punto che `ToQueryString()` non poteva mostrare.

La sezione sul prezzo usa `MaxByAsync`/`MinByAsync` in EF11 e `OrderBy`/`FirstOrDefaultAsync` in EF10; il pannello mostra il comando effettivamente completato. La durata riportata per la query con include misura il tempo complessivo di `ToListAsync()`, inclusi accesso al database e materializzazione: non è una misura per comando né un benchmark. Roundtrip e coerenza dei dati restano trade-off da considerare nelle split query. I piani di esecuzione e un caso di rimozione cast non sono inclusi. Query singola, split e prezzo massimo/minimo sono stati provati nelle due app su Azure SQL il 20 novembre 2026.

## Step 9b — Tag in JSON: `Contains`

Il fixture `tags.json` associa a ciascun codice prodotto una lista di tag, anche vuota. La versione 3 del catalogo, del manifest e del fixture tag contiene 110 prodotti; gli embedding restano invariati perché ordine e testi usati per generarli non sono cambiati. Entrambi i modelli web mappano `Product.Tags` come collezione primitiva EF su colonna SQL `json`, senza value converter.

Nella pagina `/linq-sql`, l'azione sui tag usa la stessa membership LINQ server-side letterale (`Tags.Contains("trekking")`) in EF10 e EF11 e mostra codice, nome e tag. EF10 traduce il predicato con `OPENJSON`; EF11 usa `JSON_CONTAINS` con livello di compatibilità `170`. Il literal è intenzionale: con una variabile catturata il provider attuale genera `OPENJSON`, mentre la costante non nulla consente la traduzione automatica in `JSON_CONTAINS`. I prodotti con array vuoto non corrispondono al tag.

Le migrations `20261120204801_AddProductTags` (EF10) e `20261120204758_AddProductTags` (EF11) aggiungono la colonna non nullable con default `[]`. Quando l'app avvia un database con manifest versione 2, il seeder controlla conteggi e corrispondenza esatta dei codici, aggiorna i tag in transazione e porta il manifest a versione 3 solo dopo il backfill. L'indice vettoriale non viene rimosso o ricreato; se manca, il seeder fallisce esplicitamente. Il 20 novembre migrations e backfill sono riusciti su Azure in entrambi gli schemi; la membership JSON è stata verificata dal browser. L'aspetto dimostrato è la traduzione: stessa query LINQ, `OPENJSON` in EF10 e `JSON_CONTAINS` in EF11.

## Step 10 — Ricerca full-text e vettoriale

La pagina `/search` usa le sei query preparate in `catalog.json` e i relativi embedding precalcolati; non genera vettori durante la demo. Selezionare una query e scegliere full-text, vettoriale, ibrida RRF oppure Hybrid SQL EF11. Il full-text consente di modificare il testo; le modalità vettoriale e ibride usano l'embedding della query selezionata. I risultati sono limitati ai primi cinque.

- **Full-text:** EF10 usa `FREETEXTTABLE` tramite `Database.SqlQuery` parametrizzato. EF11 usa `FreeTextTable` LINQ su un read model semplice dedicato alla ricerca, che mappa `net11.Products` senza l'ereditarietà TPT del modello principale; così l'API EF11 genera il comando con ranking sulle colonne `Name` e `Description`.
- **Vettoriale esatta:** EF10 ordina per `EF.Functions.VectorDistance("cosine", ...)`; EF11 usa `VectorSearch()` senza `WithApproximate()`, quindi esegue kNN esatto. La distanza minore indica maggiore similarità.
- **Vettoriale approssimata:** disponibile solo in EF11 tramite `VectorSearch().Take(5).WithApproximate()`. Su Azure SQL il comando `TOP (...) WITH APPROXIMATE` è stato eseguito con successo con gli indici creati dal seed. La CU11 locale non riconosce questa sintassi; non usarla per il percorso live EF11. In caso di errore, la pagina conserva anche la SQL diagnostica.
- **Ibrida:** esegue una ricerca full-text e una vettoriale e unisce i due insiemi in memoria con Reciprocal Rank Fusion. Il punteggio RRF usa le posizioni dei risultati (`1 / (60 + posizione)`), non somma direttamente rank full-text e distanze cosine. Il pannello mostra i due comandi SQL nell'ordine di esecuzione.
- **Hybrid SQL EF11:** modalità sperimentale separata che compone full-text e vettoriale con `FullJoin` in un solo comando SQL. Riusa la modalità vettoriale selezionata (esatta o `WithApproximate`) e include i candidati presenti su un solo lato; la proiezione scalare e i valori rank/distanza nullable evitano accessi a valori assenti. Il punteggio `1 / (60 + FullTextRank) + 1 / (60 + VectorDistance)` usa rank grezzo e distanza, non le posizioni: non è RRF e può ordinare diversamente. I pareggi non hanno un ordinamento secondario esplicito. La baseline RRF resta disponibile e invariata; EF10 non espone questa modalità.

Le query SQL della pagina sono di sola lettura e i valori restano parametri; il pannello intercetta il testo SQL senza i valori. La ricerca approssimata richiede l'indice vettoriale creato dal seed; è GA su Azure SQL secondo la documentazione corrente, mentre resta preview su SQL Server 2025.

La proiezione vettoriale EF11 usa un join LINQ esplicito a `Categories` **dopo** la selezione dei cinque candidati e ordina il risultato finale per distanza. Nella versione verificata, l'accesso diretto a `result.Value.Category.Name` non generava il join e mostrava categorie vuote; il join esplicito mantiene `VECTOR_SEARCH` e `WITH APPROXIMATE` nel SQL realmente eseguito, senza query aggiuntive o caricamento client della categoria.

**Stato della verifica (2026-11-20):** tutte le sei query preparate sono state eseguite dal browser su Azure SQL: full-text, vettoriale esatta e ibrida RRF EF10; full-text, vettoriale esatta/approssimata e ibrida RRF esatta/approssimata EF11. Ogni ricerca ha restituito cinque risultati e il numero atteso di comandi completati. Il read model non-TPT e le API EF11 sono rimasti invariati.

Le nuove estensioni JSON e Hybrid SQL sono state verificate dal browser su Azure. Per il confronto tra versioni, il criterio è il SQL generato dalle API: `Tags.Contains("trekking")` produce `OPENJSON` in EF10 e `JSON_CONTAINS` in EF11; `FreeTextTable`, `VectorSearch` e `FullJoin` generano un singolo comando Hybrid SQL EF11, con `WITH APPROXIMATE` nella variante ANN. Dopo due tentativi Hybrid SQL falliti in materializzazione, la proiezione corretta usa chiave, rank e distanza nullable e lo score non usa `.Value`; il retest ha completato entrambe le varianti. La validazione non richiede equivalenza dei risultati tra le modalità.

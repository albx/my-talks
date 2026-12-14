# EF Core 11 sotto il cofano: modelli, query e scelte per la produzione

Sessione di **40 minuti, Q&A incluso**, rivolta a developer di livello **mid e senior** che utilizzano già Entity Framework Core.

## Abstract

Cosa cambia davvero passando a EF Core 11? In questa sessione esploreremo tre aree concrete: complex types più flessibili, SQL generato più essenziale e nuove possibilità di ricerca full-text e vettoriale. Attraverso demo e confronti vedremo non soltanto come usare le novità, ma quando convengono, quali dipendenze introducono e cosa verificare prima dell'upgrade. Meno release notes, più decisioni da developer.

## Punti toccati

- **Complex types:** differenze rispetto alle owned entities, chiavi e indici su proprietà complesse, supporto con TPT/TPC e JSON.
- **Traduzione LINQ e SQL generato:** eliminazione di join, ordinamenti e cast superflui; nuove traduzioni di `MaxBy` e `MinBy`; la stessa query letterale `Tags.Contains("trekking")` usa `OPENJSON` in EF10 e `JSON_CONTAINS` in EF11.
- **Ricerca con SQL Server:** full-text con ranking, indici gestiti dalle migrations e ricerca vettoriale esatta e approssimata; baseline hybrid RRF e modalità EF11 a query singola con scoring distinto.
- **Cosmos DB in breve:** complex types, transactional batching, bulk execution e cambiamenti nella serializzazione.
- **Produttività e migrations:** rilevamento delle divergenze tra branch, configurazione condivisa di `dotnet ef` e relazioni senza vincolo FK creato dalle migrations.
- **Upgrade consapevole:** compatibilità SQL Server, autenticazione Entra ID con SqlClient 7 e caricamento delle proprietà vettoriali.

## Prerequisiti

- .NET 10 SDK e .NET 11 SDK installati sul sistema.
- Azure SQL Database già provisionato.
- Credenziali di accesso valide per il database.
- Aspire CLI installata sul sistema.

## Avvio della demo

Le due app usano un unico Azure SQL Database già provisionato, con schemi separati `net10` e `net11`. Configurare `ConnectionStrings:demo` nei user secrets del file `src\apphost.cs`, senza salvare credenziali nel repository, poi avviare dalla root:

```powershell
aspire run
```

Il primo avvio applica migrations e seed nei due schemi: usare un database dedicato alla demo. Le istruzioni e le verifiche sono nella [guida](docs/demo-guide.md); il [piano](docs/demo-plan.md) distingue le attività completate da quelle ancora aperte. Gli embedding sono precalcolati, ma la demo live richiede connettività verso Azure SQL.

## Riferimenti

- [Novità di EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew)
- [Breaking changes di EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes)

La documentazione consultata presenta EF Core 11 come ancora in sviluppo e richiede .NET 11. Versioni, API e disponibilità delle funzionalità devono essere ricontrollate prima della sessione; alcune novità dipendono dal provider e dalla versione del database.

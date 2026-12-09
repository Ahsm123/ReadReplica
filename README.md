# ReadReplica

Eksperimentet til synopsen. Det tester, om versionsnumre og tombstones forhindrer, at et slettet blogpost genopstår på en read replica, når events kommer i forkert rækkefølge og flere gange.

## Kør testene

Start Docker, og kør derefter:

```
dotnet test
```

Testene starter selv en Postgres-database i Docker og fjerner den igen bagefter.

## Komponenter

| Fil | Formål |
|---|---|
| `BlogEvent.cs` | Et event fra leaderen. `Leader` er historikken for ét blogpost: v1 create, v2 update, v3 delete. |
| `FairLossLink.cs` | Laver alle 222 rækkefølger, hvor hvert event kommer én eller to gange. |
| `Database.cs` | Interfacet `IReadReplica` og en lille hjælpeklasse til SQL-kald. |
| `NaiveReplica.cs` | Ubetinget upsert og hard delete. Viser problemet. |
| `VersionedReplica.cs` | Versionstjek, men stadig hard delete. Viser, at versionsnumre alene ikke er nok. |
| `TombstoneReplica.cs` | Versionstjek og tombstone i én SQL-sætning. Løsningen. |
| `CheckThenWriteReplica.cs` | Tombstone, men læser og skriver i to trin. Bruges kun til at vise race condition. |

## Tests

| Fil | Hvad den tester |
|---|---|
| `FairLossLinkTests.cs` | At der er præcis 222 forskellige rækkefølger. |
| `ReorderAndDuplicateTests.cs` | Synopsens scenarie og alle 222 rækkefølger mod de tre første replicas. |
| `ConcurrentDeliveryTests.cs` | v2 og v3 behandlet samtidigt, med check-then-write og med den atomiske skrivning. |

## Afgrænsning

Message loss, concurrent writes hos leaderen og oprydning i tombstones er ikke med.

# ReadReplica

Eksperimentet til synopsen. Det tester, om versionsnumre og tombstones forhindrer, at et slettet blogpost genopstår på en read replica, når events kommer i forkert rækkefølge, flere gange eller går tabt.

## Kør testene

Start Docker, og kør derefter:

```
dotnet test
```

Testene starter selv en Postgres-database i Docker og fjerner den igen bagefter.

## Komponenter

| Fil | Formål |
|---|---|
| `BlogEvent.cs` | Et event fra leaderen. `LeaderHistory` er historikken for ét blogpost: v1 create, v2 update, v3 delete. |
| `FairLossLink.cs` | Laver alle 222 rækkefølger, hvor hvert event kommer én eller to gange. |
| `Database.cs` | Interfacet `IReadReplica` og en lille hjælpeklasse til SQL-kald. |
| `NaiveReplica.cs` | Ubetinget upsert og hard delete. Viser problemet. |
| `VersionedHardDeleteReplica.cs` | Versionstjek, men stadig hard delete. Viser, at versionsnumre alene ikke er nok. |
| `TombstoneReplica.cs` | Versionstjek og tombstone i én SQL-sætning. Løsningen. |
| `LeaderState.cs` | Leaderens state: seneste event pr. blogpost, enten med tombstone eller hard delete. |
| `AntiEntropy.cs` | Sammenligner replicaens version med leaderens og henter det, der mangler, med samme upsert. |
| `CheckThenWriteReplica.cs` | Tombstone, men læser og skriver i to trin. Bruges kun til at vise race condition. |

## Tests

| Fil | Hvad den tester |
|---|---|
| `FairLossLinkTests.cs` | At der er præcis 222 forskellige rækkefølger. |
| `ReorderAndDuplicateTests.cs` | Synopsens scenarie, alle 222 rækkefølger mod de tre første replicas (148/148/0 synlige) og v1 tabt. |
| `AntiEntropyTests.cs` | v3 tabt og aldrig gensendt, hentet med anti-entropy, efterfulgt af en sen v2. Med og uden tombstone på leaderen. |
| `ConcurrentDeliveryTests.cs` | v2 og v3 behandlet samtidigt, med check-then-write og med den atomiske skrivning. |

## Afgrænsning

Concurrent writes hos leaderen, oprydning i tombstones og effektiv anti-entropy (fx Merkle trees) er ikke med. Message loss er kun testet for ét tabt event pr. scenarie.

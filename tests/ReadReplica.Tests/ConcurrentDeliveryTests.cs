using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace ReadReplica.Tests
{
    // Replicaen behandler v2 og v3 samtidigt (to consumers). Det er ikke concurrent
    // writes hos leaderen, så vector clocks er ikke relevante her.
    [Collection("postgres")]
    public class ConcurrentDeliveryTests
    {
        private readonly PostgresFixture _postgres;

        public ConcurrentDeliveryTests(PostgresFixture postgres)
        {
            _postgres = postgres;
        }

        // Spiller race condition igennem trin for trin, så den sker hver gang:
        // begge læser, v3 skriver, v2 skriver.
        [Fact]
        public async Task Check_then_write_lets_old_update_overwrite_tombstone()
        {
            var replica = new CheckThenWriteReplica(_postgres.ConnectionString);
            await replica.CreateTable();
            List<BlogEvent> events = Leader.CreateUpdateDelete(Guid.NewGuid());
            BlogEvent v1 = events[0];
            BlogEvent v2 = events[1];
            BlogEvent v3 = events[2];
            await replica.Apply(v1);

            long versionSeenByV3 = await replica.ReadVersion(v3.PostId); // 1
            long versionSeenByV2 = await replica.ReadVersion(v2.PostId); // også 1

            if (v3.Version > versionSeenByV3)
            {
                await replica.Write(v3); // tombstone
            }
            if (v2.Version > versionSeenByV2)
            {
                await replica.Write(v2); // overskriver tombstonen
            }

            Assert.True(await replica.IsVisible(v1.PostId));
        }

        // Ingen trin at styre her, så v2 og v3 køres samtidigt 200 gange.
        // Det er ikke et bevis. Garantien er Postgres' rækkelås under ON CONFLICT.
        [Fact]
        public async Task Atomic_conditional_write_keeps_tombstone()
        {
            IReadReplica replica = await _postgres.CreateReplica(Variant.Tombstone);

            for (int round = 0; round < 200; round++)
            {
                List<BlogEvent> events = Leader.CreateUpdateDelete(Guid.NewGuid());
                BlogEvent v1 = events[0];
                BlogEvent v2 = events[1];
                BlogEvent v3 = events[2];
                await replica.Apply(v1);

                Task deliverV3 = Task.Run(() => replica.Apply(v3));
                Task deliverV2 = Task.Run(() => replica.Apply(v2));
                await Task.WhenAll(deliverV3, deliverV2);

                Assert.False(await replica.IsVisible(v1.PostId), "Post came back in round " + round);
            }
        }
    }
}

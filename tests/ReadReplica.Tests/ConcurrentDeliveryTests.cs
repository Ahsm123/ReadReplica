using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace ReadReplica.Tests
{
    [Collection("postgres")]
    public class ConcurrentDeliveryTests
    {
        private readonly PostgresFixture _postgres;

        public ConcurrentDeliveryTests(PostgresFixture postgres)
        {
            _postgres = postgres;
        }

        [Fact]
        public async Task Check_then_write_lets_old_update_overwrite_tombstone()
        {
            var replica = new CheckThenWriteReplica(_postgres.ConnectionString);
            await replica.CreateTable();
            List<BlogEvent> events = LeaderHistory.CreateUpdateDelete(Guid.NewGuid());
            BlogEvent v1 = events[0];
            BlogEvent v2 = events[1];
            BlogEvent v3 = events[2];
            await replica.Apply(v1);

            long versionSeenByV3 = await replica.ReadVersionOrZero(v3.PostId);
            long versionSeenByV2 = await replica.ReadVersionOrZero(v2.PostId);

            if (v3.Version > versionSeenByV3)
            {
                await replica.WriteWithoutVersionCheck(v3);
            }
            if (v2.Version > versionSeenByV2)
            {
                await replica.WriteWithoutVersionCheck(v2);
            }

            Assert.True(await replica.IsBlogPostVisible(v1.PostId));
        }

        [Fact]
        public async Task Atomic_conditional_write_keeps_tombstone()
        {
            IReadReplica replica = await _postgres.CreateReplica(Variant.Tombstone);

            for (int round = 0; round < 200; round++)
            {
                List<BlogEvent> events = LeaderHistory.CreateUpdateDelete(Guid.NewGuid());
                BlogEvent v1 = events[0];
                BlogEvent v2 = events[1];
                BlogEvent v3 = events[2];
                await replica.Apply(v1);

                Task deliverV3 = Task.Run(() => replica.Apply(v3));
                Task deliverV2 = Task.Run(() => replica.Apply(v2));
                await Task.WhenAll(deliverV3, deliverV2);

                Assert.False(await replica.IsBlogPostVisible(v1.PostId), "Post came back in round " + round);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace ReadReplica.Tests
{
    [Collection("postgres")]
    public class AntiEntropyTests
    {
        private readonly PostgresFixture _postgres;

        public AntiEntropyTests(PostgresFixture postgres)
        {
            _postgres = postgres;
        }

        // v3 bliver tabt og aldrig sendt igen. Anti-entropy henter sletningen,
        // og en sen dublet af v2 kommer bagefter.
        [Theory]
        [InlineData(false, false)] // leaderen gemmer tombstone: forbliver slettet
        [InlineData(true, true)]   // leaderen hard-deleter: v2 genopstår
        public async Task Lost_delete_is_recovered_by_anti_entropy(bool leaderHardDeletes, bool deletedPostReappears)
        {
            var replica = (TombstoneReplica)await _postgres.CreateReplica(Variant.Tombstone);
            var leader = new LeaderState(leaderHardDeletes);
            List<BlogEvent> events = Leader.CreateUpdateDelete(Guid.NewGuid());
            BlogEvent v1 = events[0];
            BlogEvent v2 = events[1];

            foreach (BlogEvent e in events)
            {
                leader.Write(e);
            }

            // Linket leverer v1 og v2, v3 går tabt
            await replica.Apply(v1);
            await replica.Apply(v2);
            Assert.True(await replica.IsVisible(v1.PostId));

            await AntiEntropy.Sync(leader, replica, v1.PostId);
            Assert.False(await replica.IsVisible(v1.PostId));

            // Sen dublet af v2
            await replica.Apply(v2);

            Assert.Equal(deletedPostReappears, await replica.IsVisible(v1.PostId));
        }
    }
}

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

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task Lost_delete_is_recovered_by_anti_entropy(bool leaderHardDeletes, bool deletedPostReappears)
        {
            var replica = (TombstoneReplica)await _postgres.CreateReplica(Variant.Tombstone);
            var leader = new LeaderState(leaderHardDeletes);
            List<BlogEvent> events = LeaderHistory.CreateUpdateDelete(Guid.NewGuid());
            BlogEvent v1 = events[0];
            BlogEvent v2 = events[1];

            foreach (BlogEvent e in events)
            {
                leader.Write(e);
            }

            await replica.Apply(v1);
            await replica.Apply(v2);
            Assert.True(await replica.IsBlogPostVisible(v1.PostId));

            await AntiEntropy.Sync(leader, replica, v1.PostId);
            Assert.False(await replica.IsBlogPostVisible(v1.PostId));

            BlogEvent lateDuplicateOfV2 = v2;
            await replica.Apply(lateDuplicateOfV2);

            Assert.Equal(deletedPostReappears, await replica.IsBlogPostVisible(v1.PostId));
        }
    }
}

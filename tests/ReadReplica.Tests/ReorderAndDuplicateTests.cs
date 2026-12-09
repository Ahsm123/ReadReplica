using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace ReadReplica.Tests
{
    [Collection("postgres")]
    public class ReorderAndDuplicateTests
    {
        private readonly PostgresFixture _postgres;

        // Tallene til Resultater-afsnittet
        private readonly ITestOutputHelper _output;

        public ReorderAndDuplicateTests(PostgresFixture postgres, ITestOutputHelper output)
        {
            _postgres = postgres;
            _output = output;
        }

        // Synopsens scenarie: v1, v3, v2, v3, v2
        [Theory]
        [InlineData(Variant.Naive, true)]
        [InlineData(Variant.VersionedHardDelete, true)]
        [InlineData(Variant.Tombstone, false)]
        public async Task Delete_then_old_update_delivered_twice(Variant variant, bool deletedPostReappears)
        {
            IReadReplica replica = await _postgres.CreateReplica(variant);
            List<BlogEvent> events = Leader.CreateUpdateDelete(Guid.NewGuid());
            BlogEvent v1 = events[0];
            BlogEvent v2 = events[1];
            BlogEvent v3 = events[2];

            await replica.Apply(v1);
            await replica.Apply(v3);
            await replica.Apply(v2);
            await replica.Apply(v3);
            await replica.Apply(v2);

            bool visible = await replica.IsVisible(v1.PostId);
            Assert.Equal(deletedPostReappears, visible);
        }

        // Leaderens state er slettet, så et synligt blogpost efter sidste event er genopstået
        [Theory]
        [InlineData(Variant.Naive)]
        [InlineData(Variant.VersionedHardDelete)]
        [InlineData(Variant.Tombstone)]
        public async Task Every_delivery_order(Variant variant)
        {
            IReadReplica replica = await _postgres.CreateReplica(variant);
            List<BlogEvent> sent = Leader.CreateUpdateDelete(Guid.Empty);
            List<List<BlogEvent>> orders = FairLossLink.AllDeliveryOrders(sent, 2);

            var resurrected = new List<string>();

            foreach (List<BlogEvent> order in orders)
            {
                // Nyt blogpost pr. rækkefølge, så de ikke påvirker hinanden
                Guid postId = Guid.NewGuid();

                foreach (BlogEvent e in order)
                {
                    await replica.Apply(new BlogEvent(postId, e.Version, e.Type, e.Title));
                }

                if (await replica.IsVisible(postId))
                {
                    resurrected.Add(string.Join(" ", order));
                }
            }

            _output.WriteLine(variant + ": " + resurrected.Count + " of " + orders.Count + " delivery orders show the deleted post");
            foreach (string order in resurrected)
            {
                _output.WriteLine("  " + order);
            }

            // De to andre skal fejle, ellers viser testen ikke problemet
            if (variant == Variant.Tombstone)
            {
                Assert.Empty(resurrected);
            }
            else
            {
                Assert.NotEmpty(resurrected);
            }
        }
    }
}

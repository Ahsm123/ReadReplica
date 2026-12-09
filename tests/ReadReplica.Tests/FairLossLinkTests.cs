using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ReadReplica.Tests
{
    // Glemte generatoren rækkefølger, kunne TombstoneReplica bestå uden at være korrekt
    public class FairLossLinkTests
    {
        [Fact]
        public void Builds_every_order_where_each_message_arrives_once_or_twice()
        {
            List<BlogEvent> sent = Leader.CreateUpdateDelete(Guid.NewGuid());

            List<List<BlogEvent>> orders = FairLossLink.AllDeliveryOrders(sent, 2);

            var ordersAsText = new List<string>();
            foreach (List<BlogEvent> order in orders)
            {
                ordersAsText.Add(string.Join(" ", order));
            }

            // Hvert event én gang:     3!            =  6
            // Ét event to gange:       3 * 4!/2!     = 36
            // To events to gange:      3 * 5!/(2!2!) = 90
            // Alle tre to gange:       6!/(2!2!2!)   = 90
            Assert.Equal(6 + 36 + 90 + 90, ordersAsText.Count);
            Assert.Equal(ordersAsText.Count, ordersAsText.Distinct().Count());
            Assert.Contains("v1 v3 v2 v3 v2", ordersAsText);
        }
    }
}

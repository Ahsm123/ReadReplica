using System;
using System.Collections.Generic;

namespace ReadReplica
{
    // Alle rækkefølger, et fair-loss link kan levere events i, når hvert event
    // kommer mellem 1 og maxCopies gange. Med 3 events og maxCopies = 2 er det 222.
    // Alle i stedet for tilfældige, så edge cases er dækket, og resultatet er det samme hver gang.
    //
    // Message loss er ikke med her. Et tabt delete er testet i AntiEntropyTests.
    public static class FairLossLink
    {
        public static List<List<BlogEvent>> AllDeliveryOrders(List<BlogEvent> sent, int maxCopies)
        {
            var result = new List<List<BlogEvent>>();
            int shortest = sent.Count;
            int longest = sent.Count * maxCopies;

            for (int length = shortest; length <= longest; length++)
            {
                // Tæl fra 0 og læs tallet i base 3: hvert ciffer vælger næste event
                // (0 = v1, 1 = v2, 2 = v3)
                int sequenceCount = (int)Math.Pow(sent.Count, length);

                for (int number = 0; number < sequenceCount; number++)
                {
                    var order = new List<BlogEvent>();
                    int rest = number;

                    for (int position = 0; position < length; position++)
                    {
                        int digit = rest % sent.Count;
                        order.Add(sent[digit]);
                        rest = rest / sent.Count;
                    }

                    // Smid fx "v1 v1 v1 v2" væk (v1 tre gange, v3 aldrig)
                    if (EveryMessageArrivesBetween(1, maxCopies, order, sent))
                    {
                        result.Add(order);
                    }
                }
            }

            return result;
        }

        // == sammenligner referencer. Det virker, fordi order er bygget af objekterne fra sent.
        private static bool EveryMessageArrivesBetween(int min, int max, List<BlogEvent> order, List<BlogEvent> sent)
        {
            foreach (BlogEvent message in sent)
            {
                int copies = 0;
                foreach (BlogEvent delivered in order)
                {
                    if (delivered == message)
                    {
                        copies++;
                    }
                }

                if (copies < min || copies > max)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

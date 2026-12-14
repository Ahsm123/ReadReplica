using System;
using System.Collections.Generic;

namespace ReadReplica
{
    public static class FairLossLink
    {
        public static List<List<BlogEvent>> AllDeliveryOrders(List<BlogEvent> sent, int maxCopies)
        {
            var result = new List<List<BlogEvent>>();
            int shortest = sent.Count;
            int longest = sent.Count * maxCopies;

            for (int length = shortest; length <= longest; length++)
            {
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

                    if (EveryMessageArrivesBetween(1, maxCopies, order, sent))
                    {
                        result.Add(order);
                    }
                }
            }

            return result;
        }

        private static bool EveryMessageArrivesBetween(int min, int max, List<BlogEvent> order, List<BlogEvent> sent)
        {
            foreach (BlogEvent message in sent)
            {
                int copies = 0;
                foreach (BlogEvent delivered in order)
                {
                    if (ReferenceEquals(delivered, message))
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

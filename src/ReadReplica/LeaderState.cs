using System;
using System.Collections.Generic;

namespace ReadReplica
{
    // Leaderens nuværende state: seneste event pr. blogpost.
    // Med hardDelete = false gemmer leaderen en tombstone (seneste event er Deleted).
    public class LeaderState
    {
        private readonly bool _hardDelete;

        public Dictionary<Guid, BlogEvent> Latest { get; } = new Dictionary<Guid, BlogEvent>();

        public LeaderState(bool hardDelete)
        {
            _hardDelete = hardDelete;
        }

        public void Write(BlogEvent e)
        {
            if (e.Type == EventType.Deleted && _hardDelete)
            {
                Latest.Remove(e.PostId);
            }
            else
            {
                Latest[e.PostId] = e;
            }
        }
    }
}

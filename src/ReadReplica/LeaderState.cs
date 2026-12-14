using System;
using System.Collections.Generic;

namespace ReadReplica
{
    public class LeaderState
    {
        private readonly bool _hardDelete;

        public Dictionary<Guid, BlogEvent> LatestEventByPostId { get; } = new Dictionary<Guid, BlogEvent>();

        public LeaderState(bool hardDelete)
        {
            _hardDelete = hardDelete;
        }

        public void Write(BlogEvent e)
        {
            if (e.Type == EventType.Deleted && _hardDelete)
            {
                LatestEventByPostId.Remove(e.PostId);
            }
            else
            {
                LatestEventByPostId[e.PostId] = e;
            }
        }
    }
}

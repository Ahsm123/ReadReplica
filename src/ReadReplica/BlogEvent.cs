using System;
using System.Collections.Generic;

namespace ReadReplica
{
    public enum EventType
    {
        Created,
        Updated,
        Deleted
    }

    public class BlogEvent
    {
        public Guid PostId { get; set; }

        // Logisk ur pr. blogpost. Leaderen serialiserer alle writes,
        // så en senere ændring altid har et højere nummer.
        public long Version { get; set; }

        public EventType Type { get; set; }

        public string Title { get; set; }

        public BlogEvent(Guid postId, long version, EventType type, string title)
        {
            PostId = postId;
            Version = version;
            Type = type;
            Title = title;
        }

        public override string ToString()
        {
            return "v" + Version;
        }
    }

    public static class LeaderHistory
    {
        public static List<BlogEvent> CreateUpdateDelete(Guid postId)
        {
            var events = new List<BlogEvent>();
            events.Add(new BlogEvent(postId, 1, EventType.Created, "Hello"));
            events.Add(new BlogEvent(postId, 2, EventType.Updated, "Hello, edited"));
            events.Add(new BlogEvent(postId, 3, EventType.Deleted, null));
            return events;
        }
    }
}

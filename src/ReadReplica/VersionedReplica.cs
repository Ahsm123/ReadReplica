using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    // Versionstjek, men stadig hard delete. Når rækken er slettet, er version 3
    // glemt, så et sent v2 bliver indsat igen.
    public class VersionedReplica : IReadReplica
    {
        private readonly string _connectionString;

        public VersionedReplica(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task CreateTable()
        {
            string sql = @"
                CREATE TABLE IF NOT EXISTS versioned_posts (
                    id      uuid PRIMARY KEY,
                    title   text,
                    version bigint NOT NULL
                )";

            await Database.Execute(_connectionString, sql, null);
        }

        public async Task Apply(BlogEvent e)
        {
            string sql;

            if (e.Type == EventType.Deleted)
            {
                sql = "DELETE FROM versioned_posts WHERE id = @id AND version < @version";
            }
            else
            {
                // Overskriver kun en ældre række. Findes rækken ikke,
                // bliver eventet altid indsat. Det er hullet.
                sql = @"
                    INSERT INTO versioned_posts (id, title, version)
                    VALUES (@id, @title, @version)
                    ON CONFLICT (id) DO UPDATE
                        SET title = excluded.title,
                            version = excluded.version
                        WHERE versioned_posts.version < excluded.version";
            }

            await Database.Execute(_connectionString, sql, e);
        }

        public async Task<bool> IsVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM versioned_posts WHERE id = @id)";

            object result = await Database.QuerySingleValue(_connectionString, sql, postId);
            return (bool)result;
        }
    }
}

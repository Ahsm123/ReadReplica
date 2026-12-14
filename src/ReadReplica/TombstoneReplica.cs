using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    // Tjek og write er et statement, og Postgres låser rækken imens.
    public class TombstoneReplica : IReadReplica
    {
        private readonly string _connectionString;

        public TombstoneReplica(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task CreateTable()
        {
            string sql = @"
                CREATE TABLE IF NOT EXISTS tombstone_posts (
                    id      uuid PRIMARY KEY,
                    title   text,
                    version bigint  NOT NULL,
                    deleted boolean NOT NULL
                )";

            await Database.Execute(_connectionString, sql);
        }

        // excluded er det nye event, som Postgres kalder den række, der ikke kunne indsættes
        public async Task Apply(BlogEvent e)
        {
            string sql = @"
                INSERT INTO tombstone_posts AS current (id, title, version, deleted)
                VALUES (@id, @title, @version, @deleted)
                ON CONFLICT (id) DO UPDATE
                    SET title = excluded.title,
                        version = excluded.version,
                        deleted = excluded.deleted
                    WHERE current.version < excluded.version";

            await Database.ExecuteForEvent(_connectionString, sql, e);
        }

        public async Task<bool> IsBlogPostVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM tombstone_posts WHERE id = @id AND NOT deleted)";

            object result = await Database.QuerySingleValueOrNull(_connectionString, sql, postId);
            return (bool)result;
        }

        public async Task<long?> GetVersion(Guid postId)
        {
            string sql = "SELECT version FROM tombstone_posts WHERE id = @id";

            object result = await Database.QuerySingleValueOrNull(_connectionString, sql, postId);
            return result == null ? (long?)null : (long)result;
        }

        public async Task HardDelete(Guid postId)
        {
            string sql = "DELETE FROM tombstone_posts WHERE id = @id";

            await Database.ExecuteForId(_connectionString, sql, postId);
        }
    }
}

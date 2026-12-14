using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    public class CheckThenWriteReplica : IReadReplica
    {
        private readonly string _connectionString;

        public CheckThenWriteReplica(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task CreateTable()
        {
            string sql = @"
                CREATE TABLE IF NOT EXISTS check_then_write_posts (
                    id      uuid PRIMARY KEY,
                    title   text,
                    version bigint  NOT NULL,
                    deleted boolean NOT NULL
                )";

            await Database.Execute(_connectionString, sql);
        }

        // Mellem read og write kan et andet event nå at læse samme version
        public async Task Apply(BlogEvent e)
        {
            long currentVersion = await ReadVersionOrZero(e.PostId);

            if (e.Version > currentVersion)
            {
                await WriteWithoutVersionCheck(e);
            }
        }

        public async Task<long> ReadVersionOrZero(Guid postId)
        {
            string sql = "SELECT version FROM check_then_write_posts WHERE id = @id";

            object result = await Database.QuerySingleValueOrNull(_connectionString, sql, postId);
            if (result == null)
            {
                return 0;
            }
            return (long)result;
        }

        public async Task WriteWithoutVersionCheck(BlogEvent e)
        {
            string sql = @"
                INSERT INTO check_then_write_posts (id, title, version, deleted)
                VALUES (@id, @title, @version, @deleted)
                ON CONFLICT (id) DO UPDATE
                    SET title = excluded.title,
                        version = excluded.version,
                        deleted = excluded.deleted";

            await Database.ExecuteForEvent(_connectionString, sql, e);
        }

        public async Task<bool> IsBlogPostVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM check_then_write_posts WHERE id = @id AND NOT deleted)";

            object result = await Database.QuerySingleValueOrNull(_connectionString, sql, postId);
            return (bool)result;
        }
    }
}

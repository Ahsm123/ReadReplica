using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    // Tombstone, men med tjek og skrivning i to trin. Behandles v2 og v3 samtidigt,
    // kan begge læse version 1, før nogen skriver, og så overskriver v2 tombstonen.
    //
    // Findes kun for at vise race condition. ReadVersion og Write er public,
    // så testen kan styre rækkefølgen.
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

            await Database.Execute(_connectionString, sql, null);
        }

        // Mellem læs og skriv kan et andet event nå at læse samme version
        public async Task Apply(BlogEvent e)
        {
            long currentVersion = await ReadVersion(e.PostId);

            if (e.Version > currentVersion)
            {
                await Write(e);
            }
        }

        // 0, hvis blogpostet ikke findes endnu
        public async Task<long> ReadVersion(Guid postId)
        {
            string sql = "SELECT version FROM check_then_write_posts WHERE id = @id";

            object result = await Database.QuerySingleValue(_connectionString, sql, postId);
            if (result == null)
            {
                return 0;
            }
            return (long)result;
        }

        // Intet versionstjek
        public async Task Write(BlogEvent e)
        {
            string sql = @"
                INSERT INTO check_then_write_posts (id, title, version, deleted)
                VALUES (@id, @title, @version, @deleted)
                ON CONFLICT (id) DO UPDATE
                    SET title = excluded.title,
                        version = excluded.version,
                        deleted = excluded.deleted";

            await Database.Execute(_connectionString, sql, e);
        }

        public async Task<bool> IsVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM check_then_write_posts WHERE id = @id AND NOT deleted)";

            object result = await Database.QuerySingleValue(_connectionString, sql, postId);
            return (bool)result;
        }
    }
}

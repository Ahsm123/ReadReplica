using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    // Løsningen. Delete efterlader en tombstone (deleted = true og versionen),
    // så ældre events bliver afvist. Last-writer-wins på versionsnummeret.
    //
    // Tjek og skrivning er én sætning, og Postgres låser rækken imens.
    // Se CheckThenWriteReplica for, hvad der sker uden.
    //
    // Tombstones bliver aldrig ryddet op her.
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

            await Database.Execute(_connectionString, sql, null);
        }

        // Samme SQL for alle tre events. Ved delete er @deleted true og @title null.
        // current er rækken, replicaen har nu. excluded er det nye event fra VALUES.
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

            await Database.Execute(_connectionString, sql, e);
        }

        public async Task<bool> IsVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM tombstone_posts WHERE id = @id AND NOT deleted)";

            object result = await Database.QuerySingleValue(_connectionString, sql, postId);
            return (bool)result;
        }

        // Til anti-entropy. null hvis replicaen ikke kender blogpostet.
        public async Task<long?> GetVersion(Guid postId)
        {
            string sql = "SELECT version FROM tombstone_posts WHERE id = @id";

            object result = await Database.QuerySingleValue(_connectionString, sql, postId);
            return result == null ? (long?)null : (long)result;
        }

        // Kun til kontrasten i AntiEntropy: leaderen har ingen række,
        // så replicaen kan kun fjerne sin egen.
        public async Task HardDelete(Guid postId)
        {
            string sql = "DELETE FROM tombstone_posts WHERE id = @id";

            await Database.ExecuteForId(_connectionString, sql, postId);
        }
    }
}

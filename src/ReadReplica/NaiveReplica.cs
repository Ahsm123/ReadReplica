using System;
using System.Threading.Tasks;

namespace ReadReplica
{
    // Ubetinget upsert og hard delete. Idempotent, men et v2 efter v3
    // indsætter blogpostet igen.
    public class NaiveReplica : IReadReplica
    {
        private readonly string _connectionString;

        public NaiveReplica(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task CreateTable()
        {
            string sql = @"
                CREATE TABLE IF NOT EXISTS naive_posts (
                    id    uuid PRIMARY KEY,
                    title text
                )";

            await Database.Execute(_connectionString, sql, null);
        }

        public async Task Apply(BlogEvent e)
        {
            string sql;

            if (e.Type == EventType.Deleted)
            {
                // Med rækken forsvinder også viden om, at blogpostet er slettet
                sql = "DELETE FROM naive_posts WHERE id = @id";
            }
            else
            {
                // Upsert: findes id'et, opdateres rækken.
                // excluded er den række, vi prøvede at indsætte.
                sql = @"
                    INSERT INTO naive_posts (id, title)
                    VALUES (@id, @title)
                    ON CONFLICT (id) DO UPDATE
                        SET title = excluded.title";
            }

            await Database.Execute(_connectionString, sql, e);
        }

        public async Task<bool> IsVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM naive_posts WHERE id = @id)";

            object result = await Database.QuerySingleValue(_connectionString, sql, postId);
            return (bool)result;
        }
    }
}

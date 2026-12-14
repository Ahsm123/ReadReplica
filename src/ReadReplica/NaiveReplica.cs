using System;
using System.Threading.Tasks;

namespace ReadReplica
{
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

            await Database.Execute(_connectionString, sql);
        }

        public async Task Apply(BlogEvent e)
        {
            string sql;

            if (e.Type == EventType.Deleted)
            {
                sql = "DELETE FROM naive_posts WHERE id = @id";
            }
            else
            {
                sql = @"
                    INSERT INTO naive_posts (id, title)
                    VALUES (@id, @title)
                    ON CONFLICT (id) DO UPDATE
                        SET title = excluded.title";
            }

            await Database.ExecuteForEvent(_connectionString, sql, e);
        }

        public async Task<bool> IsBlogPostVisible(Guid postId)
        {
            string sql = "SELECT EXISTS (SELECT 1 FROM naive_posts WHERE id = @id)";

            object result = await Database.QuerySingleValueOrNull(_connectionString, sql, postId);
            return (bool)result;
        }
    }
}

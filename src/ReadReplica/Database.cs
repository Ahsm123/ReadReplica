using System;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace ReadReplica
{
    public interface IReadReplica
    {
        Task CreateTable();

        Task Apply(BlogEvent e);

        Task<bool> IsBlogPostVisible(Guid postId);
    }

    public static class Database
    {
        public static async Task Execute(string connectionString, string sql)
        {
            using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(sql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        public static async Task ExecuteForEvent(string connectionString, string sql, BlogEvent e)
        {
            using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("id", e.PostId);
                    command.Parameters.AddWithValue("version", e.Version);
                    command.Parameters.AddWithValue("title", NpgsqlDbType.Text, (object)e.Title ?? DBNull.Value);
                    command.Parameters.AddWithValue("deleted", e.Type == EventType.Deleted);

                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        public static async Task ExecuteForId(string connectionString, string sql, Guid postId)
        {
            using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("id", postId);
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        public static async Task<object> QuerySingleValueOrNull(string connectionString, string sql, Guid postId)
        {
            using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("id", postId);
                    return await command.ExecuteScalarAsync();
                }
            }
        }
    }
}

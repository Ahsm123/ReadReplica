using System;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace ReadReplica
{
    // Fælles interface, så testene kan køre de samme events mod alle varianter
    public interface IReadReplica
    {
        Task CreateTable();

        Task Apply(BlogEvent e);

        // Kan en bruger se blogpostet på replicaen?
        Task<bool> IsVisible(Guid postId);
    }

    // Klassisk ADO.NET: én forbindelse pr. kald
    public static class Database
    {
        // Eventets felter er tilgængelige i SQL'en som @id, @version, @title og @deleted
        public static async Task Execute(string connectionString, string sql, BlogEvent e)
        {
            using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // null fra CreateTable
                    if (e != null)
                    {
                        command.Parameters.AddWithValue("id", e.PostId);
                        command.Parameters.AddWithValue("version", e.Version);
                        // Postgres kender ikke C#'s null
                        command.Parameters.AddWithValue("title", NpgsqlDbType.Text, (object)e.Title ?? DBNull.Value);
                        command.Parameters.AddWithValue("deleted", e.Type == EventType.Deleted);
                    }

                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        // Til SQL, der kun skal bruge @id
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

        // Returnerer null, hvis der ingen række er
        public static async Task<object> QuerySingleValue(string connectionString, string sql, Guid postId)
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

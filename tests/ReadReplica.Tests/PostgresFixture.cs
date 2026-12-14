using System;
using System.Threading.Tasks;
using Testcontainers.PostgreSql;
using Xunit;

namespace ReadReplica.Tests
{
    public enum Variant
    {
        Naive,
        VersionedHardDelete,
        Tombstone
    }
    
    public class PostgresFixture : IAsyncLifetime
    {
        private PostgreSqlContainer _container;

        public string ConnectionString { get; private set; }

        public async Task InitializeAsync()
        {
            _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }

        public async Task DisposeAsync()
        {
            await _container.DisposeAsync();
        }

        public async Task<IReadReplica> CreateReplica(Variant variant)
        {
            IReadReplica replica;

            if (variant == Variant.Naive)
            {
                replica = new NaiveReplica(ConnectionString);
            }
            else if (variant == Variant.VersionedHardDelete)
            {
                replica = new VersionedHardDeleteReplica(ConnectionString);
            }
            else
            {
                replica = new TombstoneReplica(ConnectionString);
            }

            await replica.CreateTable();
            return replica;
        }
    }
    
    [CollectionDefinition("postgres")]
    public class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
    }
}

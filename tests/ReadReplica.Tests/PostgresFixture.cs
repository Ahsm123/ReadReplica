using System;
using System.Threading.Tasks;
using Testcontainers.PostgreSql;
using Xunit;

namespace ReadReplica.Tests
{
    // CheckThenWriteReplica er ikke med, den bruges kun i ConcurrentDeliveryTests
    public enum Variant
    {
        Naive,
        VersionedHardDelete,
        Tombstone
    }

    // Én Postgres-container til alle tests. Hver test bruger nye post-id'er,
    // så testene ikke deler data.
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
                replica = new VersionedReplica(ConnectionString);
            }
            else
            {
                replica = new TombstoneReplica(ConnectionString);
            }

            await replica.CreateTable();
            return replica;
        }
    }

    // Deler fixturen på tværs af testklasser, ellers starter xUnit en container pr. klasse
    [CollectionDefinition("postgres")]
    public class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
    }
}

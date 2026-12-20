using Dapper;
using komikaan.Common.Enums;
using komikaan.Common.Models;
using komikaan.Common.Enums;
using Npgsql;
using System.Data;

namespace komikaan.FileDetector.Contexts
{
    public class GTFSContext
    {
        private readonly NpgsqlDataSource _dataSource;
        private readonly ILogger<GTFSContext> _logger;

        public GTFSContext(IConfiguration configuration, ILogger<GTFSContext> logger)
        {
            Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

            _logger = logger;
            // Get the connection string from configuration
            var connectionString = configuration.GetConnectionString("gtfs");

            // Build the NpgsqlDataSource
            var builder = new NpgsqlDataSourceBuilder(connectionString);

            SqlMapper.AddTypeHandler(new IntEnumHandler<RetrievalType>());
            SqlMapper.AddTypeHandler(new IntEnumHandler<SupplierType>());
            SqlMapper.AddTypeHandler(new TextEnumHandler<ImportStatus>());

            // Build the NpgsqlDataSource
            _dataSource = builder.Build();
        }

        private async Task TransitionAsync(DatabaseSupplierConfiguration config, string evt, string? activity = null, string? reason = null, Guid? importId = null, DateTimeOffset? upstreamModifiedAt = null, string? etag = null)
        {
            using var dbConnection = _dataSource.CreateConnection();

            await dbConnection.ExecuteAsync(
             @"CALL public.import_transition(
                    p_name => @p_name,
                    p_event => @p_event,
                    p_activity => @p_activity,
                    p_reason => @p_reason,
                    p_import_id => @p_import_id,
                    p_upstream_modified_at => @p_upstream_modified_at,
                    p_etag => @p_etag)",
                new
                {
                    p_name = config.Name,
                    p_event = evt,
                    p_activity = activity,
                    p_reason = reason,
                    p_import_id = importId,
                    p_upstream_modified_at = upstreamModifiedAt,
                    p_etag = etag
                },
                 commandType: CommandType.Text
             );
        }

        /// <summary>
        /// Records a completed poll: when it happened, the upstream Last-Modified and the ETag.
        /// Passing them here is what keeps upstream_modified_at current for suppliers that only
        /// send Last-Modified, instead of comparing against a column frozen in 1970.
        /// </summary>
        public Task MarkPolledAsync(DatabaseSupplierConfiguration config, DateTimeOffset? upstreamModifiedAt, string? etag)
            => TransitionAsync(config, "polled", upstreamModifiedAt: upstreamModifiedAt, etag: etag);

        public Task MarkPollFailedAsync(DatabaseSupplierConfiguration config, string reason)
            => TransitionAsync(config, "poll_failed", reason: reason);

        public Task MarkQueuedAsync(DatabaseSupplierConfiguration config, Guid importId, string? etag)
            => TransitionAsync(config, "queued", importId: importId, etag: etag);

        internal async Task<IEnumerable<DatabaseSupplierConfiguration>> GetAllSuppliersAsync()
        {
            using var dbConnection = _dataSource.CreateConnection();

            return await dbConnection.QueryAsync<DatabaseSupplierConfiguration>(@"SELECT * FROM public.filedetector_get_all_suppliers()");
        }
    }
}

/// <summary>
/// Maps a text column to an enum ignoring case. Dapper's built-in handling expects the stored text
/// to match a member name exactly, and the schema stores the lifecycle lower-case
/// (<c>queued</c>).
/// </summary>
public class TextEnumHandler<T> : SqlMapper.TypeHandler<T> where T : struct, Enum
{
    public override void SetValue(IDbDataParameter parameter, T value)
        => parameter.Value = value.ToString().ToLowerInvariant();

    public override T Parse(object value)
    {
        return value switch
        {
            T typed => typed,
            string text => Enum.TryParse<T>(text, ignoreCase: true, out var parsed)
                ? parsed
                : throw new DataException($"'{text}' is not a valid {typeof(T).Name}"),
            _ => throw new DataException($"Cannot convert {value?.GetType().Name ?? "null"} to {typeof(T).Name}")
        };
    }
}

public class IntEnumHandler<T> : SqlMapper.TypeHandler<T> where T : struct, Enum
{
    public override void SetValue(IDbDataParameter parameter, T value)
        => parameter.Value = Convert.ToInt32(value);

    public override T Parse(object value)
    {
        if (value is int intValue)
            return (T)Enum.ToObject(typeof(T), intValue);

        // handle nullable DB values if needed
        if (value is long longValue)
            return (T)Enum.ToObject(typeof(T), (int)longValue);

        throw new DataException($"Cannot convert {value} to enum {typeof(T)}");
    }
}
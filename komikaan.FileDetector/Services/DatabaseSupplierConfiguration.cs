using komikaan.Common.Enums;
using komikaan.Common.Enums;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

public class DatabaseSupplierConfiguration
{
    [Key]
    public string Name { get; set; } = null!;

    public RetrievalType RetrievalType { get; set; }

    public SupplierType DataType { get; set; }

    public TimeSpan PollingRate { get; set; }

    public string Url { get; set; } = null!;

    /// <summary>
    /// Upstream Last-Modified, recorded on every poll. Null means the supplier never sent one;
    /// the old <c>last_updated</c> column kept a 1970 default for those, which made every
    /// Last-Modified supplier look new forever.
    /// </summary>
    public DateTimeOffset? UpstreamModifiedAt { get; set; }

    /// <summary>
    /// Lifecycle. Queued or running means an import is in flight; the old download_pending
    /// boolean meant the same thing but nothing cleared it after a failed import.
    /// </summary>
    public ImportStatus ImportStatus { get; set; } = ImportStatus.Idle;

    public Guid? ActiveImportId { get; set; }

    /// <summary>When the current request was queued. This, not the last poll time, is the age of a pending import.</summary>
    public DateTimeOffset? ImportRequestedAt { get; set; }

    public DateTimeOffset? ImportStartedAt { get; set; }

    public DateTimeOffset? LastPolledAt { get; set; }

    public DateTimeOffset? LastPollFailedAt { get; set; }

    public string? LastPollError { get; set; }

    public DateTimeOffset? LastSuccessAt { get; set; }

    public DateTimeOffset? LastFailureAt { get; set; }

    public string? LastFailureReason { get; set; }

    // ---- legacy columns, still selected so an older API/UI keeps working ----------
    public DateTimeOffset LastUpdated { get; set; }

    public bool DownloadPending { get; set; } = false;


    public Guid LatestSuccesfullImportId { get; set; } = Guid.Empty;

    public DateTimeOffset? LastAttempt { get; set; }

    public string? ETag { get; set; }

    public DateTimeOffset? LastCheck { get; set; }

    public DateTimeOffset? LastCheckFailure { get; set; }

    public string State { get; set; } = "unknown";

    public DateTimeOffset? LastImportStart { get; set; }

    public DateTimeOffset? LastImportSuccess { get; set; }

    public DateTimeOffset? LastImportFailure { get; set; }

    public TimeSpan LastDuration { get; set; } = TimeSpan.Zero;

    public Guid QueuedImportId { get; set; } = Guid.Empty;
    public TimeSpan? DelayImportBy { get; set; }
    public string? HeaderKey { get; set; }
    public string? HeaderValue { get; set; }

    internal DatabaseSupplierConfiguration ForPoll(DateTime utcNow)
    {
        const string placeholder = "CUR_YEAR";
        if (Url is null || !Url.Contains(placeholder, StringComparison.Ordinal))
            return this;

        // Poll and queue the same URL without replacing the template for future polls.
        var poll = (DatabaseSupplierConfiguration)MemberwiseClone();
        poll.Url = Url.Replace(placeholder, utcNow.ToString("yyyy", CultureInfo.InvariantCulture), StringComparison.Ordinal);
        return poll;
    }
}
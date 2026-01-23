using System;

namespace Copyfy.Models;

public class SyncMetadata
{
    public string Id { get; set; } = "sync-metadata-singleton";
    public string DeviceId { get; set; } = string.Empty;
    public long? LastSyncAt { get; set; }
}

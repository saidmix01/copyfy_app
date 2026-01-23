using System;
using LiteDB;
using Copyfy.Models;
using Copyfy.Services;

namespace Copyfy.Repositories;

public class SyncMetadataRepository
{
    private readonly ILiteCollection<SyncMetadata> _collection;
    private readonly DatabaseService _dbService;
    private const string MetadataId = "sync-metadata-singleton";

    public SyncMetadataRepository(DatabaseService dbService)
    {
        _dbService = dbService;
        _collection = dbService.Database.GetCollection<SyncMetadata>("sync_metadata");
    }

    public SyncMetadata GetMetadata()
    {
        var metadata = _collection.FindById(MetadataId);
        if (metadata == null)
        {
            var settingsRepo = new SettingsRepository(_dbService);
            var settings = settingsRepo.GetSettings();
            
            metadata = new SyncMetadata
            {
                Id = MetadataId,
                DeviceId = settings.DeviceId,
                LastSyncAt = null
            };
            _collection.Insert(metadata);
        }
        return metadata;
    }

    public bool UpdateMetadata(SyncMetadata metadata)
    {
        metadata.Id = MetadataId;
        return _collection.Upsert(metadata);
    }
}

using System;
using LiteDB;

namespace Copyfy.Services;

/// <summary>
/// Servicio de base de datos LiteDB.
/// Usa rutas multiplataforma a través de PathService.
/// </summary>
public class DatabaseService : IDisposable
{
    private readonly LiteDatabase _database;
    private bool _disposed = false;

    public DatabaseService()
    {
        var dbPath = PathService.GetDatabasePath();
        var connectionString = $"Filename={dbPath};Connection=shared";
        _database = new LiteDatabase(connectionString);
        
        // Configurar mapeo: Id es string (UUID)
        BsonMapper.Global.Entity<Models.ClipboardItem>()
            .Id(x => x.Id, false);
        BsonMapper.Global.Entity<Models.AppSettings>()
            .Id(x => x.Id, false);
        BsonMapper.Global.Entity<Models.SyncMetadata>()
            .Id(x => x.Id, false);
    }

    public LiteDatabase Database => _database;

    public void Dispose()
    {
        if (!_disposed)
        {
            _database?.Dispose();
            _disposed = true;
        }
    }
}

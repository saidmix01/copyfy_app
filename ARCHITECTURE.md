# Arquitectura de Copyfy++

## Resumen Ejecutivo

Copyfy++ es una aplicación multiplataforma (Windows, macOS, Linux) de gestión de portapapeles con arquitectura offline-first, diseñada para futura sincronización con backend.

## Principios de Diseño

1. **Offline-First**: La aplicación funciona completamente offline. La sincronización será una capa adicional.
2. **Single Source of Truth**: Una única base de datos local es la fuente de verdad.
3. **Multiplataforma**: Rutas y almacenamiento independientes del sistema operativo.
4. **Deduplicación**: Evita duplicados mediante hash SHA256.
5. **Separación de Responsabilidades**: UI, lógica de negocio y persistencia claramente separadas.

## Capas de la Arquitectura

### 1. Capa de Modelos (`Models/`)

#### `ClipboardItem`
Modelo principal para items del portapapeles.

**Campos:**
- `Id`: string (UUID) - Clave primaria
- `Type`: "text" | "image"
- `TextContent`: string? - Contenido de texto (null si es imagen)
- `ImageBase64`: string? - Imagen en Base64 (siempre presente para imágenes)
- `ImagePath`: string? - Ruta relativa al archivo en disco (images/{uuid}.png)
- `Favorite`: bool - Si es favorito
- `MimeType`: string? - Tipo MIME
- `SizeBytes`: long? - Tamaño en bytes
- `Hash`: string - SHA256(type + content) para deduplicación
- `SourceApp`: string? - Aplicación origen
- `CreatedAt`: long - Timestamp Unix (segundos)
- `UpdatedAt`: long - Timestamp Unix (segundos)
- `DeviceId`: string? - Para sincronización futura
- `Version`: int - Para sincronización futura
- `IsDeleted`: bool - Soft delete

**Diseño para Sincronización:**
- Timestamps en formato Unix (compatible con backend)
- Versionado para resolución de conflictos
- Soft delete para sincronización diferida

### 2. Capa de Servicios (`Services/`)

#### `PathService`
Servicio estático multiplataforma para rutas.

**Métodos:**
- `GetUserDataPath()`: Retorna `ApplicationData/Copyfy` (equivalente a `app.getPath('userData')`)
- `GetImagesDirectory()`: Retorna `ApplicationData/Copyfy/images`
- `GetImageFilePath(uuid, extension)`: Ruta completa de archivo de imagen
- `GetImageRelativePath(uuid, extension)`: Ruta relativa para BD (images/{uuid}.png)
- `GetDatabasePath()`: Ruta de la base de datos

**Multiplataforma:**
- Windows: `%APPDATA%\Copyfy`
- macOS: `~/Library/Application Support/Copyfy`
- Linux: `~/.config/Copyfy`

#### `ImageService`
Manejo de imágenes: guarda en disco y mantiene Base64 en BD.

**Métodos:**
- `SaveImageToDisk(uuid, base64, mimeType)`: Guarda imagen en disco y retorna ruta relativa
- `GetImageBytes(item)`: Recupera imagen desde disco o reconstruye desde Base64
- `DeleteImageFile(imagePath)`: Elimina archivo de imagen

**Estrategia:**
1. Imagen se guarda como archivo físico en `images/{uuid}.png`
2. Base64 se almacena en BD para reconstrucción si se pierde el archivo
3. Si el archivo no existe, se reconstruye automáticamente desde Base64

#### `HashService`
Cálculo de hashes SHA256 para deduplicación.

**Método:**
- `CalculateHash(type, content)`: Retorna hash SHA256 de `type:content`

#### `DatabaseService`
Inicialización y gestión de LiteDB.

**Características:**
- Ruta multiplataforma a través de `PathService`
- Configuración de mapeo para IDs string
- Conexión compartida para acceso concurrente

### 3. Capa de Repositorios (`Repositories/`)

#### `ClipboardRepository`
Gestión de items del portapapeles con deduplicación automática.

**Métodos:**
- `GetAll()`: Todos los items no eliminados
- `GetTextItems()`: Solo items de texto
- `GetImageItems()`: Solo items de imagen
- `GetFavorites()`: Todos los favoritos (texto e imágenes)
- `GetById(id)`: Item por ID
- `GetByHash(hash)`: Item por hash (para deduplicación)
- `AddOrUpdateAsync(item)`: Agrega o actualiza con deduplicación
- `Update(item)`: Actualiza item existente
- `ToggleFavorite(id)`: Alterna favorito
- `SoftDelete(id)`: Eliminación lógica
- `HardDelete(id)`: Eliminación física

**Deduplicación:**
1. Calcula hash SHA256 de `type:content`
2. Si el hash existe, actualiza `updated_at` del existente
3. Si no existe, crea nuevo registro
4. Evita duplicados automáticamente

**Índices:**
- `Hash` (para deduplicación rápida)
- `Type` (para filtrado por tipo)
- `Favorite` (para tab de favoritos)
- `UpdatedAt` (para ordenamiento)
- `IsDeleted` (para filtrado)

### 4. Capa de ViewModels (`ViewModels/`)

#### `MainWindowViewModel`
ViewModel principal con soporte para tabs.

**Propiedades:**
- `Items`: ObservableCollection de items visibles
- `SearchText`: Texto de búsqueda
- `CurrentFilter`: Filtro activo (Text, Image, Favorites)

**Métodos:**
- `SetFilter(filterType)`: Cambia el filtro y recarga datos
- `AddTextItemAsync(text, mimeType)`: Agrega item de texto
- `AddImageItemAsync(base64, mimeType)`: Agrega item de imagen
- `ToggleFavorite(id)`: Alterna favorito
- `DeleteItem(id)`: Elimina item

**Tabs:**
- **Tab Texto**: Muestra solo `type = "text"`
- **Tab Imágenes**: Muestra solo `type = "image"`
- **Tab Favoritos**: Muestra items con `favorite = true`

**Reactividad:**
- Operaciones asíncronas con `Task.Run`
- Actualización de UI con `Dispatcher.UIThread.Post`
- No bloquea el hilo UI

#### `ClipboardItemViewModel`
ViewModel para items en la UI.

**Propiedades:**
- `Id`, `Type`, `Content`, `ImageBase64`, `ImagePath`
- `IsFavorite`, `MimeType`, `SizeBytes`

### 5. Capa de UI (`Views/`, `MainWindow.axaml`)

#### Integración de Tabs
El `FilterPanel` ya existe con tabs:
- Texto
- Imágenes
- Favoritos
- Docs (no implementado aún)

**Conexión:**
- `MainWindow.axaml.cs` conecta `FilterChanged` con `ViewModel.SetFilter()`
- ViewModel recarga datos según filtro activo

## Flujo de Datos

### Guardado de Texto
1. Usuario copia texto → `AddTextItemAsync(text)`
2. Se crea `ClipboardItem` con `type = "text"`
3. Se calcula hash SHA256
4. `ClipboardRepository.AddOrUpdateAsync()` verifica duplicados
5. Si no existe, se inserta; si existe, se actualiza `updated_at`
6. UI se actualiza en hilo principal

### Guardado de Imagen
1. Usuario copia imagen → `AddImageItemAsync(base64, mimeType)`
2. Se crea `ClipboardItem` con `type = "image"`
3. Se calcula hash SHA256
4. `ImageService.SaveImageToDisk()` guarda archivo físico
5. Se almacena Base64 y ruta relativa en BD
6. `ClipboardRepository.AddOrUpdateAsync()` con deduplicación
7. UI se actualiza en hilo principal

### Cambio de Tab
1. Usuario hace clic en tab → `FilterPanel` emite `FilterChanged`
2. `MainWindow` llama a `ViewModel.SetFilter()`
3. ViewModel recarga datos con método apropiado:
   - `GetTextItems()` para tab Texto
   - `GetImageItems()` para tab Imágenes
   - `GetFavorites()` para tab Favoritos
4. UI se actualiza con nueva colección

## Base de Datos

### LiteDB
Base de datos embebida, sin servidor, multiplataforma.

**Ubicación:**
- `ApplicationData/Copyfy/copyfy.db`

**Colecciones:**
- `clipboard_items`: Items del portapapeles
- `app_settings`: Configuración (singleton)
- `sync_metadata`: Metadatos de sincronización (singleton)

**Ventajas:**
- Sin dependencias externas
- Archivo único portable
- Transacciones ACID
- Índices para rendimiento

## Preparación para Sincronización

### Modelo de Datos
- Timestamps en formato Unix (compatible con APIs REST)
- Versionado para resolución de conflictos
- Soft delete para sincronización diferida
- DeviceId para multi-dispositivo

### Payload de Sincronización (Futuro)
```json
{
  "id": "uuid",
  "type": "image",
  "image_base64": "base64...",
  "favorite": true,
  "updated_at": 1234567890
}
```

### Consideraciones
- Sincronización por timestamps (`updated_at`)
- Sincronización parcial (solo cambios desde `last_sync_at`)
- Resolución de conflictos por versión
- Multi-dispositivo con `device_id`

## Estructura de Directorios

```
Copyfy/
├── Models/              # Modelos de dominio
│   ├── ClipboardItem.cs
│   ├── AppSettings.cs
│   ├── SyncMetadata.cs
│   └── ThemeColors.cs
├── Services/            # Servicios de infraestructura
│   ├── DatabaseService.cs
│   ├── PathService.cs
│   ├── ImageService.cs
│   └── HashService.cs
├── Repositories/        # Acceso a datos
│   ├── ClipboardRepository.cs
│   ├── SettingsRepository.cs
│   └── SyncMetadataRepository.cs
├── ViewModels/          # Lógica de presentación
│   └── MainWindowViewModel.cs
└── Views/               # UI (Avalonia)
    └── ...
```

## Almacenamiento en Disco

```
ApplicationData/Copyfy/
├── copyfy.db           # Base de datos LiteDB
└── images/             # Archivos de imágenes
    ├── {uuid1}.png
    ├── {uuid2}.jpg
    └── ...
```

## Rendimiento

- **Índices**: Hash, Type, Favorite, UpdatedAt, IsDeleted
- **Operaciones asíncronas**: No bloquean UI
- **Deduplicación**: O(1) con índice en Hash
- **Carga lazy**: Datos se cargan bajo demanda por tab

## Mantenibilidad

- **Separación de responsabilidades**: Cada capa tiene un propósito claro
- **Testeable**: Repositorios y servicios pueden mockearse
- **Extensible**: Fácil agregar nuevos tipos o funcionalidades
- **Documentado**: Código con comentarios XML

## Compatibilidad Multiplataforma

- ✅ Windows
- ✅ macOS
- ✅ Linux

Todas las rutas usan `PathService` que abstrae diferencias del sistema operativo.

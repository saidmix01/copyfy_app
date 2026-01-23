using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Copyfy.Models;
using Copyfy.Repositories;
using Copyfy.Services;

namespace Copyfy.ViewModels;

/// <summary>
/// ViewModel principal de la ventana.
/// Gestiona tabs (Texto, Imágenes, Favoritos) y carga datos desde repositorio.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly DatabaseService _dbService;
    private readonly ClipboardRepository _clipboardRepository;
    private readonly ImageService _imageService;
    private readonly ClipboardMonitorService _clipboardMonitor;
    private FilterType _currentFilter = FilterType.Text;
    
    // Guardar el índice seleccionado por cada tab
    private readonly Dictionary<FilterType, int> _selectedIndexByTab = new();

    [ObservableProperty]
    private ObservableCollection<ClipboardItemViewModel> items = new();
    
    // Colección completa de items (sin filtrar por búsqueda)
    private ObservableCollection<ClipboardItemViewModel> _allItems = new();

    private string _searchText = string.Empty;
    
    /// <summary>
    /// Tab actualmente seleccionado. Esta es la fuente de verdad del estado del tab activo.
    /// </summary>
    [ObservableProperty]
    private FilterType selectedTab = FilterType.Text;

    [ObservableProperty]
    private int selectedIndex = 0;
    
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplySearchFilter();
            }
        }
    }

    public MainWindowViewModel()
    {
        _dbService = new DatabaseService();
        _imageService = new ImageService();
        _clipboardRepository = new ClipboardRepository(_dbService, _imageService);
        SelectedTab = FilterType.Text;
        
        // Inicializar monitoreo del portapapeles
        _clipboardMonitor = new ClipboardMonitorService(
            onTextCopied: OnClipboardTextChanged,
            onImageCopied: OnClipboardImageChanged
        );
        
        LoadData();
        
        // Iniciar monitoreo después de un breve delay para asegurar que la ventana esté lista
        Dispatcher.UIThread.Post(() =>
        {
            System.Diagnostics.Debug.WriteLine("[MainWindowViewModel] Scheduling clipboard monitor start");
            Console.WriteLine("[MainWindowViewModel] Scheduling clipboard monitor start");
            Task.Delay(1000).ContinueWith(_ =>
            {
                System.Diagnostics.Debug.WriteLine("[MainWindowViewModel] Starting clipboard monitor");
                Console.WriteLine("[MainWindowViewModel] Starting clipboard monitor");
                _clipboardMonitor.StartMonitoring();
            });
        });
    }
    
    /// <summary>
    /// Aplica el filtro de búsqueda solo cuando estamos en el tab de Texto.
    /// </summary>
    private void ApplySearchFilter()
    {
        // Solo aplicar búsqueda cuando estamos en el tab de Texto
        if (_currentFilter != FilterType.Text)
        {
            return;
        }
        
        Dispatcher.UIThread.Post(() =>
        {
            Items.Clear();
            
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                // Si no hay texto de búsqueda, mostrar todos los items
                foreach (var item in _allItems)
                {
                    Items.Add(item);
                }
            }
            else
            {
                // Filtrar solo items de texto que contengan el texto de búsqueda
                var searchLower = _searchText.ToLowerInvariant();
                foreach (var item in _allItems)
                {
                    // Solo filtrar items de tipo texto
                    if (item.Type == "text" && 
                        !string.IsNullOrEmpty(item.Content) &&
                        item.Content.ToLowerInvariant().Contains(searchLower))
                    {
                        Items.Add(item);
                    }
                }
            }
        });
    }

    /// <summary>
    /// Callback cuando se detecta texto en el portapapeles.
    /// </summary>
    private async Task OnClipboardTextChanged(string text)
    {
        System.Diagnostics.Debug.WriteLine($"[MainWindowViewModel] OnClipboardTextChanged called, text length: {text.Length}");
        Console.WriteLine($"[MainWindowViewModel] OnClipboardTextChanged called, text length: {text.Length}");
        await AddTextItemAsync(text);
    }

    /// <summary>
    /// Callback cuando se detecta imagen en el portapapeles.
    /// </summary>
    private async Task OnClipboardImageChanged(string imageBase64, string mimeType)
    {
        // Validar que el Base64 tenga un tamaño razonable (mínimo 100 caracteres para ser válido)
        if (string.IsNullOrEmpty(imageBase64) || imageBase64.Length < 100)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged: Invalid base64 (null or too short: {imageBase64?.Length ?? 0})");
            Console.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged: Invalid base64 (null or too short: {imageBase64?.Length ?? 0})");
            return;
        }
        
        System.Diagnostics.Debug.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged called, base64 length: {imageBase64.Length}");
        Console.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged called, base64 length: {imageBase64.Length}");
        await AddImageItemAsync(imageBase64, mimeType);
    }

    /// <summary>
    /// Carga datos según el filtro activo.
    /// </summary>
    private void LoadData(int? restoreIndex = null)
    {
        Task.Run(() =>
        {
            IEnumerable<ClipboardItem> dbItems = _currentFilter switch
            {
                FilterType.Text => _clipboardRepository.GetTextItems(),
                FilterType.Image => _clipboardRepository.GetImageItems(),
                FilterType.Favorites => _clipboardRepository.GetFavorites(),
                _ => _clipboardRepository.GetTextItems()
            };

            var itemsList = dbItems.ToList();
            
            // Debug: verificar que se están cargando las imágenes
            System.Diagnostics.Debug.WriteLine($"[LoadData] Filter: {_currentFilter}, Items found: {itemsList.Count}");
            foreach (var item in itemsList)
            {
                System.Diagnostics.Debug.WriteLine($"[LoadData] Item: Type={item.Type}, HasImageBase64={!string.IsNullOrEmpty(item.ImageBase64)}, ImageBase64Length={item.ImageBase64?.Length ?? 0}");
            }

            Dispatcher.UIThread.Post(() =>
            {
                // Guardar todos los items en _allItems
                _allItems.Clear();
                foreach (var item in itemsList)
                {
                    var vm = CreateViewModel(item);
                    _allItems.Add(vm);
                    System.Diagnostics.Debug.WriteLine($"[LoadData] Added VM: Type={vm.Type}, HasImageBase64={!string.IsNullOrEmpty(vm.ImageBase64)}");
                }
                
                // Aplicar filtro de búsqueda si estamos en tab Texto
                if (_currentFilter == FilterType.Text)
                {
                    ApplySearchFilter();
                }
                else
                {
                    // Para otros tabs, mostrar todos los items
                    Items.Clear();
                    foreach (var item in _allItems)
                    {
                        Items.Add(item);
                    }
                }
                
                // Restaurar el índice después de cargar los datos
                if (restoreIndex.HasValue)
                {
                    var index = restoreIndex.Value >= 0 && restoreIndex.Value < Items.Count ? restoreIndex.Value : 0;
                    SelectedIndex = index;
                }
            });
        });
    }

    /// <summary>
    /// Cambia el filtro activo y recarga los datos.
    /// </summary>
    public void SetFilter(FilterType filterType)
    {
        if (_currentFilter == filterType) return;

        // Guardar el índice actual del tab anterior
        _selectedIndexByTab[_currentFilter] = SelectedIndex;

        _currentFilter = filterType;
        SelectedTab = filterType; // Actualizar la propiedad observable (fuente de verdad)
        
        // Limpiar búsqueda cuando cambiamos de tab (excepto si volvemos a Texto)
        if (filterType != FilterType.Text)
        {
            SearchText = string.Empty;
        }
        
        // Restaurar el índice guardado del nuevo tab (o 0 si no existe)
        var savedIndex = _selectedIndexByTab.ContainsKey(filterType) ? _selectedIndexByTab[filterType] : 0;
        
        LoadData(savedIndex);
    }

    /// <summary>
    /// Agrega un item de texto al portapapeles.
    /// </summary>
    public async Task AddTextItemAsync(string textContent, string? mimeType = null)
    {
        if (string.IsNullOrWhiteSpace(textContent))
        {
            return;
        }

        var item = new ClipboardItem
        {
            Type = "text",
            TextContent = textContent,
            MimeType = mimeType ?? "text/plain",
            SizeBytes = System.Text.Encoding.UTF8.GetByteCount(textContent),
            Favorite = false,
            DeviceId = GetDeviceId()
        };

        await Task.Run(async () =>
        {
            var savedItem = await _clipboardRepository.AddOrUpdateAsync(item);

            Dispatcher.UIThread.Post(() =>
            {
                var vm = CreateViewModel(savedItem);
                
                // Agregar a _allItems siempre
                _allItems.Insert(0, vm);
                
                // Agregar al tab correspondiente según el tipo y filtro actual
                if (_currentFilter == FilterType.Text && savedItem.Type == "text")
                {
                    // Si hay búsqueda activa, aplicar filtro
                    if (string.IsNullOrWhiteSpace(_searchText) || 
                        (!string.IsNullOrEmpty(vm.Content) && vm.Content.ToLowerInvariant().Contains(_searchText.ToLowerInvariant())))
                    {
                        Items.Insert(0, vm);
                    }
                }
                else if (_currentFilter == FilterType.Image && savedItem.Type == "image")
                {
                    Items.Insert(0, vm);
                }
                else if (_currentFilter == FilterType.Favorites && savedItem.Favorite)
                {
                    Items.Insert(0, vm);
                }
            });
        });
    }

    /// <summary>
    /// Agrega un item de imagen al portapapeles.
    /// </summary>
    public async Task AddImageItemAsync(string imageBase64, string mimeType = "image/png")
    {
        if (string.IsNullOrWhiteSpace(imageBase64) || imageBase64.Length < 100)
        {
            System.Diagnostics.Debug.WriteLine($"[AddImageItemAsync] Invalid base64 (null or too short: {imageBase64?.Length ?? 0})");
            return;
        }

        // Calcular hash ANTES de crear el item para verificar duplicados
        var hash = HashService.CalculateHash("image", imageBase64);
        
        System.Diagnostics.Debug.WriteLine($"[AddImageItemAsync] Processing image, hash: {hash.Substring(0, Math.Min(16, hash.Length))}...");

        await Task.Run(async () =>
        {
            // Verificar si ya existe en la BD (deduplicación)
            var existing = _clipboardRepository.GetByHash(hash);
            if (existing != null)
            {
                System.Diagnostics.Debug.WriteLine($"[AddImageItemAsync] Image already exists in DB (hash match), skipping. Id: {existing.Id}");
                Console.WriteLine($"[AddImageItemAsync] Image already exists in DB (hash match), skipping. Id: {existing.Id}");
                
                // Solo actualizar updated_at si es necesario
                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (existing.UpdatedAt < now - 1) // Solo actualizar si pasó más de 1 segundo
                {
                    existing.UpdatedAt = now;
                    existing.Version++;
                    _clipboardRepository.Update(existing);
                }
                
                Dispatcher.UIThread.Post(() =>
                {
                    var vm = CreateViewModel(existing);
                    
                    // Actualizar o agregar en _allItems
                    var existingInAll = _allItems.FirstOrDefault(x => x.Id == existing.Id);
                    if (existingInAll != null)
                    {
                        _allItems.Remove(existingInAll);
                    }
                    _allItems.Insert(0, vm);
                    
                    // Verificar si ya está en la lista UI
                    var existingVm = Items.FirstOrDefault(x => x.Id == existing.Id);
                    if (existingVm == null)
                    {
                        // Si no está en la lista y corresponde al filtro actual, agregarlo
                        if (_currentFilter == FilterType.Image && existing.Type == "image")
                        {
                            Items.Insert(0, vm);
                        }
                        else if (_currentFilter == FilterType.Favorites && existing.Favorite)
                        {
                            Items.Insert(0, vm);
                        }
                        else if (_currentFilter == FilterType.Text && existing.Type == "text")
                        {
                            // Si hay búsqueda activa, aplicar filtro
                            if (string.IsNullOrWhiteSpace(_searchText) || 
                                (!string.IsNullOrEmpty(vm.Content) && vm.Content.ToLowerInvariant().Contains(_searchText.ToLowerInvariant())))
                            {
                                Items.Insert(0, vm);
                            }
                        }
                    }
                    else
                    {
                        // Si ya está en la lista, moverlo al principio
                        Items.Remove(existingVm);
                        Items.Insert(0, vm);
                    }
                });
                return;
            }

            var item = new ClipboardItem
            {
                Type = "image",
                ImageBase64 = imageBase64,
                MimeType = mimeType,
                SizeBytes = (imageBase64.Length * 3) / 4, // Aproximación Base64
                Favorite = false,
                DeviceId = GetDeviceId(),
                Hash = hash // Asignar hash calculado
            };

            var savedItem = await _clipboardRepository.AddOrUpdateAsync(item);
            
            System.Diagnostics.Debug.WriteLine($"[AddImageItemAsync] New image saved: Id={savedItem.Id}, Hash={savedItem.Hash.Substring(0, Math.Min(16, savedItem.Hash.Length))}...");

            Dispatcher.UIThread.Post(() =>
            {
                var vm = CreateViewModel(savedItem);
                
                // Agregar a _allItems siempre
                _allItems.Insert(0, vm);
                
                // Verificar si ya está en la lista (por si acaso)
                var existingVm = Items.FirstOrDefault(x => x.Id == savedItem.Id);
                if (existingVm != null)
                {
                    // Ya está en la lista, no agregar de nuevo
                    System.Diagnostics.Debug.WriteLine($"[AddImageItemAsync] Image already in UI list, skipping duplicate");
                    return;
                }
                
                // Agregar al tab correspondiente según el tipo y filtro actual
                if (_currentFilter == FilterType.Image && savedItem.Type == "image")
                {
                    Items.Insert(0, vm);
                }
                else if (_currentFilter == FilterType.Favorites && savedItem.Favorite)
                {
                    Items.Insert(0, vm);
                }
            });
        });
    }

    /// <summary>
    /// Alterna el estado de favorito de un item.
    /// </summary>
    public void ToggleFavorite(string id)
    {
        Task.Run(() =>
        {
            var success = _clipboardRepository.ToggleFavorite(id);
            if (!success) return;

            var item = _clipboardRepository.GetById(id);
            if (item == null) return;

            Dispatcher.UIThread.Post(() =>
            {
                var vmItem = Items.FirstOrDefault(x => x.Id == id);
                var vmItemAll = _allItems.FirstOrDefault(x => x.Id == id);
                
                // Actualizar en _allItems
                if (vmItemAll != null)
                {
                    vmItemAll.IsFavorite = item.Favorite;
                }
                
                // Si estamos en tab Favoritos
                if (_currentFilter == FilterType.Favorites)
                {
                    if (vmItem != null)
                    {
                        vmItem.IsFavorite = item.Favorite;
                        
                        if (!item.Favorite)
                        {
                            // Si se desmarcó, remover de la lista
                            Items.Remove(vmItem);
                        }
                    }
                    else if (item.Favorite)
                    {
                        // Si no está en la lista pero ahora es favorito, agregarlo
                        var vm = CreateViewModel(item);
                        Items.Insert(0, vm);
                    }
                }
                else if (_currentFilter == FilterType.Text)
                {
                    // Si estamos en tab Texto y se marca como favorito, removerlo
                    if (vmItem != null)
                    {
                        vmItem.IsFavorite = item.Favorite;
                        
                        if (item.Favorite)
                        {
                            // Si se marcó como favorito, remover del tab de Texto
                            Items.Remove(vmItem);
                        }
                        else
                        {
                            // Si se desmarcó como favorito y hay búsqueda, verificar si debe aparecer
                            if (!string.IsNullOrWhiteSpace(_searchText))
                            {
                                if (string.IsNullOrEmpty(vmItem.Content) || 
                                    !vmItem.Content.ToLowerInvariant().Contains(_searchText.ToLowerInvariant()))
                                {
                                    Items.Remove(vmItem);
                                }
                            }
                        }
                    }
                    else if (!item.Favorite && string.IsNullOrWhiteSpace(_searchText))
                    {
                        // Si se desmarcó como favorito y no hay búsqueda, agregarlo si es texto
                        if (item.Type == "text")
                        {
                            var vm = CreateViewModel(item);
                            Items.Insert(0, vm);
                        }
                    }
                }
                else if (_currentFilter == FilterType.Image)
                {
                    // Si estamos en tab Imágenes
                    if (vmItem != null)
                    {
                        // Actualizar el estado visual de la estrella
                        vmItem.IsFavorite = item.Favorite;
                    }
                }
            });
        });
    }

    /// <summary>
    /// Elimina un item (soft delete).
    /// </summary>
    public void DeleteItem(string id)
    {
        Task.Run(() =>
        {
            _clipboardRepository.SoftDelete(id);

            Dispatcher.UIThread.Post(() =>
            {
                var item = Items.FirstOrDefault(x => x.Id == id);
                if (item != null)
                {
                    Items.Remove(item);
                }
                
                var itemAll = _allItems.FirstOrDefault(x => x.Id == id);
                if (itemAll != null)
                {
                    _allItems.Remove(itemAll);
                }
            });
        });
    }

    /// <summary>
    /// Crea un ViewModel a partir de un modelo de dominio.
    /// </summary>
    private ClipboardItemViewModel CreateViewModel(ClipboardItem item)
    {
        var vm = new ClipboardItemViewModel
        {
            Id = item.Id,
            Type = item.Type,
            Content = item.Type == "text" ? item.TextContent ?? string.Empty : string.Empty,
            ImageBase64 = item.ImageBase64,
            ImagePath = item.ImagePath,
            IsFavorite = item.Favorite,
            MimeType = item.MimeType,
            SizeBytes = item.SizeBytes
        };
        
        // Debug
        if (item.Type == "image")
        {
            System.Diagnostics.Debug.WriteLine($"[CreateViewModel] Image item: Id={item.Id}, HasImageBase64={!string.IsNullOrEmpty(item.ImageBase64)}, ImageBase64Length={item.ImageBase64?.Length ?? 0}");
        }
        
        return vm;
    }

    private string GetDeviceId()
    {
        var settingsRepo = new SettingsRepository(_dbService);
        var settings = settingsRepo.GetSettings();
        return settings.DeviceId;
    }
}

/// <summary>
/// ViewModel para items del portapapeles en la UI.
/// </summary>
public partial class ClipboardItemViewModel : ObservableObject
{
    [ObservableProperty]
    private string id = string.Empty;

    [ObservableProperty]
    private string type = "text";

    [ObservableProperty]
    private string content = string.Empty;

    [ObservableProperty]
    private string? imageBase64;

    [ObservableProperty]
    private string? imagePath;

    [ObservableProperty]
    private bool isFavorite;

    [ObservableProperty]
    private string? mimeType;

    [ObservableProperty]
    private long? sizeBytes;
}

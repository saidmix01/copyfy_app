using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Copyfy.Models;
using Copyfy.Repositories;
using Copyfy.Services;

namespace Copyfy.ViewModels;

/// <summary>
/// ViewModel principal de la ventana.
/// Gestiona tabs (Texto, Imágenes, Favoritos) y carga datos desde repositorio.
/// La UI se actualiza reactivamente basándose en la base de datos como única fuente de verdad.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly DatabaseService _dbService;
    private readonly ClipboardRepository _clipboardRepository;
    private readonly ImageService _imageService;
    private readonly ClipboardMonitorService _clipboardMonitor;
    private readonly ClipboardPipelineService _pipelineService;
    private readonly PasteService _pasteService;
    private FilterType _currentFilter = FilterType.Text;
    
    // Guardar el índice seleccionado por cada tab
    private readonly Dictionary<FilterType, int> _selectedIndexByTab = new();

    [ObservableProperty]
    private ObservableCollection<ClipboardItemViewModel> items = new();
    
    // Colección completa de items del tab actual (sin filtrar por búsqueda)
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
        _pasteService = new PasteService();
        
        var deviceId = GetDeviceId();
        _pipelineService = new ClipboardPipelineService(_clipboardRepository, _imageService, deviceId);
        
        // Suscribirse al evento del pipeline
        _pipelineService.ItemProcessed += OnItemProcessed;
        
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
    /// Establece la referencia a la ventana principal en el servicio de pegado.
    /// </summary>
    public void SetMainWindow(Avalonia.Controls.Window mainWindow)
    {
        _pasteService.SetMainWindow(mainWindow);
    }

    /// <summary>
    /// Establece la referencia al TrayIcon en el servicio de pegado para notificaciones.
    /// </summary>
    public void SetTrayIcon(TrayIcon? trayIcon)
    {
        _pasteService.SetTrayIcon(trayIcon);
    }
    
    /// <summary>
    /// Callback cuando el pipeline procesa un item (nuevo o actualizado).
    /// Se ejecuta en background thread, debe usar Dispatcher para actualizar UI.
    /// </summary>
    private void OnItemProcessed(object? sender, ClipboardItemProcessedEventArgs e)
    {
        // Recargar datos desde la BD (fuente de verdad)
        Dispatcher.UIThread.Post(() =>
        {
            RefreshCurrentTab();
        });
    }
    
    /// <summary>
    /// Aplica el filtro de búsqueda sobre el resultado del tab activo.
    /// Case-insensitive, optimizado para rendimiento.
    /// </summary>
    private void ApplySearchFilter()
    {
        Dispatcher.UIThread.Post(() =>
        {
            Items.Clear();
            
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                // Si no hay texto de búsqueda, mostrar todos los items del tab
                foreach (var item in _allItems)
                {
                    Items.Add(item);
                }
            }
            else
            {
                // Filtrar items que contengan el texto de búsqueda
                var searchLower = _searchText.ToLowerInvariant();
                foreach (var item in _allItems)
                {
                    // Para texto: buscar en Content
                    // Para imágenes: no se busca (o se podría buscar en metadata si se agrega)
                    if (item.Type == "text" && 
                        !string.IsNullOrEmpty(item.Content) &&
                        item.Content.ToLowerInvariant().Contains(searchLower))
                    {
                        Items.Add(item);
                    }
                    else if (item.Type == "image")
                    {
                        // Las imágenes no se filtran por búsqueda por ahora
                        Items.Add(item);
                    }
                }
            }
        });
    }

    /// <summary>
    /// Callback cuando se detecta texto en el portapapeles.
    /// Delega al pipeline para procesamiento completo.
    /// </summary>
    private async Task OnClipboardTextChanged(string text)
    {
        System.Diagnostics.Debug.WriteLine($"[MainWindowViewModel] OnClipboardTextChanged called, text length: {text.Length}");
        Console.WriteLine($"[MainWindowViewModel] OnClipboardTextChanged called, text length: {text.Length}");
        await _pipelineService.ProcessTextAsync(text);
    }

    /// <summary>
    /// Callback cuando se detecta imagen en el portapapeles.
    /// Delega al pipeline para procesamiento completo.
    /// </summary>
    private async Task OnClipboardImageChanged(string imageBase64, string mimeType)
    {
        if (string.IsNullOrEmpty(imageBase64) || imageBase64.Length < 100)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged: Invalid base64 (null or too short: {imageBase64?.Length ?? 0})");
            Console.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged: Invalid base64 (null or too short: {imageBase64?.Length ?? 0})");
            return;
        }
        
        System.Diagnostics.Debug.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged called, base64 length: {imageBase64.Length}");
        Console.WriteLine($"[MainWindowViewModel] OnClipboardImageChanged called, base64 length: {imageBase64.Length}");
        await _pipelineService.ProcessImageAsync(imageBase64, mimeType);
    }

    /// <summary>
    /// Carga datos desde la base de datos según el filtro activo.
    /// Ejecutado en background thread, actualiza UI con Dispatcher.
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
            
            System.Diagnostics.Debug.WriteLine($"[LoadData] Filter: {_currentFilter}, Items found: {itemsList.Count}");

            Dispatcher.UIThread.Post(() =>
            {
                // Guardar todos los items del tab en _allItems
                _allItems.Clear();
                foreach (var item in itemsList)
                {
                    var vm = CreateViewModel(item);
                    _allItems.Add(vm);
                }
                
                // Aplicar filtro de búsqueda si hay texto
                ApplySearchFilter();
                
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
    /// Refresca el tab actual recargando datos desde la BD.
    /// </summary>
    private void RefreshCurrentTab()
    {
        var currentIndex = SelectedIndex;
        LoadData(currentIndex);
    }

    /// <summary>
    /// Cambia el filtro activo (tab) y recarga los datos.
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
    /// Alterna el estado de favorito de un item.
    /// </summary>
    public void ToggleFavorite(string id)
    {
        Task.Run(() =>
        {
            var success = _clipboardRepository.ToggleFavorite(id);
            if (!success) return;

            // Recargar datos desde la BD (fuente de verdad)
            Dispatcher.UIThread.Post(() =>
            {
                RefreshCurrentTab();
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

            // Recargar datos desde la BD (fuente de verdad)
            Dispatcher.UIThread.Post(() =>
            {
                RefreshCurrentTab();
            });
        });
    }

    /// <summary>
    /// Crea un ViewModel a partir de un modelo de dominio.
    /// </summary>
    private ClipboardItemViewModel CreateViewModel(ClipboardItem item)
    {
        return new ClipboardItemViewModel(_pasteService)
        {
            Id = item.Id,
            Type = item.Type,
            Content = item.Type == "text" ? item.TextContent ?? string.Empty : string.Empty,
            ImageBase64 = item.ImageBase64,
            ImagePath = item.ImagePath ?? item.PhysicalPath,
            IsFavorite = item.Favorite || item.IsFavorite,
            MimeType = item.MimeType,
            SizeBytes = item.SizeBytes
        };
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
    private readonly PasteService? _pasteService;

    public ClipboardItemViewModel(PasteService? pasteService = null)
    {
        _pasteService = pasteService;
    }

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

    /// <summary>
    /// Indica si el texto excede la altura máxima permitida.
    /// Se calcula basándose en la longitud del texto (estimación eficiente).
    /// </summary>
    public bool IsTextOverflowing
    {
        get
        {
            // Solo para items de texto
            if (Type != "text" || string.IsNullOrEmpty(Content))
                return false;
            
            // Estimación: ~250 caracteres pueden exceder 120-150px de altura
            // con font size 12px y line height 18px (aproximadamente 6-8 líneas)
            // Este cálculo es eficiente y no requiere medición costosa en UI thread
            return Content.Length > 250;
        }
    }

    /// <summary>
    /// Comando para abrir el visor de texto completo.
    /// </summary>
    [RelayCommand]
    private void OpenTextViewer()
    {
        // Este comando será manejado desde el code-behind de MainWindow
        // El ViewModel solo expone el comando, la lógica de UI se maneja en la vista
        OpenTextViewerRequested?.Invoke(this, Content);
    }

    /// <summary>
    /// Evento que se dispara cuando se solicita abrir el visor de texto.
    /// </summary>
    public event EventHandler<string>? OpenTextViewerRequested;

    /// <summary>
    /// Comando para pegar el item del portapapeles hacia la aplicación activa.
    /// </summary>
    [RelayCommand]
    private async Task PasteAsync()
    {
        System.Diagnostics.Debug.WriteLine($"[ClipboardItemViewModel] PasteAsync llamado - Tipo: {Type}, ID: {Id}");
        Console.WriteLine($"[ClipboardItemViewModel] PasteAsync llamado - Tipo: {Type}, ID: {Id}");
        
        if (_pasteService != null)
        {
            System.Diagnostics.Debug.WriteLine("[ClipboardItemViewModel] Ejecutando PasteClipboardItemAsync...");
            Console.WriteLine("[ClipboardItemViewModel] Ejecutando PasteClipboardItemAsync...");
            
            // El servicio maneja los threads correctamente internamente
            // No necesitamos Task.Run aquí ya que el método es async
            await _pasteService.PasteClipboardItemAsync(this);
            
            System.Diagnostics.Debug.WriteLine("[ClipboardItemViewModel] PasteAsync completado");
            Console.WriteLine("[ClipboardItemViewModel] PasteAsync completado");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("[ClipboardItemViewModel] ERROR: _pasteService es null!");
            Console.WriteLine("[ClipboardItemViewModel] ERROR: _pasteService es null!");
        }
    }

    /// <summary>
    /// Actualiza el cálculo de overflow cuando cambia el contenido.
    /// </summary>
    partial void OnContentChanged(string value)
    {
        OnPropertyChanged(nameof(IsTextOverflowing));
    }
}

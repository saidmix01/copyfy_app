using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;

namespace Copyfy.Views;

public partial class TextViewerWindow : Window
{
    private string _textContent = string.Empty;
    
    public string TextContent
    {
        get => _textContent;
        set
        {
            _textContent = value;
            // Intentar actualizar el TextEditor si ya está disponible
            UpdateTextEditor();
        }
    }
    
    public TextViewerWindow()
    {
        InitializeComponent();
        SetupKeyboardHandling();
        SetupDragHandling();
        
        // Establecer el texto después de que el componente esté cargado
        Loaded += OnWindowLoaded;
        
        // Posicionar la ventana después de que esté cargada
        Opened += OnWindowOpened;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    private void OnWindowLoaded(object? sender, RoutedEventArgs e)
    {
        // Establecer el texto cuando la ventana esté completamente cargada
        UpdateTextEditor();
    }
    
    private void UpdateTextEditor()
    {
        // Buscar el TextEditor si aún no está inicializado
        if (TextEditor == null)
        {
            TextEditor = this.FindControl<TextBox>("TextEditor");
        }
        
        if (TextEditor != null && !string.IsNullOrEmpty(_textContent))
        {
            TextEditor.Text = _textContent;
        }
    }
    
    private void SetupDragHandling()
    {
        // Permitir arrastrar la ventana desde el header
        var titleBar = this.FindControl<Border>("TitleBar");
        if (titleBar != null)
        {
            titleBar.PointerPressed += (sender, e) =>
            {
                if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                {
                    BeginMoveDrag(e);
                }
            };
        }
    }
    
    private void OnWindowOpened(object? sender, EventArgs e)
    {
        PositionWindowToLeft();
    }
    
    private void PositionWindowToLeft()
    {
        // Obtener la pantalla principal
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen == null) return;
        
        var workingArea = screen.WorkingArea;
        
        // Ocupar todo el alto de la pantalla
        Height = workingArea.Height;
        
        // Calcular el ancho disponible
        // La ventana principal tiene Width=400 y está a la derecha
        // Esta ventana ocupará el espacio restante a la izquierda
        var mainWindowWidth = 400;
        var availableWidth = workingArea.Width - mainWindowWidth;
        
        // Establecer el ancho de esta ventana (mínimo 500, máximo el espacio disponible)
        Width = Math.Max(500, Math.Min(availableWidth, 900));
        
        // Posicionar al lado izquierdo
        var x = 0;
        var y = 0;
        
        Position = new PixelPoint((int)x, (int)y);
        
        // Forzar actualización del tamaño
        InvalidateArrange();
        InvalidateMeasure();
    }
    
    private void SetupKeyboardHandling()
    {
        KeyDown += OnWindowKeyDown;
    }
    
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        // Cerrar con ESC
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
    
    private void OnTextEditorKeyDown(object? sender, KeyEventArgs e)
    {
        // Cerrar con ESC incluso cuando el TextBox está enfocado
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
        e.Handled = true;
    }
}

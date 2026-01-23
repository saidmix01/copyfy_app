using System;
using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Copyfy.Views;

public partial class ChangeDeviceModal : UserControl
{
    public event EventHandler? CloseRequested;
    public event EventHandler? BackRequested;
    public event EventHandler<string>? DeviceChanged;
    
    private ChangeDeviceViewModel _viewModel;
    
    public ChangeDeviceModal()
    {
        _viewModel = new ChangeDeviceViewModel();
        DataContext = _viewModel;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        
        var listBox = this.FindControl<ListBox>("DevicesListBox");
        if (listBox != null)
        {
            listBox.ItemsSource = _viewModel.Devices;
            listBox.SelectedItem = _viewModel.SelectedDevice;
            listBox.SelectionChanged += (s, e) =>
            {
                if (listBox.SelectedItem is DeviceItem item)
                {
                    _viewModel.SelectedDevice = item;
                }
            };
        }
    }
    
    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedDevice != null)
        {
            DeviceChanged?.Invoke(this, _viewModel.SelectedDevice.Name);
        }
        BackRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
}

public partial class ChangeDeviceViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<DeviceItem> devices = new();
    
    [ObservableProperty]
    private DeviceItem? selectedDevice;
    
    public ChangeDeviceViewModel()
    {
        LoadDevices();
    }
    
    private void LoadDevices()
    {
        Devices.Add(new DeviceItem { Name = "saidlaptod" });
        Devices.Add(new DeviceItem { Name = "zorin-VirtualBox" });
        Devices.Add(new DeviceItem { Name = "fedora" });
        Devices.Add(new DeviceItem { Name = "mobile-mk8jdgik-efq26w3z7" });
        Devices.Add(new DeviceItem { Name = "siad-virtualbox" });
        
        // Seleccionar el primer dispositivo por defecto
        SelectedDevice = Devices[0];
    }
}

public partial class DeviceItem : ObservableObject
{
    [ObservableProperty]
    private string name = string.Empty;
}

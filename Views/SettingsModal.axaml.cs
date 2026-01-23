using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Copyfy.Views;

public partial class SettingsModal : UserControl
{
    public event EventHandler? CloseRequested;
    
    public SettingsModal()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        
        var generalSettingsButton = this.FindControl<Button>("GeneralSettingsButton");
        if (generalSettingsButton != null)
        {
            generalSettingsButton.Click += OnGeneralSettingsClick;
        }
        
        var generalSettingsModal = this.FindControl<GeneralSettingsModal>("GeneralSettingsModal");
        if (generalSettingsModal != null)
        {
            generalSettingsModal.CloseRequested += (s, e) => ShowMainSettings();
            generalSettingsModal.BackRequested += (s, e) => ShowMainSettings();
        }
        
        var changeDeviceButton = this.FindControl<Button>("ChangeDeviceButton");
        if (changeDeviceButton != null)
        {
            changeDeviceButton.Click += OnChangeDeviceClick;
        }
        
        var changeDeviceModal = this.FindControl<ChangeDeviceModal>("ChangeDeviceModal");
        if (changeDeviceModal != null)
        {
            changeDeviceModal.CloseRequested += (s, e) => ShowMainSettings();
            changeDeviceModal.BackRequested += (s, e) => ShowMainSettings();
            changeDeviceModal.DeviceChanged += OnDeviceChanged;
        }
        
        var aboutButton = this.FindControl<Button>("AboutButton");
        if (aboutButton != null)
        {
            aboutButton.Click += OnAboutClick;
        }
        
        var aboutModal = this.FindControl<AboutModal>("AboutModal");
        if (aboutModal != null)
        {
            aboutModal.CloseRequested += (s, e) => ShowMainSettings();
            aboutModal.BackRequested += (s, e) => ShowMainSettings();
        }
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnGeneralSettingsClick(object? sender, RoutedEventArgs e)
    {
        ShowGeneralSettings();
        e.Handled = true;
    }
    
    private void ShowGeneralSettings()
    {
        var settingsList = this.FindControl<StackPanel>("SettingsList");
        var generalSettingsModal = this.FindControl<GeneralSettingsModal>("GeneralSettingsModal");
        
        if (settingsList != null && generalSettingsModal != null)
        {
            settingsList.IsVisible = false;
            generalSettingsModal.IsVisible = true;
        }
    }
    
    private void ShowMainSettings()
    {
        var settingsList = this.FindControl<StackPanel>("SettingsList");
        var generalSettingsModal = this.FindControl<GeneralSettingsModal>("GeneralSettingsModal");
        var changeDeviceModal = this.FindControl<ChangeDeviceModal>("ChangeDeviceModal");
        var aboutModal = this.FindControl<AboutModal>("AboutModal");
        
        if (settingsList != null)
        {
            settingsList.IsVisible = true;
        }
        
        if (generalSettingsModal != null)
        {
            generalSettingsModal.IsVisible = false;
        }
        
        if (changeDeviceModal != null)
        {
            changeDeviceModal.IsVisible = false;
        }
        
        if (aboutModal != null)
        {
            aboutModal.IsVisible = false;
        }
    }
    
    private void OnChangeDeviceClick(object? sender, RoutedEventArgs e)
    {
        ShowChangeDevice();
        e.Handled = true;
    }
    
    private void ShowChangeDevice()
    {
        var settingsList = this.FindControl<StackPanel>("SettingsList");
        var changeDeviceModal = this.FindControl<ChangeDeviceModal>("ChangeDeviceModal");
        
        if (settingsList != null && changeDeviceModal != null)
        {
            settingsList.IsVisible = false;
            changeDeviceModal.IsVisible = true;
        }
    }
    
    private void OnDeviceChanged(object? sender, string deviceName)
    {
        // TODO: Implementar lógica para cambiar de dispositivo
        Console.WriteLine($"Device changed to: {deviceName}");
    }
    
    private void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        ShowAbout();
        e.Handled = true;
    }
    
    private void ShowAbout()
    {
        var settingsList = this.FindControl<StackPanel>("SettingsList");
        var aboutModal = this.FindControl<AboutModal>("AboutModal");
        
        if (settingsList != null && aboutModal != null)
        {
            settingsList.IsVisible = false;
            aboutModal.IsVisible = true;
        }
    }
}

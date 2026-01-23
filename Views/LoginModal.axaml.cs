using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Copyfy.Views;

public partial class LoginModal : UserControl
{
    private string _actualPassword = string.Empty;
    private bool _isUpdatingPassword = false;
    
    public event EventHandler? CloseRequested;
    public event EventHandler<(string Email, string Password)>? LoginRequested;
    
    public LoginModal()
    {
        InitializeComponent();
        SetupPasswordMasking();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    private void SetupPasswordMasking()
    {
        var passwordBox = this.FindControl<TextBox>("PasswordTextBox");
        if (passwordBox != null)
        {
            passwordBox.TextInput += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Text))
                {
                    _actualPassword += e.Text;
                    UpdatePasswordDisplay();
                    e.Handled = true;
                }
            };
            
            passwordBox.KeyDown += (sender, e) =>
            {
                if (e.Key == Key.Back)
                {
                    if (_actualPassword.Length > 0)
                    {
                        _actualPassword = _actualPassword.Substring(0, _actualPassword.Length - 1);
                        UpdatePasswordDisplay();
                    }
                    e.Handled = true;
                }
                else if (e.Key == Key.Delete)
                {
                    var caretIndex = passwordBox.CaretIndex;
                    if (caretIndex < _actualPassword.Length)
                    {
                        _actualPassword = _actualPassword.Remove(caretIndex, 1);
                        UpdatePasswordDisplay();
                    }
                    e.Handled = true;
                }
            };
        }
    }
    
    private void UpdatePasswordDisplay()
    {
        var passwordBox = this.FindControl<TextBox>("PasswordTextBox");
        if (passwordBox != null && !_isUpdatingPassword)
        {
            _isUpdatingPassword = true;
            var caretIndex = passwordBox.CaretIndex;
            passwordBox.Text = new string('●', _actualPassword.Length);
            passwordBox.CaretIndex = Math.Min(caretIndex, _actualPassword.Length);
            _isUpdatingPassword = false;
        }
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnLoginClick(object? sender, RoutedEventArgs e)
    {
        var emailTextBox = this.FindControl<TextBox>("EmailTextBox");
        
        var email = emailTextBox?.Text ?? string.Empty;
        var password = _actualPassword;
        
        LoginRequested?.Invoke(this, (email, password));
        e.Handled = true;
    }
}

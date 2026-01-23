using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Copyfy.Views;

public partial class RegisterModal : UserControl
{
    private string _actualPassword = string.Empty;
    private string _actualRepeatPassword = string.Empty;
    private bool _isUpdatingPassword = false;
    
    public event EventHandler? CloseRequested;
    public event EventHandler<(string Name, string Email, string Password)>? RegisterRequested;
    
    public RegisterModal()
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
        SetupPasswordField("PasswordTextBox", true);
        SetupPasswordField("RepeatPasswordTextBox", false);
    }
    
    private void SetupPasswordField(string fieldName, bool isPassword)
    {
        var passwordBox = this.FindControl<TextBox>(fieldName);
        if (passwordBox != null)
        {
            passwordBox.TextInput += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Text))
                {
                    if (isPassword)
                    {
                        _actualPassword += e.Text;
                        UpdatePasswordDisplay(fieldName, _actualPassword);
                    }
                    else
                    {
                        _actualRepeatPassword += e.Text;
                        UpdatePasswordDisplay(fieldName, _actualRepeatPassword);
                    }
                    e.Handled = true;
                }
            };
            
            passwordBox.KeyDown += (sender, e) =>
            {
                var password = isPassword ? _actualPassword : _actualRepeatPassword;
                
                if (e.Key == Key.Back)
                {
                    if (password.Length > 0)
                    {
                        if (isPassword)
                        {
                            _actualPassword = _actualPassword.Substring(0, _actualPassword.Length - 1);
                            UpdatePasswordDisplay(fieldName, _actualPassword);
                        }
                        else
                        {
                            _actualRepeatPassword = _actualRepeatPassword.Substring(0, _actualRepeatPassword.Length - 1);
                            UpdatePasswordDisplay(fieldName, _actualRepeatPassword);
                        }
                    }
                    e.Handled = true;
                }
                else if (e.Key == Key.Delete)
                {
                    var caretIndex = passwordBox.CaretIndex;
                    if (caretIndex < password.Length)
                    {
                        if (isPassword)
                        {
                            _actualPassword = _actualPassword.Remove(caretIndex, 1);
                            UpdatePasswordDisplay(fieldName, _actualPassword);
                        }
                        else
                        {
                            _actualRepeatPassword = _actualRepeatPassword.Remove(caretIndex, 1);
                            UpdatePasswordDisplay(fieldName, _actualRepeatPassword);
                        }
                    }
                    e.Handled = true;
                }
            };
        }
    }
    
    private void UpdatePasswordDisplay(string fieldName, string password)
    {
        var passwordBox = this.FindControl<TextBox>(fieldName);
        if (passwordBox != null && !_isUpdatingPassword)
        {
            _isUpdatingPassword = true;
            var caretIndex = passwordBox.CaretIndex;
            passwordBox.Text = new string('●', password.Length);
            passwordBox.CaretIndex = Math.Min(caretIndex, password.Length);
            _isUpdatingPassword = false;
        }
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnRegisterClick(object? sender, RoutedEventArgs e)
    {
        var nameTextBox = this.FindControl<TextBox>("NameTextBox");
        var emailTextBox = this.FindControl<TextBox>("EmailTextBox");
        
        var name = nameTextBox?.Text ?? string.Empty;
        var email = emailTextBox?.Text ?? string.Empty;
        var password = _actualPassword;
        
        RegisterRequested?.Invoke(this, (name, email, password));
        e.Handled = true;
    }
}

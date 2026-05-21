using System;
using System.Windows;
using System.Windows.Controls;
using UPapp.Services;
using UPapp.Models;

namespace UPapp.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            // ✅ ИСПРАВЛЕНО: используем DataStorageService
            var user = DataStorageService.Login(login, password);

            if (user == null)
            {
                ErrorTextBlock.Text = "Неверный логин или пароль.";
                return;
            }

            if (user.IsFrozen)
            {
                ErrorTextBlock.Text = $"Ваш аккаунт заморожен. Причина: {user.FrozenReason}";
                return;
            }

            AppState.CurrentUser = user;

            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.OpenMainPage();
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string name = RegisterNameTextBox.Text.Trim();
            string login = RegisterLoginTextBox.Text.Trim();
            string email = RegisterEmailTextBox.Text.Trim();
            string password = RegisterPasswordBox.Password.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                RegisterErrorTextBlock.Text = "Введите имя.";
                return;
            }

            if (string.IsNullOrWhiteSpace(login))
            {
                RegisterErrorTextBlock.Text = "Введите логин.";
                return;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                RegisterErrorTextBlock.Text = "Введите электронную почту.";
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                RegisterErrorTextBlock.Text = "Введите пароль.";
                return;
            }

            // ✅ ИСПРАВЛЕНО: проверка через DataStorageService
            if (DataStorageService.LoginExists(login))
            {
                RegisterErrorTextBlock.Text = "Пользователь с таким логином уже существует.";
                return;
            }

            if (DataStorageService.EmailExists(email))
            {
                RegisterErrorTextBlock.Text = "Пользователь с такой почтой уже существует.";
                return;
            }

            var newUser = new User
            {
                Name = name,
                Login = login,
                Email = email,
                Password = password,
                Role = UserRole.User,
                IsFrozen = false,
                FrozenReason = null
            };

            // ✅ ИСПРАВЛЕНО: регистрация через DataStorageService
            DataStorageService.RegisterUser(newUser);

            RegisterErrorTextBlock.Foreground = System.Windows.Media.Brushes.Green;
            RegisterErrorTextBlock.Text = "Регистрация успешна. Теперь можно войти.";

            RegisterNameTextBox.Clear();
            RegisterLoginTextBox.Clear();
            RegisterEmailTextBox.Clear();
            RegisterPasswordBox.Clear();
        }
    }
}
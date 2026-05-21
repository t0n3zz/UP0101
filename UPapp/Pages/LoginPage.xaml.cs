using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using UPapp.Data;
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

            var user = TestData.Users.FirstOrDefault(u =>
                u.Login == login && u.Password == password);

            if (user == null)
            {
                ErrorTextBlock.Text = "Неверный логин или пароль.";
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

            bool loginExists = TestData.Users.Any(user => user.Login == login);

            if (loginExists)
            {
                RegisterErrorTextBlock.Text = "Пользователь с таким логином уже существует.";
                return;
            }

            bool emailExists = TestData.Users.Any(user => user.Email == email);

            if (emailExists)
            {
                RegisterErrorTextBlock.Text = "Пользователь с такой почтой уже существует.";
                return;
            }

            var newUser = new User
            {
                Id = TestData.Users.Count + 1,
                Name = name,
                Login = login,
                Email = email,
                Password = password,
                Role = UserRole.User
            };

            TestData.Users.Add(newUser);

            DataStorageService.Save();

            RegisterErrorTextBlock.Foreground = System.Windows.Media.Brushes.Green;
            RegisterErrorTextBlock.Text = "Регистрация успешна. Теперь можно войти.";

            RegisterNameTextBox.Clear();
            RegisterLoginTextBox.Clear();
            RegisterEmailTextBox.Clear();
            RegisterPasswordBox.Clear();
        }
    }
}

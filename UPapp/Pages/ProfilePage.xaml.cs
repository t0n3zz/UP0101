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
using UPapp.Services;
using UPapp.Models;
using UPapp.Data;

namespace UPapp.Pages
{
    public partial class ProfilePage : Page
    {
        public ProfilePage()
        {
            InitializeComponent();

            LoadUserInfo();
            LoadUserReviews();
        }

        private void LoadUserInfo()
        {
            var user = AppState.CurrentUser;

            if (user == null)
            {
                MessageBox.Show("Пользователь не найден.");
                return;
            }

            NameTextBlock.Text = $"Имя: {user.Name}";
            LoginTextBlock.Text = $"Логин: {user.Login}";
            EmailTextBlock.Text = $"Электронная почта: {user.Email}";
            RoleTextBlock.Text = $"Роль: {GetRoleName(user.Role)}";

            FrozenWarningBorder.Visibility = user.IsFrozen
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (user.IsFrozen)
            {
                FrozenReasonTextBlock.Text = $"Причина заморозки: {user.FrozenReason}";
            }

            AuthorRequestButton.Visibility = user.Role == UserRole.User
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private string GetRoleName(UserRole role)
        {
            return role switch
            {
                UserRole.Admin => "Администратор",
                UserRole.Author => "Автор",
                _ => "Пользователь"
            };
        }

        private void LoadUserReviews()
        {
            var user = AppState.CurrentUser;

            if (user == null)
                return;

            var reviews = TestData.Reviews
                .Where(review => review.UserId == user.Id)
                .Select(review =>
                {
                    var book = TestData.Books.FirstOrDefault(b => b.Id == review.BookId);

                    return new UserReviewViewModel
                    {
                        BookTitle = book?.Title ?? "Книга не найдена",
                        Text = review.Text,
                        RatingText = $"Оценка: {review.Rating}/5"
                    };
                })
                .ToList();

            ReviewsItemsControl.ItemsSource = reviews;
        }

        private void AuthorRequestButton_Click(object sender, RoutedEventArgs e)
        {
            var user = AppState.CurrentUser;

            if (user == null)
                return;

            bool alreadyExists = TestData.UserRequests.Any(request =>
                request.UserId == user.Id &&
                request.Type == "Получение роли автора" &&
                request.Status == "Ожидает рассмотрения");

            if (alreadyExists)
            {
                MessageBox.Show("Заявка на роль автора уже отправлена.");
                return;
            }

            TestData.UserRequests.Add(new UserRequest
            {
                Id = TestData.UserRequests.Count + 1,
                UserId = user.Id,
                UserName = user.Name,
                Type = "Получение роли автора",
                Text = "Пользователь хочет получить роль автора."
            });

            DataStorageService.Save();

            MessageBox.Show("Заявка на роль автора отправлена.");
        }

        private void SendUnfreezeRequestButton_Click(object sender, RoutedEventArgs e)
        {
            var user = AppState.CurrentUser;

            if (user == null)
                return;

            string text = UnfreezeTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show("Введите текст обращения.");
                return;
            }

            bool alreadyExists = TestData.UserRequests.Any(request =>
                request.UserId == user.Id &&
                request.Type == "Снятие заморозки аккаунта" &&
                request.Status == "Ожидает рассмотрения");

            if (alreadyExists)
            {
                MessageBox.Show("Заявка на снятие заморозки уже отправлена.");
                return;
            }

            TestData.UserRequests.Add(new UserRequest
            {
                Id = TestData.UserRequests.Count + 1,
                UserId = user.Id,
                UserName = user.Name,
                Type = "Снятие заморозки аккаунта",
                Text = text
            });

            DataStorageService.Save();

            MessageBox.Show("Заявка на снятие заморозки отправлена.");
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            AppState.Logout();

            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.OpenLoginPage();
            }
        }
    }

    public class UserReviewViewModel
    {
        public string BookTitle { get; set; } = "";
        public string Text { get; set; } = "";
        public string RatingText { get; set; } = "";
    }
}

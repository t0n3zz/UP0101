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
using UPapp.Models;
using UPapp.Services;

namespace UPapp.Pages
{
    public partial class AdminPage : Page
    {
        public AdminPage()
        {
            InitializeComponent();

            if (!AppState.IsAdmin)
            {
                MessageBox.Show("Доступ разрешён только администратору.");
                NavigationService?.Navigate(new CatalogPage());
                return;
            }

            DataStorageService.Save();

            LoadAllData();
        }

        private void LoadAllData()
        {
            LoadComplaints();
            LoadRequests();
            LoadReviewedItems();
            LoadFrozenItems();
            LoadUsers();
        }

        private void LoadComplaints()
        {
            var complaints = TestData.Complaints
                .Where(complaint => complaint.Status == "Ожидает рассмотрения")
                .Select(complaint => new AdminComplaintViewModel
                {
                    Id = complaint.Id,
                    Title = $"{complaint.TargetType}, ID: {complaint.TargetId}",
                    Reason = $"Причина: {complaint.Reason}",
                    Status = $"Статус: {complaint.Status}"
                })
                .ToList();

            ComplaintsItemsControl.ItemsSource = complaints;
        }

        private void LoadRequests()
        {
            var requests = TestData.UserRequests
                .Where(request => request.Status == "Ожидает рассмотрения")
                .Select(request => new AdminRequestViewModel
                {
                    Id = request.Id,
                    Title = $"{request.Type} — {request.UserName}",
                    Text = request.Text,
                    Status = $"Статус: {request.Status}"
                })
                .ToList();

            RequestsItemsControl.ItemsSource = requests;
        }

        private void LoadReviewedItems()
        {
            var reviewedComplaints = TestData.Complaints
                .Where(complaint => complaint.Status != "Ожидает рассмотрения")
                .Select(complaint => new ReviewedItemViewModel
                {
                    Title = $"Жалоба: {complaint.TargetType}, ID: {complaint.TargetId}",
                    Description = complaint.Reason,
                    Status = $"Статус: {complaint.Status}"
                });

            var reviewedRequests = TestData.UserRequests
                .Where(request => request.Status != "Ожидает рассмотрения")
                .Select(request => new ReviewedItemViewModel
                {
                    Title = $"Заявка: {request.Type} — {request.UserName}",
                    Description = request.Text,
                    Status = $"Статус: {request.Status}"
                });

            ReviewedItemsControl.ItemsSource = reviewedComplaints
                .Concat(reviewedRequests)
                .ToList();
        }

        private void LoadFrozenItems()
        {
            FrozenBooksItemsControl.ItemsSource = TestData.Books
                .Where(book => book.IsFrozen)
                .Select(book => new FrozenItemViewModel
                {
                    Id = book.Id,
                    Title = book.Title,
                    Reason = $"Причина: {book.FrozenReason}"
                })
                .ToList();

            FrozenUsersItemsControl.ItemsSource = TestData.Users
                .Where(user => user.IsFrozen)
                .Select(user => new FrozenItemViewModel
                {
                    Id = user.Id,
                    Title = $"{user.Name} ({user.Login})",
                    Reason = $"Причина: {user.FrozenReason}"
                })
                .ToList();

            FrozenReviewsItemsControl.ItemsSource = TestData.Reviews
                .Where(review => review.IsFrozen)
                .Select(review => new FrozenItemViewModel
                {
                    Id = review.Id,
                    Title = $"Отзыв пользователя {review.UserName}",
                    Reason = $"Причина: {review.FrozenReason}"
                })
                .ToList();
        }

        private void LoadUsers()
        {
            UsersItemsControl.ItemsSource = TestData.Users
                .Select(user => new AdminUserViewModel
                {
                    Id = user.Id,
                    Title = $"{user.Name} ({user.Login})",
                    Email = user.Email,
                    RoleText = $"Роль: {GetRoleName(user.Role)}"
                })
                .ToList();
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

        private void AcceptComplaintButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not int complaintId)
                return;

            var complaint = TestData.Complaints.FirstOrDefault(c => c.Id == complaintId);

            if (complaint == null)
                return;

            complaint.Status = "Принята";

            if (complaint.TargetType == "Книга")
            {
                var book = TestData.Books.FirstOrDefault(b => b.Id == complaint.TargetId);

                if (book != null)
                {
                    book.IsFrozen = true;
                    book.FrozenReason = "Заморожено по принятой жалобе";
                }
            }
            else if (complaint.TargetType == "Отзыв")
            {
                var review = TestData.Reviews.FirstOrDefault(r => r.Id == complaint.TargetId);

                if (review != null)
                {
                    review.IsFrozen = true;
                    review.FrozenReason = "Заморожено по принятой жалобе";
                }
            }
            else if (complaint.TargetType == "Автор")
            {
                var author = TestData.Users.FirstOrDefault(u => u.Id == complaint.TargetId);

                if (author != null)
                {
                    author.IsFrozen = true;
                    author.FrozenReason = "Аккаунт заморожен по жалобе на автора";
                }
            }

            DataStorageService.Save();

            LoadAllData();
            MessageBox.Show("Жалоба принята.");
        }

        private void RejectComplaintButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not int complaintId)
                return;

            var complaint = TestData.Complaints.FirstOrDefault(c => c.Id == complaintId);

            if (complaint == null)
                return;

            complaint.Status = "Отклонена";

            DataStorageService.Save();

            LoadAllData();
            MessageBox.Show("Жалоба отклонена.");
        }

        private void AcceptRequestButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not int requestId)
                return;

            var request = TestData.UserRequests.FirstOrDefault(r => r.Id == requestId);

            if (request == null)
                return;

            var user = TestData.Users.FirstOrDefault(u => u.Id == request.UserId);

            if (user == null)
                return;

            request.Status = "Принята";

            if (request.Type == "Получение роли автора")
            {
                user.Role = UserRole.Author;
            }
            else if (request.Type == "Снятие заморозки аккаунта")
            {
                user.IsFrozen = false;
                user.FrozenReason = null;
            }
            else if (request.Type == "Снятие заморозки книги")
            {
                var book = TestData.Books.FirstOrDefault(b =>
                    request.Text.Contains(b.Title));

                if (book != null)
                {
                    book.IsFrozen = false;
                    book.FrozenReason = null;
                }
            }

            DataStorageService.Save();

            LoadAllData();
            MessageBox.Show("Заявка принята.");
        }

        private void RejectRequestButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not int requestId)
                return;

            var request = TestData.UserRequests.FirstOrDefault(r => r.Id == requestId);

            if (request == null)
                return;

            request.Status = "Отклонена";

            DataStorageService.Save();

            LoadAllData();
            MessageBox.Show("Заявка отклонена.");
        }

        private void UnfreezeBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
            {
                var book = TestData.Books.FirstOrDefault(b => b.Id == bookId);

                if (book != null)
                {
                    book.IsFrozen = false;
                    book.FrozenReason = null;
                    DataStorageService.Save();
                    LoadAllData();
                }
            }
        }

        private void UnfreezeUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int userId)
            {
                var user = TestData.Users.FirstOrDefault(u => u.Id == userId);

                if (user != null)
                {
                    user.IsFrozen = false;
                    user.FrozenReason = null;
                    DataStorageService.Save();
                    LoadAllData();
                }
            }
        }

        private void UnfreezeReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int reviewId)
            {
                var review = TestData.Reviews.FirstOrDefault(r => r.Id == reviewId);

                if (review != null)
                {
                    review.IsFrozen = false;
                    review.FrozenReason = null;
                    DataStorageService.Save();
                    LoadAllData();
                }
            }
        }

        private void MakeUserButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeUserRole(sender, UserRole.User);
        }

        private void MakeAuthorButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeUserRole(sender, UserRole.Author);
        }

        private void MakeAdminButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeUserRole(sender, UserRole.Admin);
        }

        private void ChangeUserRole(object sender, UserRole role)
        {
            if (sender is not Button button || button.Tag is not int userId)
                return;

            var user = TestData.Users.FirstOrDefault(u => u.Id == userId);

            if (user == null)
                return;

            user.Role = role;

            DataStorageService.Save();

            LoadAllData();
            MessageBox.Show("Роль пользователя изменена.");
        }

        private void FreezeUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not int userId)
                return;

            var user = TestData.Users.FirstOrDefault(u => u.Id == userId);

            if (user == null)
                return;

            user.IsFrozen = true;
            user.FrozenReason = "Заморожено администратором";

            DataStorageService.Save();

            LoadAllData();
            MessageBox.Show("Пользователь заморожен.");
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not int userId)
                return;

            var user = TestData.Users.FirstOrDefault(u => u.Id == userId);

            if (user == null)
                return;

            var textBox = FindChild<TextBox>((DependencyObject)button.Parent, "NewPasswordTextBox");

            if (textBox == null)
            {
                MessageBox.Show("Поле пароля не найдено.");
                return;
            }

            string newPassword = textBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                MessageBox.Show("Введите новый пароль.");
                return;
            }

            user.Password = newPassword;
            textBox.Clear();

            MessageBox.Show("Пароль пользователя изменён.");
        }

        private static T? FindChild<T>(DependencyObject parent, string childName)
            where T : FrameworkElement
        {
            if (parent == null)
                return null;

            int childrenCount = VisualTreeHelper.GetChildrenCount(parent);

            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T element && element.Name == childName)
                    return element;

                var result = FindChild<T>(child, childName);

                if (result != null)
                    return result;
            }

            return null;
        }
    }

    public class AdminComplaintViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class AdminRequestViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string Text { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class ReviewedItemViewModel
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class FrozenItemViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string Reason { get; set; } = "";
    }

    public class AdminUserViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string Email { get; set; } = "";
        public string RoleText { get; set; } = "";
    }
}

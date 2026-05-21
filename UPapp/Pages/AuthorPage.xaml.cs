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
    public partial class AuthorPage : Page
    {
        public AuthorPage()
        {
            InitializeComponent();

            LoadAuthorBooks();
        }

        private void LoadAuthorBooks()
        {
            var user = AppState.CurrentUser;

            if (user == null)
                return;

            var books = TestData.Books
                .Where(book => book.AuthorId == user.Id)
                .Select(book => new AuthorBookViewModel
                {
                    Id = book.Id,
                    Title = book.Title,
                    Description = book.Description,
                    RatingText = $"Оценка: {book.Rating}",
                    GenresText = $"Жанры: {string.Join(", ", book.Genres)}",
                    FrozenText = book.IsFrozen
                        ? $"Книга заморожена. Причина: {book.FrozenReason}"
                        : ""
                })
                .ToList();

            BooksItemsControl.ItemsSource = books;
        }

        private void AddBookButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddBookPage());
        }

        private void OpenBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
            {
                NavigationService?.Navigate(new BookPage(bookId));
            }
        }

        private void EditBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
            {
                NavigationService?.Navigate(new EditBookPage(bookId));
            }
        }

        private void AppealFreezeButton_Click(object sender, RoutedEventArgs e)
        {
            var user = AppState.CurrentUser;

            if (user == null)
                return;

            if (sender is Button button && button.Tag is int bookId)
            {
                var book = TestData.Books.FirstOrDefault(b => b.Id == bookId);

                if (book == null)
                    return;

                if (!book.IsFrozen)
                {
                    MessageBox.Show("Эта книга не заморожена.");
                    return;
                }

                bool alreadyExists = TestData.UserRequests.Any(request =>
                    request.UserId == user.Id &&
                    request.Type == "Снятие заморозки книги" &&
                    request.Text.Contains(book.Title) &&
                    request.Status == "Ожидает рассмотрения");

                if (alreadyExists)
                {
                    MessageBox.Show("Заявка на снятие заморозки этой книги уже отправлена.");
                    return;
                }

                TestData.UserRequests.Add(new UserRequest
                {
                    Id = TestData.UserRequests.Count + 1,
                    UserId = user.Id,
                    UserName = user.Name,
                    Type = "Снятие заморозки книги",
                    Text = $"Автор просит снять заморозку с книги: {book.Title}"
                });

                DataStorageService.Save();

                MessageBox.Show("Заявка на снятие заморозки книги отправлена.");
            }
        }
    }

    public class AuthorBookViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string Description { get; set; } = "";

        public string RatingText { get; set; } = "";
        public string GenresText { get; set; } = "";
        public string FrozenText { get; set; } = "";
    }
}


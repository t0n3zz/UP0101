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
    public partial class CatalogPage : Page
    {
        private List<BookViewModel> _allBooks = new();

        public CatalogPage()
        {
            InitializeComponent();

            LoadBooks();
            LoadGenres();

            SortComboBox.SelectedIndex = 0;
            GenreComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        private void LoadBooks()
        {
            _allBooks = TestData.Books
                .Where(book => !book.IsFrozen)
                .Select(book => new BookViewModel
                {
                    Id = book.Id,
                    Title = book.Title,
                    AuthorName = book.AuthorName,
                    Rating = book.Rating,
                    Genres = book.Genres,
                    GenresText = string.Join(", ", book.Genres)
                })
                .ToList();
        }

        private void LoadGenres()
        {
            var genres = TestData.Books
                .SelectMany(book => book.Genres)
                .Distinct()
                .OrderBy(genre => genre)
                .ToList();

            genres.Insert(0, "Все жанры");

            GenreComboBox.ItemsSource = genres;
        }

        private void ApplyFilters()
        {
            string searchText = SearchTextBox.Text.Trim().ToLower();
            string selectedGenre = GenreComboBox.SelectedItem?.ToString() ?? "Все жанры";

            IEnumerable<BookViewModel> result = _allBooks;

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                result = result.Where(book =>
                    book.Title.ToLower().Contains(searchText) ||
                    book.AuthorName.ToLower().Contains(searchText));
            }

            if (selectedGenre != "Все жанры")
            {
                result = result.Where(book => book.Genres.Contains(selectedGenre));
            }

            if (SortComboBox.SelectedIndex == 0)
            {
                result = result.OrderBy(book => book.Title);
            }
            else if (SortComboBox.SelectedIndex == 1)
            {
                result = result.OrderByDescending(book => book.Rating);
            }

            BooksItemsControl.ItemsSource = result.ToList();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void GenreComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void OpenBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
            {
                NavigationService?.Navigate(new BookPage(bookId));
            }
        }

        private void AddToList(object sender, BookListType listType)
        {
            if (AppState.CurrentUser == null)
            {
                MessageBox.Show("Чтобы добавлять книги в списки, нужно войти в аккаунт.");
                return;
            }

            if (sender is not Button button || button.Tag is not int bookId)
                return;

            string listName = listType switch
            {
                BookListType.Planned => "В планах",
                BookListType.Reading => "Читаю",
                BookListType.Completed => "Прочитано",
                BookListType.Abandoned => "Заброшено",
                _ => "В планах"
            };

            var existingItem = TestData.BookListItems.FirstOrDefault(item =>
                item.UserId == AppState.CurrentUser.Id &&
                item.BookId == bookId);

            if (existingItem != null)
            {
                existingItem.ListType = listType;
                DataStorageService.Save();
                MessageBox.Show($"Книга перемещена в список «{listName}».");
                return;
            }

            TestData.BookListItems.Add(new BookListItem
            {
                Id = TestData.BookListItems.Count + 1,
                UserId = AppState.CurrentUser.Id,
                BookId = bookId,
                ListType = listType
            });

            DataStorageService.Save();
            MessageBox.Show($"Книга добавлена в список «{listName}».");
        }

        private void AddToPlannedButton_Click(object sender, RoutedEventArgs e)
            => AddToList(sender, BookListType.Planned);

        private void AddToReadingButton_Click(object sender, RoutedEventArgs e)
            => AddToList(sender, BookListType.Reading);

        private void AddToCompletedButton_Click(object sender, RoutedEventArgs e)
            => AddToList(sender, BookListType.Completed);

        private void AddToAbandonedButton_Click(object sender, RoutedEventArgs e)
            => AddToList(sender, BookListType.Abandoned);
    }

    public class BookViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public double Rating { get; set; }

        public List<string> Genres { get; set; } = new();

        public string GenresText { get; set; } = "";
    }
}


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
    public partial class ListsPage : Page
    {
        private List<BookListViewModel> _allBooks = new();

        public ListsPage()
        {
            InitializeComponent();

            ListTypeComboBox.SelectedIndex = 1;
            SortComboBox.SelectedIndex = 0;

            LoadGenres();
            GenreComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        private BookListType GetSelectedListType()
        {
            return ListTypeComboBox.SelectedIndex switch
            {
                0 => BookListType.Abandoned,
                1 => BookListType.Planned,
                2 => BookListType.Reading,
                3 => BookListType.Completed,
                _ => BookListType.Planned
            };
        }

        private void LoadBooks()
        {
            if (AppState.CurrentUser == null)
                return;

            var selectedListType = GetSelectedListType();

            var bookIds = TestData.BookListItems
                .Where(item =>
                    item.UserId == AppState.CurrentUser.Id &&
                    item.ListType == selectedListType)
                .Select(item => item.BookId)
                .ToList();

            _allBooks = TestData.Books
                .Where(book => bookIds.Contains(book.Id) && !book.IsFrozen)
                .Select(book => new BookListViewModel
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
            LoadBooks();

            string searchText = SearchTextBox.Text.Trim().ToLower();
            string selectedGenre = GenreComboBox.SelectedItem?.ToString() ?? "Все жанры";

            IEnumerable<BookListViewModel> result = _allBooks;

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

        private void MoveBookToList(int bookId, BookListType listType)
        {
            if (AppState.CurrentUser == null)
                return;

            var item = TestData.BookListItems.FirstOrDefault(listItem =>
                listItem.UserId == AppState.CurrentUser.Id &&
                listItem.BookId == bookId);

            if (item == null)
            {
                TestData.BookListItems.Add(new BookListItem
                {
                    Id = TestData.BookListItems.Count + 1,
                    UserId = AppState.CurrentUser.Id,
                    BookId = bookId,
                    ListType = listType
                });
            }
            else
            {
                item.ListType = listType;
            }

            DataStorageService.Save();

            ApplyFilters();
        }

        private void OpenBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
            {
                NavigationService?.Navigate(new BookPage(bookId));
            }
        }

        private void MoveToPlannedButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
                MoveBookToList(bookId, BookListType.Planned);
        }

        private void MoveToReadingButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
                MoveBookToList(bookId, BookListType.Reading);
        }

        private void MoveToCompletedButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
                MoveBookToList(bookId, BookListType.Completed);
        }

        private void MoveToAbandonedButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int bookId)
                MoveBookToList(bookId, BookListType.Abandoned);
        }

        private void ListTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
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
    }

    public class BookListViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public double Rating { get; set; }

        public List<string> Genres { get; set; } = new();

        public string GenresText { get; set; } = "";
    }
}

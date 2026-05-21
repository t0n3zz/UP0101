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
    public partial class EditBookPage : Page
    {
        private readonly int _bookId;
        private Book? _book;

        public EditBookPage(int bookId)
        {
            InitializeComponent();

            _bookId = bookId;

            LoadBook();
        }

        private void LoadBook()
        {
            _book = TestData.Books.FirstOrDefault(book => book.Id == _bookId);

            if (_book == null)
            {
                MessageBox.Show("Книга не найдена.");
                NavigationService?.Navigate(new AuthorPage());
                return;
            }

            if (AppState.CurrentUser == null || _book.AuthorId != AppState.CurrentUser.Id)
            {
                MessageBox.Show("Можно редактировать только свои книги.");
                NavigationService?.Navigate(new AuthorPage());
                return;
            }

            TitleTextBox.Text = _book.Title;
            DescriptionTextBox.Text = _book.Description;
            GenresTextBox.Text = string.Join(", ", _book.Genres);
            BookTextBox.Text = _book.Text;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_book == null)
                return;

            string title = TitleTextBox.Text.Trim();
            string description = DescriptionTextBox.Text.Trim();
            string genresText = GenresTextBox.Text.Trim();
            string bookText = BookTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Введите название книги.");
                return;
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                MessageBox.Show("Введите описание книги.");
                return;
            }

            if (string.IsNullOrWhiteSpace(genresText))
            {
                MessageBox.Show("Введите хотя бы один жанр.");
                return;
            }

            if (string.IsNullOrWhiteSpace(bookText))
            {
                MessageBox.Show("Введите текст книги.");
                return;
            }

            var genres = genresText
                .Split(',')
                .Select(genre => genre.Trim())
                .Where(genre => !string.IsNullOrWhiteSpace(genre))
                .ToList();

            _book.Title = title;
            _book.Description = description;
            _book.Genres = genres;
            _book.Text = bookText;

            DataStorageService.Save();

            MessageBox.Show("Книга сохранена.");

            NavigationService?.Navigate(new AuthorPage());
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AuthorPage());
        }
    }
}

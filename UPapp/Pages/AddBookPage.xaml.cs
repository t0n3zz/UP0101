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
    public partial class AddBookPage : Page
    {
        public AddBookPage()
        {
            InitializeComponent();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var user = AppState.CurrentUser;

            if (user == null)
            {
                MessageBox.Show("Пользователь не найден.");
                return;
            }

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

            var newBook = new Book
            {
                Id = TestData.Books.Count + 1,
                Title = title,
                Description = description,
                Text = bookText,
                CoverPath = "",
                AuthorId = user.Id,
                AuthorName = user.Name,
                Genres = genres,
                Rating = 0
            };

            TestData.Books.Add(newBook);

            DataStorageService.Save();

            MessageBox.Show("Книга добавлена.");

            NavigationService?.Navigate(new AuthorPage());
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AuthorPage());
        }
    }
}

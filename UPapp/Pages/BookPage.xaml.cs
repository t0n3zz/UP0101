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
    public partial class BookPage : Page
    {
        private readonly int _bookId;
        private Book? _book;

        public BookPage(int bookId)
        {
            InitializeComponent();

            _bookId = bookId;

            RatingComboBox.SelectedIndex = 4;

            LoadBook();
            LoadReviews();
        }

        private void LoadBook()
        {
            _book = TestData.Books.FirstOrDefault(book => book.Id == _bookId);

            if (_book == null)
            {
                MessageBox.Show("Книга не найдена.");
                NavigationService?.GoBack();
                return;
            }

            TitleTextBlock.Text = _book.Title;
            AuthorTextBlock.Text = $"Автор: {_book.AuthorName}";
            GenresTextBlock.Text = $"Жанры: {string.Join(", ", _book.Genres)}";
            RatingTextBlock.Text = $"Оценка: {_book.Rating}";
            DescriptionTextBlock.Text = _book.Description;
            BookTextBlock.Text = _book.Text;

            FreezeBookButton.Visibility = AppState.IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void LoadReviews()
        {
            var reviews = TestData.Reviews
                .Where(review => review.BookId == _bookId && !review.IsFrozen)
                .Select(review => new ReviewViewModel
                {
                    Id = review.Id,
                    UserName = review.UserName,
                    Text = review.Text,
                    Rating = review.Rating,
                    RatingText = $"Оценка: {review.Rating}/5",
                    FreezeButtonVisibility = AppState.IsAdmin
                        ? System.Windows.Visibility.Visible
                        : System.Windows.Visibility.Collapsed
                })
                .ToList();

            ReviewsItemsControl.ItemsSource = reviews;
        }

        private void AddReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppState.CurrentUser == null)
            {
                MessageBox.Show("Чтобы оставить отзыв, нужно войти в аккаунт.");
                return;
            }

            string text = ReviewTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show("Введите текст отзыва.");
                return;
            }

            int rating = RatingComboBox.SelectedIndex + 1;

            var newReview = new Review
            {
                Id = TestData.Reviews.Count + 1,
                BookId = _bookId,
                UserId = AppState.CurrentUser.Id,
                UserName = AppState.CurrentUser.Name,
                Text = text,
                Rating = rating
            };

            TestData.Reviews.Add(newReview);

            DataStorageService.Save();

            ReviewTextBox.Clear();
            RatingComboBox.SelectedIndex = 4;

            RecalculateBookRating();
            LoadBook();
            LoadReviews();

            MessageBox.Show("Отзыв добавлен.");
        }

        private void RecalculateBookRating()
        {
            if (_book == null)
                return;

            var bookReviews = TestData.Reviews
                .Where(review => review.BookId == _bookId && !review.IsFrozen)
                .ToList();

            if (bookReviews.Count == 0)
                return;

            _book.Rating = Math.Round(bookReviews.Average(review => review.Rating), 1);
        }

        private void ComplainBookButton_Click(object sender, RoutedEventArgs e)
        {
            TestData.Complaints.Add(new Complaint
            {
                Id = TestData.Complaints.Count + 1,
                TargetType = "Книга",
                TargetId = _bookId,
                Reason = "Жалоба на книгу от пользователя"
            });

            DataStorageService.Save();

            MessageBox.Show("Жалоба на книгу отправлена.");
        }

        private void ComplainAuthorButton_Click(object sender, RoutedEventArgs e)
        {
            if (_book == null)
                return;

            TestData.Complaints.Add(new Complaint
            {
                Id = TestData.Complaints.Count + 1,
                TargetType = "Автор",
                TargetId = _book.AuthorId,
                Reason = "Жалоба на автора от пользователя"
            });

            DataStorageService.Save();

            MessageBox.Show("Жалоба на автора отправлена.");
        }

        private void ComplainReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int reviewId)
            {
                TestData.Complaints.Add(new Complaint
                {
                    Id = TestData.Complaints.Count + 1,
                    TargetType = "Отзыв",
                    TargetId = reviewId,
                    Reason = "Жалоба на отзыв от пользователя"
                });

                DataStorageService.Save();

                MessageBox.Show("Жалоба на отзыв отправлена.");
            }
        }

        private void FreezeBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (!AppState.IsAdmin || _book == null)
                return;

            _book.IsFrozen = true;
            _book.FrozenReason = "Заморожено администратором";

            DataStorageService.Save();

            MessageBox.Show("Книга заморожена.");
            NavigationService?.GoBack();
        }

        private void FreezeReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (!AppState.IsAdmin)
            {
                MessageBox.Show("Замораживать отзывы может только администратор.");
                return;
            }

            if (sender is Button button && button.Tag is int reviewId)
            {
                var review = TestData.Reviews.FirstOrDefault(r => r.Id == reviewId);

                if (review == null)
                    return;

                review.IsFrozen = true;
                review.FrozenReason = "Заморожено администратором";

                DataStorageService.Save();

                LoadReviews();

                MessageBox.Show("Отзыв заморожен.");
            }
        }
    }

    public class ReviewViewModel
    {
        public int Id { get; set; }

        public string UserName { get; set; } = "";
        public string Text { get; set; } = "";

        public int Rating { get; set; }
        public string RatingText { get; set; } = "";

        public System.Windows.Visibility FreezeButtonVisibility { get; set; } =
            System.Windows.Visibility.Collapsed;
    }
}

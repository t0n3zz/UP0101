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

namespace UPapp.Pages
{
    public partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();

            ConfigureSidebar();

            ContentFrame.Navigate(new CatalogPage());
        }

        private void ConfigureSidebar()
        {
            AdminButton.Visibility = AppState.IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            AuthorButton.Visibility = AppState.IsAuthor
                ? Visibility.Visible
                : Visibility.Collapsed;

            FrozenButton.Visibility = AppState.CurrentUser?.IsFrozen == true
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void CatalogButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new CatalogPage());
        }

        private void ListsButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new ListsPage());
        }

        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new AdminPage());
        }

        private void AuthorButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new AuthorPage());
        }

        private void FrozenButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new ProfilePage());
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new ProfilePage());
        }
    }
}

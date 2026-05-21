using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using UPapp.Pages;
using UPapp.Services;

namespace UPapp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            if (!DataStorageService.TryAutoDetectConnection())
            {
                MessageBox.Show(
                    "Не удалось подключиться к SQL Server.\n\n" +
                    "Убедитесь, что:\n" +
                    "• SQL Server запущен\n" +
                    "• База данных ChitaiPishiNeSpishi создана\n\n" +
                    "Вы можете изменить строку подключения в DataStorageService.ConnectionString.",
                    "Нет подключения к БД",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            DataStorageService.Load();

            OpenLoginPage();
        }

        public void OpenLoginPage()
        {
            MainFrame.Navigate(new LoginPage());
        }

        public void OpenMainPage()
        {
            MainFrame.Navigate(new MainPage());
        }
    }
}
using System;
using System.Linq;
using System.Windows;

namespace Proverka2000
{
    public partial class MainWindow : Window
    {
        private readonly Proverka67Entities2 db = new Proverka67Entities2();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void buttonOK(object sender, RoutedEventArgs e)
        {
            string login = LoginGG.Text.Trim();
            string password = PasswordGG.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            User user = db.User.FirstOrDefault(u => u.Login == login && u.Password == password);

            if (user != null)
            {
                Window1 main = new Window1(user);
                main.Show();
                Close();
            }
            else
            {
                MessageBox.Show("Пользователь с такими данными не найден.", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            db.Dispose();
            base.OnClosed(e);
        }
    }
}

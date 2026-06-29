using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Proverka2000
{
    public partial class Window1 : Window
    {
        private readonly Proverka67Entities2 db = new Proverka67Entities2();
        private readonly User currentUser;
        private List<Tovar> allTovars = new List<Tovar>();

        public Window1(User user)
        {
            InitializeComponent();
            currentUser = user;

            SeedTestData();
            LoadData();
        }

        public Window1() : this(null)
        {
        }

        private void LoadData()
        {
            allTovars = db.Tovar.OrderBy(t => t.Name).ToList();
            ApplyFilter();
            LoadDashboard();

            string roleName = currentUser == null ? "Гость" : db.Role
                .Where(r => r.ID_Role == currentUser.ID_Role)
                .Select(r => r.Role1)
                .FirstOrDefault();
            string login = currentUser == null ? "без авторизации" : currentUser.Login;
            UserInfoText.Text = string.Format("Пользователь: {0}; роль: {1}", login, roleName);
        }

        private void ApplyFilter()
        {
            string search = SearchBox.Text.Trim().ToLower();
            IEnumerable<Tovar> filtered = allTovars;

            if (!string.IsNullOrWhiteSpace(search))
            {
                filtered = filtered.Where(t =>
                    (t.Name ?? "").ToLower().Contains(search) ||
                    (t.Opisanie ?? "").ToLower().Contains(search));
            }

            List<Tovar> result = filtered.ToList();
            TovarsGrid.ItemsSource = result;
            ProductsCountText.Text = string.Format("Найдено товаров: {0}", result.Count);
        }

        private void LoadDashboard()
        {
            List<Order> orders = db.Order.OrderByDescending(o => o.Date).ThenByDescending(o => o.ID_Order).ToList();

            TotalProductsText.Text = db.Tovar.Count().ToString();
            TotalOrdersText.Text = orders.Count.ToString();
            TotalUsersText.Text = db.User.Count().ToString();
            LowStockText.Text = db.Tovar.Count(t => t.Count < 20).ToString();

            decimal sum = orders.Sum(o =>
            {
                Tovar tovar = db.Tovar.FirstOrDefault(t => t.ID_Tovar == o.Tovar_ID);
                if (tovar == null)
                {
                    return 0m;
                }

                decimal discount = tovar.Skidka ?? 0;
                return o.Count * tovar.Price * (100 - discount) / 100;
            });
            TotalMoneyText.Text = sum.ToString("0.00", CultureInfo.InvariantCulture);

            LastOrdersList.ItemsSource = orders
                .Take(8)
                .Select(o =>
                {
                    Tovar tovar = db.Tovar.FirstOrDefault(t => t.ID_Tovar == o.Tovar_ID);
                    User user = db.User.FirstOrDefault(u => u.ID_User == o.ID_User);
                    string tovarName = tovar == null ? "товар удален" : tovar.Name;
                    string userName = user == null ? "пользователь удален" : user.Login;
                    return string.Format("{0:dd.MM.yyyy}: {1}, {2} шт., клиент {3}", o.Date, tovarName, o.Count, userName);
                })
                .ToList();
        }

        private void CreateOrderButton_Click(object sender, RoutedEventArgs e)
        {
            Tovar selected = TovarsGrid.SelectedItem as Tovar;
            if (selected == null)
            {
                MessageBox.Show("Выберите товар в таблице.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            int count;
            if (!int.TryParse(OrderCountBox.Text, out count) || count <= 0)
            {
                MessageBox.Show("Количество должно быть положительным числом.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Tovar tovar = db.Tovar.FirstOrDefault(t => t.ID_Tovar == selected.ID_Tovar);
            if (tovar == null || tovar.Count < count)
            {
                MessageBox.Show("На складе недостаточно товара.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int userId = currentUser == null ? db.User.Select(u => u.ID_User).FirstOrDefault() : currentUser.ID_User;
            int nextOrderId = db.Order.Any() ? db.Order.Max(o => o.ID_Order) + 1 : 1;

            db.Order.Add(new Order
            {
                ID_Order = nextOrderId,
                Tovar_ID = tovar.ID_Tovar,
                Count = count,
                ID_User = userId,
                Date = DateTime.Today
            });

            tovar.Count -= count;
            db.SaveChanges();

            MessageBox.Show("Заказ оформлен, остаток товара обновлен.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadData();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TovarsGrid != null)
            {
                ApplyFilter();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void SeedTestData()
        {
            AddRoleIfMissing(3, "Manager");
            AddUserIfMissing(3, "manager", "12345", 3);
            AddTovarIfMissing(4, "Молоко", 45, 89m, 5, "Пастеризованное молоко", "4.png");
            AddTovarIfMissing(5, "Сыр", 28, 260m, 0, "Твердый сыр", "5.png");

            AddOrderIfMissing(2, 2, 2, 2, DateTime.Today.AddDays(-2));
            AddOrderIfMissing(3, 3, 1, 1, DateTime.Today.AddDays(-1));
            AddOrderIfMissing(4, 4, 3, 3, DateTime.Today);
            AddOrderIfMissing(5, 5, 1, 2, DateTime.Today);

            db.SaveChanges();
        }

        private void AddRoleIfMissing(int id, string name)
        {
            if (!db.Role.Any(r => r.ID_Role == id))
            {
                db.Role.Add(new Role { ID_Role = id, Role1 = name });
            }
        }

        private void AddUserIfMissing(int id, string login, string password, int roleId)
        {
            if (!db.User.Any(u => u.ID_User == id))
            {
                db.User.Add(new User { ID_User = id, Login = login, Password = password, ID_Role = roleId });
            }
        }

        private void AddTovarIfMissing(int id, string name, int count, decimal price, int skidka, string opisanie, string photo)
        {
            if (!db.Tovar.Any(t => t.ID_Tovar == id))
            {
                db.Tovar.Add(new Tovar
                {
                    ID_Tovar = id,
                    Name = name,
                    Count = count,
                    Price = price,
                    Skidka = skidka,
                    Opisanie = opisanie,
                    Photo = photo
                });
            }
        }

        private void AddOrderIfMissing(int id, int tovarId, int count, int userId, DateTime date)
        {
            if (!db.Order.Any(o => o.ID_Order == id))
            {
                db.Order.Add(new Order
                {
                    ID_Order = id,
                    Tovar_ID = tovarId,
                    Count = count,
                    ID_User = userId,
                    Date = date
                });
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            db.Dispose();
            base.OnClosed(e);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using CarServiceARM.Models;

namespace CarServiceARM;

public partial class MainWindow : Window
{
    private int _lowStockLimit = 5;
    private List<Order> _reportOrders = new List<Order>();

    public MainWindow()
    {
        InitializeComponent();
        LoadData();
    }

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string targetPanel })
        {
            PanelOrders.Visibility = targetPanel == "Orders" ? Visibility.Visible : Visibility.Collapsed;
            PanelParts.Visibility = targetPanel == "Parts" ? Visibility.Visible : Visibility.Collapsed;
            PanelClients.Visibility = targetPanel == "Clients" ? Visibility.Visible : Visibility.Collapsed;
            PanelReports.Visibility = targetPanel == "Reports" ? Visibility.Visible : Visibility.Collapsed;
            PanelAdmin.Visibility = targetPanel == "Admin" ? Visibility.Visible : Visibility.Collapsed;
            PanelSettings.Visibility = targetPanel == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public void ApplyPermissions(string role, string login)
    {
        TxtUserLogin.Text = login ?? "Гость";
        TxtUserRole.Text = role ?? "Пользователь";

        bool isAdmin = role == "Администратор";
        lblAdminHeader.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        btnMenuAdmin.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        btnDeleteOrder.IsEnabled = isAdmin;
        btnDeleteClient.IsEnabled = isAdmin;

        if (!isAdmin)
        {
            PanelOrders.Visibility = Visibility.Visible;
            PanelAdmin.Visibility = Visibility.Collapsed;
        }
    }

    private void CmbTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbTheme == null) return;

        if (CmbTheme.SelectedIndex == 1)
        {
            Resources["WindowBgBrush"] = new SolidColorBrush(Color.FromRgb(26, 37, 47));
            Resources["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(34, 49, 63));
            Resources["MainTextBrush"] = Brushes.White;
            Resources["GridBgBrush"] = new SolidColorBrush(Color.FromRgb(34, 49, 63));
            Resources["GridRowBgBrush"] = new SolidColorBrush(Color.FromRgb(44, 62, 80));
            Resources["GridTextBrush"] = Brushes.White;
        }
        else
        {
            Resources["WindowBgBrush"] = new SolidColorBrush(Color.FromRgb(244, 246, 247));
            Resources["CardBgBrush"] = Brushes.White;
            Resources["MainTextBrush"] = new SolidColorBrush(Color.FromRgb(44, 62, 80));
            Resources["GridBgBrush"] = Brushes.White;
            Resources["GridRowBgBrush"] = Brushes.White;
            Resources["GridTextBrush"] = Brushes.Black;
        }

        DataGrid[] grids = { dgOrders, dgParts, dgClients, dgReportOrders, dgUsers };
        foreach (var grid in grids) grid?.Items.Refresh();
    }

    // МЕТОД ОБРАБОТЧИКА: Формирование отчета на экране
    private void BuildReport_Click(object sender, RoutedEventArgs e)
    {
        if (DpStart.SelectedDate == null || DpEnd.SelectedDate == null)
        {
            MessageBox.Show("Выберите начальную и конечную даты диапазона!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Расширяем границы: от начала стартового дня до самого конца конечного дня
        DateTime startDate = DpStart.SelectedDate.Value.Date;
        DateTime endDate = DpEnd.SelectedDate.Value.Date.AddDays(1).AddTicks(-1);

        // Переводим в UTC для PostgreSQL
        DateTime startDateUtc = DateTime.SpecifyKind(startDate, DateTimeKind.Utc);
        DateTime endDateUtc = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);

        try
        {
            using var db = new AppDbContext();

            // Загружаем данные с мягкой проверкой статуса (игнорируем регистр)
            _reportOrders = db.Orders
                .Include(o => o.Client)
                .AsEnumerable() // Переносим фильтрацию строк в память, если в БД текстовые нестыковки
                .Where(o => o.Status != null &&
                            o.Status.Equals("Выполнен", StringComparison.OrdinalIgnoreCase) &&
                            o.DateCompleted >= startDateUtc &&
                            o.DateCompleted <= endDateUtc)
                .OrderBy(o => o.DateCompleted)
                .ToList();

            // Выводим в DataGrid
            dgReportOrders.ItemsSource = _reportOrders;

            // Пересчитываем выручку
            decimal totalRevenue = _reportOrders.Sum(o => o.TotalPrice);
            TxtTotalRevenue.Text = $"{totalRevenue:F2} руб.";

            // Кнопка Excel
            BtnSaveCsv.IsEnabled = _reportOrders.Count > 0;

            if (_reportOrders.Count == 0)
            {
                MessageBox.Show("В базе данных не найдено заказов со статусом 'Выполнен' за этот период.\n\nПроверьте, переведены ли заказы в статус 'Выполнен' на главной вкладке.",
                                "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при генерации отчета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportToExcel_Click(object sender, RoutedEventArgs e)
    {
        if (_reportOrders == null || _reportOrders.Count == 0) return;

        try
        {
            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV файлы (*.csv)|*.csv",
                FileName = $"Отчет_Выручка_{DpStart.SelectedDate.Value:yyyyMMdd}_{DpEnd.SelectedDate.Value:yyyyMMdd}.csv",
                Title = "Экспорт отчета"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                using (var writer = new System.IO.StreamWriter(saveFileDialog.FileName, false, System.Text.Encoding.UTF8))
                {
                    writer.Write('\uFEFF');

                    writer.WriteLine($"Отчет по выполненным заказам за период с {DpStart.SelectedDate.Value:dd.MM.yyyy} по {DpEnd.SelectedDate.Value:dd.MM.yyyy}");
                    writer.WriteLine($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");
                    writer.WriteLine();

                    writer.WriteLine("Номер заказа;Дата выполнения;Клиент;Автомобиль;Сумма (руб.)");

                    foreach (var order in _reportOrders)
                    {
                        string clientName = order.Client?.FullName ?? "Не указан";
                        string car = order.Client?.CarInfo ?? "Не указано";

                        writer.WriteLine($"{order.Id};{order.DateCompleted:dd.MM.yyyy HH:mm};{clientName};{car};{order.TotalPrice:F2}");
                    }

                    decimal totalRevenue = _reportOrders.Sum(o => o.TotalPrice);
                    writer.WriteLine();
                    writer.WriteLine($";;;ИТОГО ВЫРУЧКА:;{totalRevenue:F2}");
                }

                MessageBox.Show($"Отчет успешно сохранен в файл:\n{saveFileDialog.FileName}", "Успех!", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить файл: {ex.Message}", "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();
            dgOrders.ItemsSource = db.Orders.Include(o => o.Client).OrderByDescending(o => o.DateCreated).ToList();
            dgParts.ItemsSource = db.SpareParts.OrderBy(p => p.Name).ToList();
            LoadClientsData();
            LoadUsersData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Критическая ошибка работы с БД: {ex.Message}", "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadUsersData()
    {
        try { using var db = new AppDbContext(); dgUsers.ItemsSource = db.Users.OrderBy(u => u.Login).ToList(); } catch { }
    }

    private void LoadClientsData(string filter = "")
    {
        try
        {
            using var db = new AppDbContext();
            var query = db.Clients.AsQueryable();
            if (!string.IsNullOrWhiteSpace(filter))
            {
                filter = filter.ToLower();
                query = query.Where(c => c.FullName.ToLower().Contains(filter) || c.Phone.ToLower().Contains(filter) || c.CarInfo.ToLower().Contains(filter));
            }
            dgClients.ItemsSource = query.OrderBy(c => c.FullName).ToList();
        }
        catch { }
    }

    private void RefreshOrders_Click(object sender, RoutedEventArgs e) => LoadData();
    private void RefreshParts_Click(object sender, RoutedEventArgs e) => LoadData();
    private void TxtSearchClient_TextChanged(object sender, TextChangedEventArgs e) => LoadClientsData(TxtSearchClient.Text);
    private void RefreshClients_Click(object sender, RoutedEventArgs e) { TxtSearchClient.Text = ""; LoadClientsData(); }

    private void AddPart_Click(object sender, RoutedEventArgs e) { var dlg = new PartDialog { Owner = this }; if (dlg.ShowDialog() == true) LoadData(); }
    private void AddOrder_Click(object sender, RoutedEventArgs e) { var dlg = new OrderDialog { Owner = this }; if (dlg.ShowDialog() == true) LoadData(); }

    private void DeleteOrder_Click(object sender, RoutedEventArgs e)
    {
        if (dgOrders.SelectedItem is Order selected && MessageBox.Show("Удалить выбранный заказ?", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            using var db = new AppDbContext(); db.Orders.Remove(selected); db.SaveChanges(); LoadData();
        }
    }

    private void DeleteClient_Click(object sender, RoutedEventArgs e)
    {
        if (dgClients.SelectedItem is Client selected && MessageBox.Show("Удалить профиль клиента?", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            try { using var db = new AppDbContext(); db.Clients.Remove(selected); db.SaveChanges(); LoadClientsData(); }
            catch { MessageBox.Show("Удаление запрещено! За клиентом числятся активные заказы.", "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Stop); }
        }
    }

    private void SetStatusInWork_Click(object sender, RoutedEventArgs e) => UpdateSelectedOrderStatus("В работе");
    private void SetStatusCompleted_Click(object sender, RoutedEventArgs e) => UpdateSelectedOrderStatus("Выполнен");

    private void UpdateSelectedOrderStatus(string newStatus)
    {
        if (dgOrders.SelectedItem is Order selected)
        {
            try
            {
                using var db = new AppDbContext();
                var order = db.Orders.Find(selected.Id);
                if (order != null)
                {
                    order.Status = newStatus;

                    // Текущее время в UTC (чтобы PostgreSQL не ругался)
                    DateTime currentUtcTime = DateTime.UtcNow;

                    // 1. Обновляем базовую дату заказа (теперь это дата последнего изменения статуса)
                    order.DateCreated = currentUtcTime;

                    // 2. Если статус стал "Выполнен", то дублируем в DateCompleted для отчетов.
                    // Если статус откатили назад (например, случайно нажали), сбрасываем в null.
                    order.DateCompleted = (newStatus == "Выполнен") ? currentUtcTime : null;

                    db.SaveChanges();
                    LoadData();

                    MessageBox.Show($"Статус заказа №{order.Id} успешно изменен на '{newStatus}'!\nДата заказа обновлена.",
                                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                string innerMessage = ex.InnerException != null ? $"\nДетали: {ex.InnerException.Message}" : "";
                MessageBox.Show($"Не удалось обновить статус: {ex.Message}{innerMessage}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void DeleteUser_Click(object sender, RoutedEventArgs e)
    {
        if (dgUsers.SelectedItem is CarServiceARM.Models.User selected)
        {
            if (selected.Login?.ToLower() == "admin") return;
            using var db = new AppDbContext(); db.Users.Remove(selected); db.SaveChanges(); LoadUsersData();
        }
    }

    private void AddUser_Click(object sender, RoutedEventArgs e) { var dlg = new UserDialog { Owner = this }; if (dlg.ShowDialog() == true) LoadUsersData(); }
    private void Logout_Click(object sender, RoutedEventArgs e) { if (MessageBox.Show("Завершить сессию работы?", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) this.Close(); }

    private void TxtStockLimit_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (int.TryParse(TxtStockLimit.Text, out int newLimit)) { _lowStockLimit = newLimit; if (dgParts?.ItemsSource != null) dgParts.Items.Refresh(); }
    }
}
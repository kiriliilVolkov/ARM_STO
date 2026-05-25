using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls; // Добавили для TextChangedEventArgs
using CarServiceARM.Models;

namespace CarServiceARM;

public partial class OrderDialog : Window
{
    // Временный класс для отображения добавленных деталей в табличке окна
    public class SelectedPartRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public int QuantityUsed { get; set; }
    }

    private List<SelectedPartRow> _selectedParts = new();
    private List<SparePart> _allPartsFromDb = new();

    public OrderDialog()
    {
        InitializeComponent();
        LoadPartsToComboBox();
    }

    // Загружаем актуальные запчасти из базы в выпадающий список
    private void LoadPartsToComboBox()
    {
        using var db = new AppDbContext();
        _allPartsFromDb = db.SpareParts.Where(p => p.Quantity > 0).ToList();
        CmbParts.ItemsSource = _allPartsFromDb;
    }

    // === НАШ НОВЫЙ МЕТОД АВТОПОДСЧЕТА ===
    private void CalculateTotal()
    {
        // Защита от преждевременного срабатывания до инициализации компонентов
        if (TxtServicePrice == null || LblTotalPrice == null)
            return;

        decimal totalSum = 0;

        // 1. Прибавляем стоимость ремонтных работ из TextBox
        if (decimal.TryParse(TxtServicePrice.Text.Trim(), out decimal servicePrice) && servicePrice > 0)
        {
            totalSum += servicePrice;
        }

        // 2. Прибавляем стоимость всех деталей из списка _selectedParts
        decimal partsSum = _selectedParts.Sum(p => p.Price * p.QuantityUsed);
        totalSum += partsSum;

        // 3. Выводим красивый результат на плашку внизу
        LblTotalPrice.Text = $"{totalSum:N2} руб.";
    }

    // === ОБРАБОТЧИК ИЗМЕНЕНИЯ ЦЕНЫ РАБОТ ===
    private void TxtServicePrice_TextChanged(object sender, TextChangedEventArgs e)
    {
        CalculateTotal();
    }

    // Кнопка временного добавления детали в сетку текущего заказа
    private void AddPartToGrid_Click(object sender, RoutedEventArgs e)
    {
        if (CmbParts.SelectedItem is SparePart part)
        {
            if (!int.TryParse(TxtPartQty.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Укажите корректное количество запчастей!", "Внимание");
                return;
            }

            if (qty > part.Quantity)
            {
                MessageBox.Show($"На складе нет такого количества! Доступно: {part.Quantity} шт.", "Недостаточно на складе");
                return;
            }

            // Добавляем в локальный список
            _selectedParts.Add(new SelectedPartRow
            {
                Id = part.Id,
                Name = part.Name,
                Price = part.Price,
                QuantityUsed = qty
            });

            // Обновляем отображение таблицы внутри окна
            dgSelectedParts.ItemsSource = null;
            dgSelectedParts.ItemsSource = _selectedParts;

            // СЮДА ВСТАВИЛИ: Пересчитываем итог после добавления детали
            CalculateTotal();
        }
    }

    // Главная кнопка: Проверка, создание записей в БД и калькуляция цен
    private void SaveOrder_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtClientName.Text) || string.IsNullOrWhiteSpace(TxtClientPhone.Text))
        {
            MessageBox.Show("Заполните ФИО и телефон клиента!", "Предупреждение");
            return;
        }

        if (!decimal.TryParse(TxtServicePrice.Text, out decimal servicePrice) || servicePrice < 0)
        {
            MessageBox.Show("Введите корректную стоимость работ!", "Предупреждение");
            return;
        }

        try
        {
            using var db = new AppDbContext();

            // 1. Создаем и сохраняем клиента
            var client = new Client
            {
                FullName = TxtClientName.Text.Trim(),
                Phone = TxtClientPhone.Text.Trim(),
                CarInfo = TxtCarInfo.Text.Trim()
            };
            db.Clients.Add(client);
            db.SaveChanges(); // Получаем сгенерированный ClientId

            // 2. Считаем итоговую стоимость (Работа + Запчасти)
            decimal partsSum = _selectedParts.Sum(p => p.Price * p.QuantityUsed);
            decimal total = servicePrice + partsSum;

            // 3. Создаем заказ-наряд
            var order = new Order
            {
                ClientId = client.Id,
                Description = TxtDescription.Text.Trim(),
                ServicePrice = servicePrice,
                TotalPrice = total,
                Status = "Принят",
                DateCreated = DateTime.UtcNow
            };
            db.Orders.Add(order);
            db.SaveChanges(); // Получаем OrderId

            // 4. Привязываем запчасти к заказу и уменьшаем их количество на складе
            foreach (var item in _selectedParts)
            {
                // Добавляем запись в таблицу связей
                var orderPart = new OrderPart
                {
                    OrderId = order.Id,
                    SparePartId = item.Id,
                    QuantityUsed = item.QuantityUsed
                };
                db.OrderParts.Add(orderPart);

                // Находим эту деталь на складе и вычитаем остаток
                var stockPart = db.SpareParts.Find(item.Id);
                if (stockPart != null)
                {
                    stockPart.Quantity -= item.QuantityUsed;
                }
            }

            db.SaveChanges(); // Коммитим всё в PostgreSQL

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения заказа: {ex.Message}", "Критическая ошибка");
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
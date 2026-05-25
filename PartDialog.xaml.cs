using System;
using System.Windows;
using CarServiceARM.Models;

namespace CarServiceARM;

public partial class PartDialog : Window
{
    public PartDialog()
    {
        InitializeComponent();
    }

    // Кнопка сохранения данных
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        // 1. Валидация полей
        if (string.IsNullOrWhiteSpace(TxtName.Text))
        {
            MessageBox.Show("Введите наименование детали!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtPrice.Text, out decimal price) || price < 0)
        {
            MessageBox.Show("Введите корректную цену (число)!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtQuantity.Text, out int quantity) || quantity < 0)
        {
            MessageBox.Show("Введите корректное количество (целое число)!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            // 2. Создаем объект модели
            var newPart = new SparePart
            {
                Name = TxtName.Text.Trim(),
                Price = price,
                Quantity = quantity
            };

            // 3. Сохраняем в PostgreSQL через контекст
            using var db = new AppDbContext();
            db.SpareParts.Add(newPart);
            db.SaveChanges();

            // Закрываем окно с успешным результатом
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении в базу данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // Кнопка отмены
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
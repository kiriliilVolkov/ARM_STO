using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CarServiceARM.Models;

namespace CarServiceARM;

public partial class UserDialog : Window
{
    public UserDialog()
    {
        InitializeComponent();
        CmbRole.SelectedIndex = 0; // По умолчанию выбираем роль "Мастер"
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string login = TxtLogin.Text.Trim();
        string password = TxtPassword.Text.Trim();
        string role = (CmbRole.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Мастер";

        // Валидация полей
        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            MessageBox.Show("Заполните логин и пароль сотрудника!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();

            // Проверяем, нет ли уже пользователя с таким логином
            bool userExists = db.Users.Any(u => u.Login.ToLower() == login.ToLower());
            if (userExists)
            {
                MessageBox.Show("Пользователь с таким логином уже зарегистрирован в системе!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Создаем новую запись (пока без хеширования, чистым текстом)
            var newUser = new User
            {
                Login = login,
                Password = password,
                Role = role
            };

            db.Users.Add(newUser);
            db.SaveChanges();

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении пользователя: {ex.Message}", "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
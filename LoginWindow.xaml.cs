using System.Linq;
using System.Windows;

namespace CarServiceARM;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();

        // Временный лайфхак: если база данных пустая, создадим админа автоматически
        CreateAdminIfNotExist();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        string login = TxtLogin.Text.Trim();
        string password = TxtPassword.Password.Trim();

        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            MessageBox.Show("Введите логин и пароль!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new AppDbContext();

        // Ищем пользователя в PostgreSQL
        var user = db.Users.FirstOrDefault(u => u.Login == login && u.Password == password);

        if (user != null)
        {
            // 1. Создаем главное окно
            // Создаем главное окно
            // Создаем экземпляр главного окна
            MainWindow mainWin = new MainWindow();

            // Передаем и Роль, и Логин пользователя!
            mainWin.ApplyPermissions(user.Role, user.Login);

            mainWin.Show();
            this.Close();
        }
        else
        {
            MessageBox.Show("Неверный логин или пароль!", "Ошибка доступа", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // Метод, который подкинет дефолтного админа, чтобы тебе не забивать базу руками через pgAdmin
    private void CreateAdminIfNotExist()
    {
        using var db = new AppDbContext();

        // Проверяем отдельно админа
        if (!db.Users.Any(u => u.Login == "admin"))
        {
            db.Users.Add(new Models.User
            {
                Login = "admin",
                Password = "admin",
                Role = "Администратор"
            });
        }

        // Проверяем отдельно мастера
        if (!db.Users.Any(u => u.Login == "master"))
        {
            db.Users.Add(new Models.User
            {
                Login = "master",
                Password = "123",
                Role = "Мастер"
            });
        }

        // Сохраняем изменения, если кого-то добавили
        db.SaveChanges();
    }
}
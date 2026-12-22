using Microsoft.EntityFrameworkCore;
using Models;
using Security;

namespace Database;

public static class DbSeeder
{
    public const string DemoClientEmail = "client@test.sus";
    public const string DemoEmployeeEmail = "employee@test.sus";
    public const string DemoAdminEmail = "admin@test.sus";
    public const string DemoPassword = "Password123!";

    public static async Task SeedAsync(LibraryContext db)
    {
        if (await db.Clients.AnyAsync())
            return;

        var genres = new[] {
            new Genres { Title = "Фантастика" },         new Genres { Title = "Детектив" },
            new Genres { Title = "Научная литература" }, new Genres { Title = "История" },
            new Genres { Title = "Классика" },
        };
        db.Genres.AddRange(genres);

        var authors = new[] {
            new Authors {
                FirstName = "Аркадий",
                LastName = "Стругацкий",
                BirthDate = DateTime.SpecifyKind(new DateTime(1933, 11, 28), DateTimeKind.Utc),
            },
            new Authors {
                FirstName = "Агата",
                LastName = "Кристи",
                BirthDate = DateTime.SpecifyKind(new DateTime(1890, 9, 15), DateTimeKind.Utc),
            },
            new Authors {
                FirstName = "Лев",
                LastName = "Толстой",
                BirthDate = DateTime.SpecifyKind(new DateTime(1828, 9, 9), DateTimeKind.Utc),
            },
            new Authors {
                FirstName = "Ричард",
                LastName = "Фейнман",
                BirthDate = DateTime.SpecifyKind(new DateTime(1918, 5, 11), DateTimeKind.Utc),
            },
        };
        db.Authors.AddRange(authors);
        await db.SaveChangesAsync();

        db.Books.AddRange(new Books
        {
            Title = "Пикник на обочине",
            Quantity = 5,
            GenreId = genres[0].Id,
            AuthorId = authors[0].Id
        },
                          new Books
                          {
                              Title = "Трудно быть богом",
                              Quantity = 3,
                              GenreId = genres[0].Id,
                              AuthorId = authors[0].Id
                          },
                          new Books
                          {
                              Title = "Убийство в «Восточном экспрессе»",
                              Quantity = 4,
                              GenreId = genres[1].Id,
                              AuthorId = authors[1].Id
                          },
                          new Books
                          {
                              Title = "Убийство на поле для гольфа",
                              Quantity = 2,
                              GenreId = genres[1].Id,
                              AuthorId = authors[1].Id
                          },
                          new Books
                          {
                              Title = "Война и мир. Том 1",
                              Quantity = 6,
                              GenreId = genres[4].Id,
                              AuthorId = authors[2].Id
                          },
                          new Books
                          {
                              Title = "Анна Каренина",
                              Quantity = 3,
                              GenreId = genres[4].Id,
                              AuthorId = authors[2].Id
                          },
                          new Books
                          {
                              Title = "Каракури. Как устроена физика",
                              Quantity = 4,
                              GenreId = genres[2].Id,
                              AuthorId = authors[3].Id
                          },
                          new Books
                          {
                              Title = "Вы как думаете, господин Фейнман?",
                              Quantity = 0,
                              GenreId = genres[3].Id,
                              AuthorId = authors[3].Id
                          });

        var hash = PasswordHasher.Hash(DemoPassword);

        db.Clients.Add(new Clients
        {
            FirstName = "Клиент",
            LastName = "Клиентович",
            PhoneNumber = "+7-900-000-00-01",
            Email = DemoClientEmail,
            HashedPassword = hash,
        });

        db.Employees.AddRange(
            new Employees
            {
                FirstName = "Раб",
                LastName = "Рабочий",
                PhoneNumber = "+7-900-000-00-02",
                Email = DemoEmployeeEmail,
                HashedPassword = hash,
                INN = "123456789012",
                Role = EmployeeRole.Employee,
            },
            new Employees
            {
                FirstName = "Админ",
                LastName = "Админных",
                PhoneNumber = "+7-900-000-00-03",
                Email = DemoAdminEmail,
                HashedPassword = hash,
                INN = "210987654321",
                Role = EmployeeRole.Admin,
            });

        await db.SaveChangesAsync();
    }
}

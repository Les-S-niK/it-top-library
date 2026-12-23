using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Services;
using Schemas;

namespace Tests.Integration;

/// <summary>
/// Интеграционные тесты: сервис работает в связке с реальным EF-контекстом
/// (InMemory-провайдер) — проверяем, что данные действительно сохраняются,
/// удаляются и что бизнес-логика удаления сотрудника отрабатывает целиком.
/// </summary>
public class AdminServiceIntegrationTests
{
    private static LibraryContext CreateContext() =>
        new(new DbContextOptionsBuilder<LibraryContext>()
            .UseInMemoryDatabase($"integration-{Guid.NewGuid()}")
            .Options);

    [Fact]
    public async Task CreateEmployee_PersistsRow_AndDuplicateEmailIsRejected()
    {
        using var db = CreateContext();
        var service = new AdminService(db);

        var created = await service.CreateEmployee(new CreateEmployeeDTO(
            "Иван", "Иванов", "+7-900-000-00-10", "ivanov@test.sus",
            DbSeeder.DemoPassword, "111222333444"));

        var all = await service.GetAllAsync();
        Assert.Contains(all, e => e.Id == created.Id && e.Email == "ivanov@test.sus");

        // Email сравнивается без учёта регистра и пробелов.
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateEmployee(
            new CreateEmployeeDTO("Пётр", "Петров", "", "  IVANOV@test.sus ",
                                  DbSeeder.DemoPassword, "")));

        Assert.Single(await service.GetAllAsync()); // создан только этот сотрудник
    }

    [Fact]
    public async Task DeleteEmployee_RemovesLoans_AndReturnsBookQuantityToStock()
    {
        using var db = CreateContext();
        var service = new AdminService(db);

        var employee = await service.CreateEmployee(new CreateEmployeeDTO(
            "Увольняемый", "Сотрудник", "", "fired@test.sus", DbSeeder.DemoPassword, ""));

        var book = db.Books.Add(new Books
        {
            Title = "Книга для проверки",
            Quantity = 5,
            Genre = db.Genres.Add(new Genres { Title = "Тестовый жанр" }).Entity,
            Author = db.Authors.Add(new Authors
            {
                FirstName = "Автор",
                LastName = "Авторов",
                BirthDate = new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            }).Entity,
        }).Entity;
        var client = db.Clients.Add(new Clients
        {
            FirstName = "Клиент",
            LastName = "Клиентович",
            PhoneNumber = "+7-900-000-00-01",
            Email = "reader@test.sus",
            HashedPassword = "hash",
        }).Entity;
        db.BookLoans.Add(new BookLoans
        {
            Book = book,
            Client = client,
            EmployeeId = employee.Id,
            Quantity = 2,
        });
        await db.SaveChangesAsync();

        await service.DeleteEmployee(employee.Id);

        // Сотрудник и все выданные им книги исчезли, количество вернулось на склад.
        Assert.DoesNotContain(await service.GetAllAsync(), e => e.Id == employee.Id);
        Assert.Empty(db.BookLoans.AsNoTracking().ToList());
        Assert.Equal(7u, db.Books.AsNoTracking().Single().Quantity);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteEmployee(9999));
    }
}

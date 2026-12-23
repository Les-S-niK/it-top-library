
using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Schemas;
using Security;

namespace Services;

public interface IAdminService
{
    public Task<List<EmployeeDto>> GetAllAsync();
    public Task<EmployeeDto> CreateEmployee(CreateEmployeeDTO dto);
    public Task DeleteEmployee(uint employeeId);
}

public class AdminService(LibraryContext db) : IAdminService
{
    public async Task<List<EmployeeDto>> GetAllAsync() =>
        await db.Employees.AsNoTracking()
            .OrderBy(empl => empl.LastName)
            .ThenBy(empl => empl.FirstName)
            .Select(empl => new EmployeeDto(empl.Id, empl.FirstName, empl.LastName,
                                            empl.PhoneNumber, empl.Email, empl.INN,
                                            empl.Role.ToString()))
            .ToListAsync();

    public async Task<EmployeeDto> CreateEmployee(CreateEmployeeDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Password))
            throw new ArgumentException("Email и пароль обязательны для заполнения.");

        if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
            throw new ArgumentException("Имя и фамилия обязательны для заполнения.");

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await db.Employees.AnyAsync(empl => empl.Email.ToLower() == email))
            throw new InvalidOperationException($"Сотрудник с email {dto.Email} уже существует.");

        var employee = new Employees
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            PhoneNumber = dto.PhoneNumber?.Trim() ?? "",
            Email = dto.Email.Trim(),
            HashedPassword = PasswordHasher.Hash(dto.Password),
            INN = dto.INN?.Trim() ?? "",
            Role = EmployeeRole.Employee,
        };

        db.Employees.Add(employee);
        await db.SaveChangesAsync();

        return new EmployeeDto(employee.Id, employee.FirstName, employee.LastName,
                               employee.PhoneNumber, employee.Email, employee.INN,
                               employee.Role.ToString());
    }

    public async Task DeleteEmployee(uint employeeId)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(empl => empl.Id == employeeId) ??
                       throw new KeyNotFoundException("Сотрудник не найден.");

        // Учебный проект: удаляем все записи о книгах, выданных этим сотрудником,
        // иначе FK в book_loans не позволит удалить сотрудника.
        // Количество возвращаем на склад — как при обычном возврате.
        var loans = await db.BookLoans.Include(loan => loan.Book)
                        .Where(loan => loan.EmployeeId == employeeId)
                        .ToListAsync();
        foreach (var loan in loans) loan.Book.Quantity += loan.Quantity;
        db.BookLoans.RemoveRange(loans);

        db.Employees.Remove(employee);
        await db.SaveChangesAsync();
    }
}

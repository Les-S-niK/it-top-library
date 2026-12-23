
using Database;
using Models;

namespace Services;

public interface IAdminService
{
    public Task ChangeEmployeeRole(uint employeeId, Models.EmployeeRole employeeRole);
    public Task DeleteEmployee(uint employeeId);
}

public class AdminService(LibraryContext db) : IAdminService
{
    public async Task ChangeEmployeeRole(uint employeeId, EmployeeRole employeeRole)
    {
        Employees? employee = db.Employees.FirstOrDefault(empl => empl.Id == employeeId);
        if (employee is null)
        {
            throw new ArgumentNullException("Can not find employee with provided ID");
        }
        employee.Role = employeeRole;
        await db.SaveChangesAsync();
    }

    public async Task DeleteEmployee(uint employeeId)

    {
        Employees? employee = db.Employees.FirstOrDefault(empl => empl.Id == employeeId);
        if (employee is null)
        {
            throw new ArgumentNullException("Can not find employee with provided ID");
        }
        db.Remove(employee);
        await db.SaveChangesAsync();
    }
}

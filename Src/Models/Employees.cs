
namespace Models;

public class Employees : BaseModel
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string HashedPassword { get; set; } = null!;
    public string INN { get; set; } = null!;
    public EmployeeRole Role { get; set; } = EmployeeRole.Employee;

    public ICollection<BookLoans> ApprovedLoans { get; set; } = new List<BookLoans>();
}

public enum EmployeeRole { Employee, Admin }

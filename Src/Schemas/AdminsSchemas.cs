namespace Schemas;

public record DeleteEmployeeDTO(uint Id);

public record CreateEmployeeDTO(string FirstName, string LastName, string PhoneNumber,
                                string Email, string Password, string INN);

public record EmployeeDto(uint Id, string FirstName, string LastName, string PhoneNumber,
                          string Email, string INN, string Role);

namespace Schemas;

public record DeleteEmployeeDTO(uint Id);
public record ChangeEmployeeRoleDTO(uint Id, Models.EmployeeRole newRole);

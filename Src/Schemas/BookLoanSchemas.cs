namespace Schemas;

public record BookLoanDto(uint Id, uint ClientId, string ClientName, uint BookId, string BookTitle,

                          uint Quantity, uint EmployeeId, string EmployeeName, DateTime IssuedAt,
                          DateTime? ReturnedAt);

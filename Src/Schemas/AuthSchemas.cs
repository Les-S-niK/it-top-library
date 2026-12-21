namespace Schemas;

public record LoginDto(string Email, string Password);

public record MeDto(uint Id, string ActorType, string Email, string FirstName, string LastName,
                    string? Role);

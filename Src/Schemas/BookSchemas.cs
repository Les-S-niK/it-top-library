namespace Schemas;

public record BookDto(uint Id, string Title, uint Quantity, uint GenreId, string Genre,
                      uint AuthorId, string Author);

public record BookWriteDto(string Title, uint Quantity, uint GenreId, uint AuthorId);

public record GenreDto(uint Id, string Title);
public record AuthorDto(uint Id, string FirstName, string LastName);

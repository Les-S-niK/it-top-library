using Models;

namespace Schemas;

public record BookRequestDto(uint Id, uint ClientId, string ClientName, uint BookId,
                             string BookTitle, uint Quantity, RequestStatus Status,
                             DateTime CreatedAt);

public record BookRequestCreateDto(uint BookId, uint Quantity);

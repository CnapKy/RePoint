namespace RePoint.Data;

public sealed record MaterialCatalogItem(int Id, string Code, string Name, string? Description, int ActivePointCount);

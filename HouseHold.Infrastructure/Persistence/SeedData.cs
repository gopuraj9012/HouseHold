using HouseHold.Domain.Entities;

namespace HouseHold.Infrastructure.Persistence;

public static class SeedData
{
    private static readonly DateTime Seeded = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly Category[] Categories =
    {
        new() { Id = Guid.Parse("8f1c2a10-0001-4c1e-9a10-000000000001"), Name = "Home repairs", Slug = "home-repairs", CreatedAt = Seeded },
        new() { Id = Guid.Parse("8f1c2a10-0001-4c1e-9a10-000000000002"), Name = "Cleaning", Slug = "cleaning", CreatedAt = Seeded },
        new() { Id = Guid.Parse("8f1c2a10-0001-4c1e-9a10-000000000003"), Name = "Delivery", Slug = "delivery", CreatedAt = Seeded },
        new() { Id = Guid.Parse("8f1c2a10-0001-4c1e-9a10-000000000004"), Name = "Landscaping", Slug = "landscaping", CreatedAt = Seeded },
        new() { Id = Guid.Parse("8f1c2a10-0001-4c1e-9a10-000000000005"), Name = "Furniture assembly", Slug = "furniture-assembly", CreatedAt = Seeded },
    };
}

using HouseHold.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    public record CategoryDto(Guid Id, string Name, string Slug, Guid? ParentId);

    [HttpGet]
    public async Task<IEnumerable<CategoryDto>> List() =>
        await db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.ParentId)).ToListAsync();
}

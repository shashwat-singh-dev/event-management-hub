using EventManagement.Application.Categories;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
    {
        return await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                EventCount = c.Events.Count(e => e.Status == EventStatus.Published)
            })
            .ToListAsync();
    }

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request)
    {
        var name = request.Name.Trim();

        if (await _db.Categories.AnyAsync(c => c.Name == name))
            throw new ConflictException("A category with this name already exists.");

        var category = new Category
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim()
        };

        _db.Categories.Add(category);
        await SaveAsync();

        return new CategoryDto { Id = category.Id, Name = category.Name, Description = category.Description, EventCount = 0 };
    }

    public async Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id)
                       ?? throw new NotFoundException("Category not found.");

        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
            throw new ConflictException("A category with this name already exists.");

        category.Name = name;
        category.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        await SaveAsync();

        var count = await _db.Events.CountAsync(e => e.CategoryId == id && e.Status == EventStatus.Published);
        return new CategoryDto { Id = category.Id, Name = category.Name, Description = category.Description, EventCount = count };
    }

    public async Task DeleteAsync(int id)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id)
                       ?? throw new NotFoundException("Category not found.");

        if (await _db.Events.AnyAsync(e => e.CategoryId == id))
            throw new ConflictException("This category still has events. Move or delete them first.");

        _db.Categories.Remove(category);
        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Most likely the unique index on Name (two people saving the same name at once).
            throw new ConflictException("The category could not be saved. The name may already exist.");
        }
    }
}

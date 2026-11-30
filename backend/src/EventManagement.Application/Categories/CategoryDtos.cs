using System.ComponentModel.DataAnnotations;

namespace EventManagement.Application.Categories;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Number of published events in this category.</summary>
    public int EventCount { get; set; }
}

public class SaveCategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

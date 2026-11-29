namespace EventManagement.Application.Categories;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync();
    Task<CategoryDto> CreateAsync(SaveCategoryRequest request);
    Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request);
    Task DeleteAsync(int id);
}

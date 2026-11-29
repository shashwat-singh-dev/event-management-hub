using EventManagement.Api.Authorization;
using EventManagement.Application.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories)
    {
        _categories = categories;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll()
    {
        return Ok(await _categories.GetAllAsync());
    }

    [HttpPost]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<CategoryDto>> Create(SaveCategoryRequest request)
    {
        var created = await _categories.CreateAsync(request);
        return Created($"/api/categories/{created.Id}", created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<ActionResult<CategoryDto>> Update(int id, SaveCategoryRequest request)
    {
        return Ok(await _categories.UpdateAsync(id, request));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleGroups.Managers)]
    public async Task<IActionResult> Delete(int id)
    {
        await _categories.DeleteAsync(id);
        return NoContent();
    }
}

using HandoraApplication.DTOs.Category_TagDTOs;
using HandoraApplication.IServices;
using HandoraDomain.Models.AppUser;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace HandoraApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ICategoryService categoryService, IFileService fileService) : ControllerBase
{
    private readonly ICategoryService _categoryService = categoryService;
    private readonly IFileService _fileService = fileService;

    public sealed class CreateCategoryRequest
    {
        [Required(ErrorMessage = "English name is required.")]
        [MaxLength(100)]
        public string NameEn { get; set; } = string.Empty;

        [Required(ErrorMessage = "Arabic name is required.")]
        [MaxLength(100)]
        public string NameAr { get; set; } = string.Empty;

        public Guid? ParentId { get; set; }
        public IFormFile? ImageFile { get; set; }
    }

    // GET /api/categories
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllCategories()
    {
        var result = await _categoryService.GetAllCategories();
        if (result.IsSuccess)
            return Ok(result.Data);
        return BadRequest(result.Errors);
    }

    // GET /api/categories/{id}
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetCategoryById(Guid id)
    {
        var result = await _categoryService.GetCategoryById(id);
        if (result.IsSuccess)
            return Ok(result.Data);
        return NotFound(result.Errors);
    }

    // GET /api/categories/{parentId}/subcategories
    [AllowAnonymous]
    [HttpGet("{parentId}/subcategories")]
    public async Task<IActionResult> GetSubCategories(Guid parentId)
    {
        var result = await _categoryService.GetSubCategories(parentId);
        if (result.IsSuccess)
            return Ok(result.Data);
        return BadRequest(result.Errors);
    }

    // POST /api/categories
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Seller}")]
    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromForm] CreateCategoryRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        string? imageUrl = null;
        if (request.ImageFile is not null && request.ImageFile.Length > 0)
        {
            imageUrl = await _fileService.UploadFileAsync(request.ImageFile, "categories");
        }

        var dto = new CreateCategoryDto
        {
            NameEn = request.NameEn.Trim(),
            NameAr = request.NameAr.Trim(),
            ImageUrl = imageUrl,
            ParentId = request.ParentId
        };

        var result = await _categoryService.CreateCategory(dto);
        if (!result.IsSuccess)
        {
            if (!string.IsNullOrEmpty(imageUrl))
            {
                try { await _fileService.DeleteFileAsync(imageUrl); } catch { /* ignore */ }
            }
            return BadRequest(result.Errors);
        }

        return CreatedAtAction(nameof(GetCategoryById), new { id = result.Data!.Id }, result.Data);
    }
}

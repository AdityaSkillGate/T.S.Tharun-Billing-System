using AdityaPos.Core.DTOs;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IFeatureAccessService? _featureAccessService;
    private readonly ICurrentUserService? _currentUserService;

    public ProductsController(
        IProductService productService,
        IFeatureAccessService? featureAccessService = null,
        ICurrentUserService? currentUserService = null)
    {
        _productService = productService ?? throw new ArgumentNullException(nameof(productService));
        _featureAccessService = featureAccessService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductListItemDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? brandId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (products, total) = await _productService.GetProductsAsync(search, categoryId, brandId, page, pageSize, cancellationToken);
        Response.Headers.Append("X-Total-Count", total.ToString());
        return Ok(products);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDetailDto>> GetProduct(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productService.GetProductByIdAsync(id, cancellationToken);
        if (product == null) return NotFound();
        return Ok(product);
    }

    [HttpGet("lookup")]
    public async Task<ActionResult<IEnumerable<ProductLookupDto>>> LookupProducts(
        [FromQuery] string? query = null,
        [FromQuery] string? search = null,
        [FromQuery] string? barcode = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var term = query ?? search ?? barcode;
        var results = await _productService.LookupProductsAsync(term, branchId, cancellationToken);
        return Ok(results);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDetailDto>> CreateProduct([FromBody] CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_featureAccessService != null && _currentUserService?.TenantId != null)
            {
                await _featureAccessService.EnsureEnabledAsync(_currentUserService.TenantId.Value, _currentUserService.BranchId, "product.create", cancellationToken);
            }
            var created = await _productService.CreateProductAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetProduct), new { id = created.Id }, created);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to create product", error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductDetailDto>> UpdateProduct(Guid id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_featureAccessService != null && _currentUserService?.TenantId != null)
            {
                await _featureAccessService.EnsureEnabledAsync(_currentUserService.TenantId.Value, _currentUserService.BranchId, "product.edit", cancellationToken);
            }
            var updated = await _productService.UpdateProductAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to update product", error = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_featureAccessService != null && _currentUserService?.TenantId != null)
            {
                await _featureAccessService.EnsureEnabledAsync(_currentUserService.TenantId.Value, _currentUserService.BranchId, "product.delete", cancellationToken);
            }
            var deleted = await _productService.DeleteProductAsync(id, cancellationToken);
            if (!deleted) return NotFound(new { message = "Product not found." });
            return Ok(new { message = "Product deleted successfully." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Requests;
using OrderIntakeService.Models.Responses;

namespace OrderIntakeService.Controllers;

/// <summary>
/// Handles product retrieval endpoints.
/// </summary>
[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepository;

    public ProductsController(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    /// <summary>
    /// Returns all products.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var products = await _productRepository.GetAllAsync();
        return Ok(products);
    }

    /// <summary>
    /// Returns a single product by ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product is null)
            return NotFound(new ErrorResponse { Message = $"Product '{id}' was not found." });

        return Ok(product);
    }

    /// <summary>
    /// Updates a product's price. Existing order lines keep their historical price.
    /// </summary>
    [HttpPut("{id}/price")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePrice(
        int id,
        [FromBody] UpdateProductPriceRequest request
    )
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product is null)
            return NotFound(new ErrorResponse { Message = $"Product '{id}' was not found." });

        await _productRepository.UpdatePriceAsync(id, request.Price);
        return NoContent();
    }
}

using Microsoft.AspNetCore.Mvc;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Responses;

namespace OrderIntakeService.Controllers;

/// <summary>
/// Handles customer retrieval endpoints.
/// </summary>
[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerRepository _customerRepository;

    public CustomersController(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    /// <summary>
    /// Returns all customers.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var customers = await _customerRepository.GetAllAsync();
        return Ok(customers);
    }

    /// <summary>
    /// Returns a single customer by ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var customer = await _customerRepository.GetByIdAsync(id);
        if (customer is null)
            return NotFound(new ErrorResponse { Message = $"Customer '{id}' was not found." });

        return Ok(customer);
    }
}

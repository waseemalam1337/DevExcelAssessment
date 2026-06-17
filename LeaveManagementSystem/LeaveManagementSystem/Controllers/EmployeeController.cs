using DataModel.TableModels;
using DTOs;
using DTOs.EmployeeDtos;
using Microsoft.AspNetCore.Mvc;
using Services.EmployeeServices;

namespace LeaveManagementSystem.Controllers;

/// <summary>
/// Manages employee records used for leave tracking.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    private readonly ILogger<EmployeeController> _logger;

    public EmployeeController(
        IEmployeeService employeeService,
        ILogger<EmployeeController> logger)
    {
        _employeeService = employeeService;
        _logger = logger;
    }

    /// <summary>Gets all employees.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<Employee>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<Employee>>>> GetAll()
    {
        try
        {
            var employees = (await _employeeService.GetAllAsync()).ToList();
            return Ok(ApiResponse<IEnumerable<Employee>>.Ok(
                employees,
                employees.Count == 0 ? "No employees found." : "Employees retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve employees.");
            return StatusCode(500, ApiResponse<IEnumerable<Employee>>.Fail(
                "An error occurred while retrieving employees.", ex.Message));
        }
    }

    /// <summary>Gets an employee by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<Employee>>> GetById(int id)
    {
        try
        {
            var employee = await _employeeService.GetByIdAsync(id);
            if (employee is null)
            {
                return NotFound(ApiResponse<Employee>.Fail($"Employee with id {id} was not found."));
            }

            return Ok(ApiResponse<Employee>.Ok(employee, "Employee retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve employee {EmployeeId}.", id);
            return StatusCode(500, ApiResponse<Employee>.Fail(
                "An error occurred while retrieving the employee.", ex.Message));
        }
    }

    /// <summary>
    /// Creates a new employee and seeds leave balances for all configured leave types.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<Employee>>> Create([FromBody] CreateEmployeeDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<Employee>());
        }

        try
        {
            var employee = await _employeeService.CreateAsync(dto);
            return CreatedAtAction(
                nameof(GetById),
                new { id = employee.Id },
                ApiResponse<Employee>.Ok(employee, "Employee created successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<Employee>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create employee.");
            return StatusCode(500, ApiResponse<Employee>.Fail(
                "An error occurred while creating the employee.", ex.Message));
        }
    }

    /// <summary>Updates an existing employee.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<Employee>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<Employee>>> Update(int id, [FromBody] UpdateEmployeeDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<Employee>());
        }

        try
        {
            var employee = await _employeeService.UpdateAsync(id, dto);
            if (employee is null)
            {
                return NotFound(ApiResponse<Employee>.Fail($"Employee with id {id} was not found."));
            }

            return Ok(ApiResponse<Employee>.Ok(employee, "Employee updated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<Employee>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update employee {EmployeeId}.", id);
            return StatusCode(500, ApiResponse<Employee>.Fail(
                "An error occurred while updating the employee.", ex.Message));
        }
    }

    /// <summary>Deletes an employee and related leave records.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id)
    {
        try
        {
            var deleted = await _employeeService.DeleteAsync(id);
            if (!deleted)
            {
                return NotFound(ApiResponse<object>.Fail($"Employee with id {id} was not found."));
            }

            return Ok(ApiResponse<object>.Ok(new { id }, "Employee deleted successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete employee {EmployeeId}.", id);
            return StatusCode(500, ApiResponse<object>.Fail(
                "An error occurred while deleting the employee.", ex.Message));
        }
    }

    private ApiResponse<T> ValidationFail<T>() =>
        ApiResponse<T>.Fail(
            "Validation failed.",
            string.Join("; ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)));
}

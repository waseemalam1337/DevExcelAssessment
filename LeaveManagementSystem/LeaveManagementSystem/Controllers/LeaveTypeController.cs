using DataModel.TableModels;
using DTOs;
using DTOs.LeaveTypeDtos;
using Microsoft.AspNetCore.Mvc;
using Services.LeaveTypeServices;

namespace LeaveManagementSystem.Controllers;

/// <summary>
/// HR leave type configuration (name, default days, accrual settings).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class LeaveTypeController : ControllerBase
{
    private readonly ILeaveTypeService _leaveTypeService;
    private readonly ILogger<LeaveTypeController> _logger;

    public LeaveTypeController(
        ILeaveTypeService leaveTypeService,
        ILogger<LeaveTypeController> logger)
    {
        _leaveTypeService = leaveTypeService;
        _logger = logger;
    }

    /// <summary>Lists all configured leave types.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LeaveType>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<LeaveType>>>> GetAll()
    {
        try
        {
            var leaveTypes = (await _leaveTypeService.GetAllAsync()).ToList();
            return Ok(ApiResponse<IEnumerable<LeaveType>>.Ok(
                leaveTypes,
                leaveTypes.Count == 0 ? "No leave types found." : "Leave types retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve leave types.");
            return StatusCode(500, ApiResponse<IEnumerable<LeaveType>>.Fail(
                "An error occurred while retrieving leave types.", ex.Message));
        }
    }

    /// <summary>Gets a leave type by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveType>>> GetById(int id)
    {
        try
        {
            var leaveType = await _leaveTypeService.GetByIdAsync(id);
            if (leaveType is null)
            {
                return NotFound(ApiResponse<LeaveType>.Fail($"Leave type with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveType>.Ok(leaveType, "Leave type retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve leave type {LeaveTypeId}.", id);
            return StatusCode(500, ApiResponse<LeaveType>.Fail(
                "An error occurred while retrieving the leave type.", ex.Message));
        }
    }

    /// <summary>Creates a leave type and seeds balances for all existing employees.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<LeaveType>>> Create([FromBody] CreateLeaveTypeDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<LeaveType>());
        }

        try
        {
            var leaveType = await _leaveTypeService.CreateAsync(dto);
            return CreatedAtAction(
                nameof(GetById),
                new { id = leaveType.Id },
                ApiResponse<LeaveType>.Ok(leaveType, "Leave type created successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveType>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create leave type.");
            return StatusCode(500, ApiResponse<LeaveType>.Fail(
                "An error occurred while creating the leave type.", ex.Message));
        }
    }

    /// <summary>Updates an existing leave type.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<LeaveType>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveType>>> Update(int id, [FromBody] UpdateLeaveTypeDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<LeaveType>());
        }

        try
        {
            var leaveType = await _leaveTypeService.UpdateAsync(id, dto);
            if (leaveType is null)
            {
                return NotFound(ApiResponse<LeaveType>.Fail($"Leave type with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveType>.Ok(leaveType, "Leave type updated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveType>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update leave type {LeaveTypeId}.", id);
            return StatusCode(500, ApiResponse<LeaveType>.Fail(
                "An error occurred while updating the leave type.", ex.Message));
        }
    }

    /// <summary>Deletes a leave type when it is not linked to balances or requests.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id)
    {
        try
        {
            var deleted = await _leaveTypeService.DeleteAsync(id);
            if (!deleted)
            {
                return NotFound(ApiResponse<object>.Fail($"Leave type with id {id} was not found."));
            }

            return Ok(ApiResponse<object>.Ok(new { id }, "Leave type deleted successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete leave type {LeaveTypeId}.", id);
            return StatusCode(500, ApiResponse<object>.Fail(
                "An error occurred while deleting the leave type.", ex.Message));
        }
    }

    private ApiResponse<T> ValidationFail<T>() =>
        ApiResponse<T>.Fail(
            "Validation failed.",
            string.Join("; ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)));
}

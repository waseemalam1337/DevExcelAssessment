using DataModel.TableModels;
using DTOs;
using Microsoft.AspNetCore.Mvc;
using Services.LeaveBalanceServices;

namespace LeaveManagementSystem.Controllers;

/// <summary>
/// Read leave balances per employee, with accrued leave synced on read.
/// </summary>
[ApiController]
[Route("api/leavebalances")]
[Produces("application/json")]
public class LeaveBalancesController : ControllerBase
{
    private readonly ILeaveBalanceService _leaveBalanceService;
    private readonly ILogger<LeaveBalancesController> _logger;

    public LeaveBalancesController(
        ILeaveBalanceService leaveBalanceService,
        ILogger<LeaveBalancesController> logger)
    {
        _leaveBalanceService = leaveBalanceService;
        _logger = logger;
    }

    /// <summary>Gets all leave balances for an employee.</summary>
    [HttpGet("{employeeId:int}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LeaveBalance>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LeaveBalance>>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IEnumerable<LeaveBalance>>>> GetByEmployeeId(int employeeId)
    {
        try
        {
            var leaveBalances = (await _leaveBalanceService.GetByEmployeeIdAsync(employeeId)).ToList();
            return Ok(ApiResponse<IEnumerable<LeaveBalance>>.Ok(
                leaveBalances,
                leaveBalances.Count == 0
                    ? "No leave balances found for this employee."
                    : "Leave balances retrieved successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<IEnumerable<LeaveBalance>>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve leave balances for employee {EmployeeId}.", employeeId);
            return StatusCode(500, ApiResponse<IEnumerable<LeaveBalance>>.Fail(
                "An error occurred while retrieving leave balances.", ex.Message));
        }
    }

    /// <summary>Gets a specific leave balance for an employee and leave type.</summary>
    [HttpGet("{employeeId:int}/{leaveTypeId:int}")]
    [ProducesResponseType(typeof(ApiResponse<LeaveBalance>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveBalance>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveBalance>>> GetByEmployeeAndLeaveType(
        int employeeId,
        int leaveTypeId)
    {
        try
        {
            var leaveBalance = await _leaveBalanceService
                .GetByEmployeeAndLeaveTypeAsync(employeeId, leaveTypeId);

            if (leaveBalance is null)
            {
                return NotFound(ApiResponse<LeaveBalance>.Fail(
                    $"No leave balance found for employee {employeeId} and leave type {leaveTypeId}."));
            }

            return Ok(ApiResponse<LeaveBalance>.Ok(leaveBalance, "Leave balance retrieved successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<LeaveBalance>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to retrieve leave balance for employee {EmployeeId} and leave type {LeaveTypeId}.",
                employeeId,
                leaveTypeId);
            return StatusCode(500, ApiResponse<LeaveBalance>.Fail(
                "An error occurred while retrieving the leave balance.", ex.Message));
        }
    }
}

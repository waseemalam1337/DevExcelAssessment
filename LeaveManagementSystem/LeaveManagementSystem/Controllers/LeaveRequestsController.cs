using DataModel.TableModels;
using DTOs;
using DTOs.LeaveRequestDtos;
using Microsoft.AspNetCore.Mvc;
using Services.LeaveRequestServices;

namespace LeaveManagementSystem.Controllers;

/// <summary>
/// Leave request workflow: submit, approve/reject, cancel, bulk actions, and CSV export.
/// </summary>
[ApiController]
[Route("api/leaverequests")]
[Produces("application/json")]
public class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _leaveRequestService;
    private readonly ILogger<LeaveRequestsController> _logger;

    public LeaveRequestsController(
        ILeaveRequestService leaveRequestService,
        ILogger<LeaveRequestsController> logger)
    {
        _leaveRequestService = leaveRequestService;
        _logger = logger;
    }

    /// <summary>
    /// Lists leave requests with optional filters (status, leave type, date range) and sorting.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LeaveRequest>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<LeaveRequest>>>> GetAll(
        [FromQuery] LeaveRequestFilterDto filter)
    {
        try
        {
            var leaveRequests = (await _leaveRequestService.GetAllAsync(filter)).ToList();
            return Ok(ApiResponse<IEnumerable<LeaveRequest>>.Ok(
                leaveRequests,
                leaveRequests.Count == 0
                    ? "No leave requests found."
                    : "Leave requests retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve leave requests.");
            return StatusCode(500, ApiResponse<IEnumerable<LeaveRequest>>.Fail(
                "An error occurred while retrieving leave requests.", ex.Message));
        }
    }

    /// <summary>Lists pending leave requests awaiting approval.</summary>
    [HttpGet("pending")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LeaveRequest>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<LeaveRequest>>>> GetPending()
    {
        try
        {
            var leaveRequests = (await _leaveRequestService.GetPendingAsync()).ToList();
            return Ok(ApiResponse<IEnumerable<LeaveRequest>>.Ok(
                leaveRequests,
                leaveRequests.Count == 0
                    ? "No pending leave requests found."
                    : "Pending leave requests retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve pending leave requests.");
            return StatusCode(500, ApiResponse<IEnumerable<LeaveRequest>>.Fail(
                "An error occurred while retrieving pending leave requests.", ex.Message));
        }
    }

    /// <summary>
    /// Calculates working days for a date range (weekends excluded).
    /// </summary>
    [HttpPost("calculate-days")]
    [ProducesResponseType(typeof(ApiResponse<CalculateLeaveDaysResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CalculateLeaveDaysResultDto>), StatusCodes.Status400BadRequest)]
    public ActionResult<ApiResponse<CalculateLeaveDaysResultDto>> CalculateDays(
        [FromBody] CalculateLeaveDaysDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<CalculateLeaveDaysResultDto>());
        }

        try
        {
            var result = _leaveRequestService.CalculateDays(dto);
            return Ok(ApiResponse<CalculateLeaveDaysResultDto>.Ok(
                result,
                $"Calculated {result.DaysRequested} working day(s)."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<CalculateLeaveDaysResultDto>.Fail(ex.Message));
        }
    }

    /// <summary>Downloads leave request history as CSV.</summary>
    [HttpGet("export")]
    [Produces("text/csv")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Export([FromQuery] LeaveRequestFilterDto filter)
    {
        try
        {
            var csvBytes = await _leaveRequestService.ExportAsync(filter);
            var fileName = $"leave-requests-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
            return File(csvBytes, "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export leave requests.");
            return StatusCode(500, ApiResponse<object>.Fail(
                "An error occurred while exporting leave requests.", ex.Message));
        }
    }

    /// <summary>Gets a leave request by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveRequest>>> GetById(int id)
    {
        try
        {
            var leaveRequest = await _leaveRequestService.GetByIdAsync(id);
            if (leaveRequest is null)
            {
                return NotFound(ApiResponse<LeaveRequest>.Fail($"Leave request with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveRequest>.Ok(leaveRequest, "Leave request retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve leave request {LeaveRequestId}.", id);
            return StatusCode(500, ApiResponse<LeaveRequest>.Fail(
                "An error occurred while retrieving the leave request.", ex.Message));
        }
    }

    /// <summary>
    /// Submits a new leave request. Days are auto-calculated when DaysRequested is omitted.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<LeaveRequest>>> Create([FromBody] CreateLeaveRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<LeaveRequest>());
        }

        try
        {
            var leaveRequest = await _leaveRequestService.CreateAsync(dto);
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<LeaveRequest>.Ok(leaveRequest, "Leave request submitted successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveRequest>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create leave request.");
            return StatusCode(500, ApiResponse<LeaveRequest>.Fail(
                "An error occurred while creating the leave request.", ex.Message));
        }
    }

    /// <summary>Approves multiple pending leave requests in one operation.</summary>
    [HttpPut("bulk-approve")]
    [ProducesResponseType(typeof(ApiResponse<BulkOperationResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BulkOperationResultDto>>> BulkApprove(
        [FromBody] BulkLeaveRequestIdsDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<BulkOperationResultDto>());
        }

        try
        {
            var result = await _leaveRequestService.BulkApproveAsync(dto);
            return Ok(ApiResponse<BulkOperationResultDto>.Ok(
                result,
                $"Bulk approve completed. Succeeded: {result.Succeeded}, Failed: {result.Failed}."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to bulk approve leave requests.");
            return StatusCode(500, ApiResponse<BulkOperationResultDto>.Fail(
                "An error occurred while bulk approving leave requests.", ex.Message));
        }
    }

    /// <summary>Rejects multiple leave requests with a shared rejection reason.</summary>
    [HttpPut("bulk-reject")]
    [ProducesResponseType(typeof(ApiResponse<BulkOperationResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BulkOperationResultDto>>> BulkReject(
        [FromBody] BulkRejectLeaveRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<BulkOperationResultDto>());
        }

        try
        {
            var result = await _leaveRequestService.BulkRejectAsync(dto);
            return Ok(ApiResponse<BulkOperationResultDto>.Ok(
                result,
                $"Bulk reject completed. Succeeded: {result.Succeeded}, Failed: {result.Failed}."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to bulk reject leave requests.");
            return StatusCode(500, ApiResponse<BulkOperationResultDto>.Fail(
                "An error occurred while bulk rejecting leave requests.", ex.Message));
        }
    }

    [HttpPut("{id:int}/approve")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveRequest>>> Approve(int id)
    {
        try
        {
            var leaveRequest = await _leaveRequestService.ApproveAsync(id);
            if (leaveRequest is null)
            {
                return NotFound(ApiResponse<LeaveRequest>.Fail($"Leave request with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveRequest>.Ok(leaveRequest, "Leave request approved successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveRequest>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to approve leave request {LeaveRequestId}.", id);
            return StatusCode(500, ApiResponse<LeaveRequest>.Fail(
                "An error occurred while approving the leave request.", ex.Message));
        }
    }

    [HttpPut("{id:int}/reject")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveRequest>>> Reject(int id, [FromBody] RejectLeaveRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<LeaveRequest>());
        }

        try
        {
            var leaveRequest = await _leaveRequestService.RejectAsync(id, dto);
            if (leaveRequest is null)
            {
                return NotFound(ApiResponse<LeaveRequest>.Fail($"Leave request with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveRequest>.Ok(leaveRequest, "Leave request rejected successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveRequest>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reject leave request {LeaveRequestId}.", id);
            return StatusCode(500, ApiResponse<LeaveRequest>.Fail(
                "An error occurred while rejecting the leave request.", ex.Message));
        }
    }

    [HttpPut("{id:int}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequest>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveRequest>>> Cancel(int id)
    {
        try
        {
            var leaveRequest = await _leaveRequestService.CancelAsync(id);
            if (leaveRequest is null)
            {
                return NotFound(ApiResponse<LeaveRequest>.Fail($"Leave request with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveRequest>.Ok(leaveRequest, "Leave request cancelled successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveRequest>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel leave request {LeaveRequestId}.", id);
            return StatusCode(500, ApiResponse<LeaveRequest>.Fail(
                "An error occurred while cancelling the leave request.", ex.Message));
        }
    }

    private ApiResponse<T> ValidationFail<T>() =>
        ApiResponse<T>.Fail(
            "Validation failed.",
            string.Join("; ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)));
}

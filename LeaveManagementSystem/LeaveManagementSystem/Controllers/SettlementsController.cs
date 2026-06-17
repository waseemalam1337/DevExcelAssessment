using DataModel.TableModels;
using DTOs;
using DTOs.SettlementDtos;
using Microsoft.AspNetCore.Mvc;
using Services.SettlementServices;

namespace LeaveManagementSystem.Controllers;

/// <summary>
/// Manual leave balance adjustments and settlement history.
/// </summary>
[ApiController]
[Route("api/settlements")]
[Produces("application/json")]
public class SettlementsController : ControllerBase
{
    private readonly ISettlementService _settlementService;
    private readonly ILogger<SettlementsController> _logger;

    public SettlementsController(
        ISettlementService settlementService,
        ILogger<SettlementsController> logger)
    {
        _settlementService = settlementService;
        _logger = logger;
    }

    /// <summary>Lists all persisted leave settlements.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LeaveSettlement>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<LeaveSettlement>>>> GetAll()
    {
        try
        {
            var settlements = (await _settlementService.GetAllAsync()).ToList();
            return Ok(ApiResponse<IEnumerable<LeaveSettlement>>.Ok(
                settlements,
                settlements.Count == 0 ? "No settlements found." : "Settlements retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve settlements.");
            return StatusCode(500, ApiResponse<IEnumerable<LeaveSettlement>>.Fail(
                "An error occurred while retrieving settlements.", ex.Message));
        }
    }

    /// <summary>In-memory settlement audit log (demo).</summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SettlementHistoryEntryDto>>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<IReadOnlyList<SettlementHistoryEntryDto>>> GetHistory()
    {
        var history = _settlementService.GetHistory();
        return Ok(ApiResponse<IReadOnlyList<SettlementHistoryEntryDto>>.Ok(
            history,
            history.Count == 0 ? "No settlement history logged yet." : "Settlement history retrieved successfully."));
    }

    /// <summary>Gets a settlement record by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<LeaveSettlement>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LeaveSettlement>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveSettlement>>> GetById(int id)
    {
        try
        {
            var settlement = await _settlementService.GetByIdAsync(id);
            if (settlement is null)
            {
                return NotFound(ApiResponse<LeaveSettlement>.Fail($"Settlement with id {id} was not found."));
            }

            return Ok(ApiResponse<LeaveSettlement>.Ok(settlement, "Settlement retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve settlement {SettlementId}.", id);
            return StatusCode(500, ApiResponse<LeaveSettlement>.Fail(
                "An error occurred while retrieving the settlement.", ex.Message));
        }
    }

    /// <summary>
    /// Creates a manual balance adjustment (e.g. annual vacation reset).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<LeaveSettlement>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<LeaveSettlement>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<LeaveSettlement>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<LeaveSettlement>>> Create([FromBody] CreateSettlementDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ValidationFail<LeaveSettlement>());
        }

        try
        {
            var settlement = await _settlementService.CreateAsync(dto);
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<LeaveSettlement>.Ok(settlement, "Settlement created successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<LeaveSettlement>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<LeaveSettlement>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create settlement.");
            return StatusCode(500, ApiResponse<LeaveSettlement>.Fail(
                "An error occurred while creating the settlement.", ex.Message));
        }
    }

    private ApiResponse<T> ValidationFail<T>() =>
        ApiResponse<T>.Fail(
            "Validation failed.",
            string.Join("; ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)));
}

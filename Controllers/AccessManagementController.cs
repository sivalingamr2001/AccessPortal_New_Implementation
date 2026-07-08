using global::Server.Interfaces;
﻿using global::Server.Interfaces;
using global::Server.Models;
using Microsoft.AspNetCore.Mvc;

namespace Server.Controllers;

/// <summary>
/// REST API controller for access request lifecycle management.
/// All endpoints are async, produce structured JSON, and handle errors consistently.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AccessManagementController : ControllerBase
{
    private readonly IAccessManagementService _service;
    private readonly ILogger<AccessManagementController> _logger;

    public AccessManagementController(IAccessManagementService service, ILogger<AccessManagementController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  GET
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Get all user portal profiles with role and location info.
    /// </summary>
    [HttpGet("users/profiles")]
    [ProducesResponseType(typeof(IEnumerable<UserPortalProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserPortalProfiles(CancellationToken ct)
    {
        var profiles = await _service.GetUserPortalProfilesAsync(ct);
        return Ok(profiles);
    }

    /// <summary>
    /// Get all active access workflows with full join data.
    /// </summary>
    [HttpGet("workflows")]
    [ProducesResponseType(typeof(IEnumerable<AccessWorkflowDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllWorkflows(CancellationToken ct)
    {
        var workflows = await _service.GetAllActiveAccessWorkflowsAsync(ct);
        return Ok(workflows);
    }

    /// <summary>
    /// Get a specific access workflow by request ID.
    /// </summary>
    [HttpGet("workflows/{requestId:int}")]
    [ProducesResponseType(typeof(AccessWorkflowDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWorkflowByRequestId(int requestId, CancellationToken ct)
    {
        var workflow = await _service.GetAccessWorkflowByRequestIdAsync(requestId, ct);
        if (workflow is null)
            return NotFound(new { Message = $"Access workflow with RequestId {requestId} not found." });

        return Ok(workflow);
    }

    /// <summary>
    /// Get all audit logs.
    /// </summary>
    [HttpGet("audits")]
    [ProducesResponseType(typeof(IEnumerable<AccessRequestAuditDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAudits(CancellationToken ct)
    {
        var audits = await _service.GetAllAuditsAsync(ct);
        return Ok(audits);
    }

    /// <summary>
    /// Get audit logs for a specific request.
    /// </summary>
    [HttpGet("audits/request/{requestId:int}")]
    [ProducesResponseType(typeof(IEnumerable<AccessRequestAuditDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditsByRequestId(int requestId, CancellationToken ct)
    {
        var audits = await _service.GetAuditsByRequestIdAsync(requestId, ct);
        return Ok(audits);
    }

    /// <summary>
    /// Get paged access workflows.
    /// </summary>
    [HttpGet("workflows/paged")]
    [ProducesResponseType(typeof(PagedResponseDto<AccessWorkflowDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPagedWorkflows([FromQuery] PagedRequestDto request, CancellationToken ct)
    {
        var result = await _service.GetPagedAccessWorkflowsAsync(request.PageNumber, request.PageSize, ct);
        return Ok(result);
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  POST
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Create a new access request.
    /// </summary>
    [HttpPost("requests")]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccessRequest([FromBody] CreateAccessRequestDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var id = await _service.CreateAccessRequestAsync(dto, ct);
        return CreatedAtAction(
            nameof(GetWorkflowByRequestId),
            new { requestId = id },
            new { Id = id, Message = "Access request created successfully." });
    }

    /// <summary>
    /// Create a new access request with multiple items in a single transaction.
    /// </summary>
    [HttpPost("requests/with-items")]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccessRequestWithItems(
        [FromBody] CreateAccessRequestWithItemsRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var id = await _service.CreateAccessRequestWithItemsAsync(request.Request, request.Items, ct);
        return CreatedAtAction(
            nameof(GetWorkflowByRequestId),
            new { requestId = id },
            new { Id = id, Message = "Access request with items created successfully." });
    }

    /// <summary>
    /// Create a standalone access item.
    /// </summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccessItem([FromBody] CreateAccessItemDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var id = await _service.CreateAccessItemAsync(dto, ct);
        return Ok(new { Id = id, Message = "Access item created successfully." });
    }

    /// <summary>
    /// Create a new approval record.
    /// </summary>
    [HttpPost("approvals")]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateApproval([FromBody] CreateAccessApprovalDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        var id = await _service.CreateAccessApprovalAsync(dto, ct);
        return Created("", new { Id = id, Message = "Approval created." });
    }

    /// <summary>
    /// Create an audit log entry.
    /// </summary>
    [HttpPost("audits")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAudit([FromBody] CreateAuditDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        await _service.CreateAuditAsync(dto, ct);
        return Created("", new { Message = "Audit log created successfully." });
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  PUT
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Update access request status.
    /// </summary>
    [HttpPut("requests/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRequestStatus([FromBody] UpdateAccessRequestStatusDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            await _service.UpdateAccessRequestStatusAsync(dto, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { ex.Message });
        }
    }

    /// <summary>
    /// Update access item status (approval, expiry, rejection).
    /// </summary>
    [HttpPut("items/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateItemStatus([FromBody] UpdateAccessItemStatusDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            await _service.UpdateAccessItemStatusAsync(dto, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { ex.Message });
        }
    }

    /// <summary>
    /// Update access approval record.
    /// </summary>
    [HttpPut("approvals")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateApproval([FromBody] UpdateAccessApprovalDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            await _service.UpdateAccessApprovalAsync(dto, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { ex.Message });
        }
    }

    /// <summary>
    /// Mark an audit log as read.
    /// </summary>
    [HttpPut("audits/{auditId:int}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAuditAsRead(int auditId, [FromBody] ModifiedByRequest body, CancellationToken ct)
    {
        try
        {
            await _service.MarkAuditAsReadAsync(auditId, body.ModifiedBy, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { ex.Message });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  DELETE
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Soft-delete an access item.
    /// </summary>
    [HttpDelete("items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SoftDeleteItem(int itemId, [FromBody] ModifiedByRequest body, CancellationToken ct)
    {
        try
        {
            await _service.SoftDeleteAccessItemAsync(itemId, body.ModifiedBy, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { ex.Message });
        }
    }

    /// <summary>
    /// Soft-delete an access request and all its items.
    /// </summary>
    [HttpDelete("requests/{requestId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SoftDeleteRequest(int requestId, [FromBody] ModifiedByRequest body, CancellationToken ct)
    {
        try
        {
            await _service.SoftDeleteAccessRequestAsync(requestId, body.ModifiedBy, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { ex.Message });
        }
    }
}

// ── Composite Request DTOs ────────────────────────────────────────────────

public record CreateAccessRequestWithItemsRequest(
    CreateAccessRequestDto Request,
    List<CreateAccessItemDto> Items
);

public record ModifiedByRequest(string ModifiedBy);

public record CreateAccessApprovalDto(
    int AccessRequestId,
    int AccessItemId,
    int ApproverId,
    int ApprovalStatus,
    string ApprovalLevel,
    string Comments,
    string CreatedBy
);
﻿using global::Server.Interfaces;
using global::Server.Models;
using global::Server.Utilities;
using System.Data;

namespace Server.Services;

/// <summary>
/// Production implementation of <see cref="IAccessManagementService"/>.
/// Delegates all database operations to <see cref="IDynamicQueryExecutor"/>
/// with full transaction support, parameterized queries, and structured logging.
/// </summary>
public sealed class AccessManagementService : IAccessManagementService
{
    private readonly IDynamicQueryExecutor _executor;
    private readonly ILogger<AccessManagementService> _logger;

    public AccessManagementService(IDynamicQueryExecutor executor, ILogger<AccessManagementService> logger)
    {
        _executor = executor ?? throw new ArgumentNullException(nameof(executor));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  SELECT
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<IEnumerable<UserPortalProfileDto>> GetUserPortalProfilesAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Fetching all user portal profiles");
        return await _executor.QueryAsync<UserPortalProfileDto>(Queries.GetUserPortalProfiles, cancellationToken: ct);
    }

    public async Task<IEnumerable<AccessWorkflowDto>> GetAllActiveAccessWorkflowsAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Fetching all active access workflows");
        return await _executor.QueryAsync<AccessWorkflowDto>(Queries.GetActiveAccessWorkflowDetails, cancellationToken: ct);
    }

    public async Task<AccessWorkflowDto?> GetAccessWorkflowByRequestIdAsync(int requestId, CancellationToken ct = default)
    {
        _logger.LogInformation("Fetching access workflow for RequestId: {RequestId}", requestId);
        return await _executor.QueryFirstOrDefaultAsync<AccessWorkflowDto>(
            Queries.GetAccessWorkflowByRequestId,
            new { RequestId = requestId },
            cancellationToken: ct);
    }

    public async Task<IEnumerable<AccessRequestAuditDto>> GetAllAuditsAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Fetching all audit logs");
        return await _executor.QueryAsync<AccessRequestAuditDto>(Queries.GetAccessRequestAudits, cancellationToken: ct);
    }

    public async Task<IEnumerable<AccessRequestAuditDto>> GetAuditsByRequestIdAsync(int requestId, CancellationToken ct = default)
    {
        _logger.LogInformation("Fetching audits for RequestId: {RequestId}", requestId);
        return await _executor.QueryAsync<AccessRequestAuditDto>(
            Queries.GetAccessRequestAuditsByRequestId,
            new { AccessRequestId = requestId },
            cancellationToken: ct);
    }

    public async Task<PagedResponseDto<AccessWorkflowDto>> GetPagedAccessWorkflowsAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var offset = (pageNumber - 1) * pageSize;

        _logger.LogInformation("Fetching paged access workflows: Page {Page}, Size {Size}", pageNumber, pageSize);

        var (data, total) = await _executor.QueryPagedAsync<AccessWorkflowDto>(
            Queries.GetAccessRequestsPagedData,
            Queries.GetAccessRequestsPagedCount,
            new { Offset = offset, PageSize = pageSize },
            cancellationToken: ct);

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponseDto<AccessWorkflowDto>(data, total, pageNumber, pageSize, totalPages);
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  INSERT
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<int> CreateAccessRequestAsync(CreateAccessRequestDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Creating access request for UserId: {UserId}", dto.UserId);

        var id = await _executor.InsertAsync<int>(Queries.InsertAccessRequest, new
        {
            dto.UserId,
            dto.ReqTo,
            dto.IsAgreed,
            dto.ITSRNo,
            dto.CurrentStatus,
            dto.CurrentApproverId,
            dto.CreatedBy
        }, cancellationToken: ct);

        _logger.LogInformation("Created access request with Id: {Id}", id);
        return id;
    }

    public async Task<int> CreateAccessItemAsync(CreateAccessItemDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Creating access item for RequestId: {RequestId}", dto.AccessRequestId);

        var id = await _executor.InsertAsync<int>(Queries.InsertAccessItem, new
        {
            dto.AccessRequestId,
            dto.TicketNumber,
            dto.Status,
            dto.FolderPath,
            dto.AccessType,
            dto.ConfirmAccessType,
            dto.Reason,
            dto.CreatedBy
        }, cancellationToken: ct);

        _logger.LogInformation("Created access item with Id: {Id}", id);
        return id;
    }

    public async Task<int> CreateAccessApprovalAsync(CreateAccessApprovalDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Creating approval for ItemId: {ItemId}", dto.AccessItemId);

        return await _executor.InsertAsync<int>(Queries.InsertAccessApproval, new
        {
            dto.AccessRequestId,
            dto.AccessItemId,
            dto.ApproverId,
            dto.ApprovalStatus,
            dto.ApprovalLevel,
            dto.Comments,
            dto.CreatedBy
        }, cancellationToken: ct);
    }


    public async Task<int> CreateAccessRequestWithItemsAsync(
        CreateAccessRequestDto requestDto,
        IEnumerable<CreateAccessItemDto> items,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Creating access request with {Count} items for UserId: {UserId}",
            items.Count(), requestDto.UserId);

        return await _executor.ExecuteInTransactionAsync(async (tx) =>
        {
            // 1. Create the request
            var requestId = await _executor.InsertAsync<int>(Queries.InsertAccessRequest, new
            {
                requestDto.UserId,
                requestDto.ReqTo,
                requestDto.IsAgreed,
                requestDto.ITSRNo,
                requestDto.CurrentStatus,
                requestDto.CurrentApproverId,
                requestDto.CreatedBy
            }, transaction: tx, cancellationToken: ct);

            // 2. Create all items
            foreach (var item in items)
            {
                var itemId = await _executor.InsertAsync<int>(Queries.InsertAccessItem, new
                {
                    AccessRequestId = requestId,
                    item.TicketNumber,
                    item.Status,
                    item.FolderPath,
                    item.AccessType,
                    item.ConfirmAccessType,
                    item.Reason,
                    item.CreatedBy
                }, transaction: tx, cancellationToken: ct);

                await _executor.ExecuteAsync(Queries.InsertAccessApproval, new
                {
                    AccessRequestId = requestId,
                    AccessItemId = itemId,
                    ApproverId = requestDto.CurrentApproverId ?? 0,   // pending approver. Default to 0 if null.
                    ApprovalStatus = 0,                          // 0 = Pending
                    ApprovalLevel = "HOD",
                    Comments = string.Empty,                     // column is NOT NULL
                    item.CreatedBy
                }, transaction: tx, cancellationToken: ct);
            }

            // 3. Audit log
            await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
            {
                AccessRequestId = requestId,
                AccessItemId = (int?)null,
                AccessApprovalId = (int?)null,
                EventType = "RequestCreated",
                Message = $"Access request created with {items.Count()} items",
                RecipientUserId = int.TryParse(requestDto.ReqTo, out var recipientId) ? recipientId : 0,
                RecipientName = "HOD", // A more specific name would require another lookup
                RecipientRole = "HOD",
                ActorUserId = requestDto.UserId,
                TicketNumber = requestDto.ITSRNo,
                CreatedBy = requestDto.CreatedBy
            }, transaction: tx, cancellationToken: ct);

            return requestId;
        }, cancellationToken: ct);
    }

    public async Task CreateAuditAsync(CreateAuditDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Creating audit log for RequestId: {RequestId}", dto.AccessRequestId);

        await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
        {
            dto.AccessRequestId,
            dto.AccessItemId,
            dto.AccessApprovalId,
            dto.EventType,
            dto.Message,
            dto.RecipientUserId,
            dto.RecipientName,
            dto.RecipientRole,
            dto.ActorUserId,
            dto.TicketNumber,
            dto.CreatedBy
        }, cancellationToken: ct);
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  UPDATE
    // ═══════════════════════════════════════════════════════════════════════

    public async Task UpdateAccessRequestStatusAsync(UpdateAccessRequestStatusDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Updating access request {Id} status to {Status}", dto.Id, dto.CurrentStatus);

        var affected = await _executor.ExecuteAsync(Queries.UpdateAccessRequestStatus, new
        {
            dto.Id,
            dto.CurrentStatus,
            dto.CurrentApproverId,
            dto.ModifiedBy
        }, cancellationToken: ct);

        if (affected == 0)
            throw new InvalidOperationException($"Access request {dto.Id} not found or no changes made.");
    }

    public async Task UpdateAccessItemStatusAsync(UpdateAccessItemStatusDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Updating access item {Id} status to {Status}", dto.Id, dto.Status);

        var affected = await _executor.ExecuteAsync(Queries.UpdateAccessItemStatus, new
        {
            dto.Id,
            dto.Status,
            dto.HodApproverId,
            dto.ItApproverId,
            dto.ApprovedAtUtc,
            dto.ExpiresAtUtc,
            dto.RejectionReason,
            dto.ModifiedBy
        }, cancellationToken: ct);

        if (affected == 0)
            throw new InvalidOperationException($"Access item {dto.Id} not found or no changes made.");
    }

    public async Task UpdateAccessApprovalAsync(UpdateAccessApprovalDto dto, CancellationToken ct = default)
    {
        _logger.LogInformation("Updating access approval {Id} status to {Status}", dto.Id, dto.ApprovalStatus);

        var affected = await _executor.ExecuteAsync(Queries.UpdateAccessApproval, new
        {
            dto.Id,
            dto.ApprovalStatus,
            dto.ApprovalLevel,
            dto.Comments,
            dto.ModifiedBy
        }, cancellationToken: ct);

        if (affected == 0)
            throw new InvalidOperationException($"Access approval {dto.Id} not found or no changes made.");
    }

    public async Task MarkAuditAsReadAsync(int auditId, string modifiedBy, CancellationToken ct = default)
    {
        _logger.LogInformation("Marking audit {AuditId} as read", auditId);

        var affected = await _executor.ExecuteAsync(Queries.UpdateAuditReadStatus, new
        {
            Id = auditId,
            ModifiedBy = modifiedBy
        }, cancellationToken: ct);

        if (affected == 0)
            throw new InvalidOperationException($"Audit {auditId} not found.");
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  DELETE / SOFT-DELETE
    // ═══════════════════════════════════════════════════════════════════════

    public async Task SoftDeleteAccessItemAsync(int itemId, string modifiedBy, CancellationToken ct = default)
    {
        _logger.LogInformation("Soft-deleting access item {ItemId}", itemId);

        var affected = await _executor.ExecuteAsync(Queries.SoftDeleteAccessItem, new
        {
            Id = itemId,
            ModifiedBy = modifiedBy
        }, cancellationToken: ct);

        if (affected == 0)
            throw new InvalidOperationException($"Access item {itemId} not found.");
    }

    public async Task SoftDeleteAccessRequestAsync(int requestId, string modifiedBy, CancellationToken ct = default)
    {
        _logger.LogInformation("Soft-deleting access request {RequestId}", requestId);

        await _executor.ExecuteInTransactionAsync(async tx =>
        {
            var affected = await _executor.ExecuteAsync(Queries.SoftDeleteAccessRequest, new
            {
                Id = requestId,
                ModifiedBy = modifiedBy
            }, transaction: tx, cancellationToken: ct);

            if (affected == 0)
                throw new InvalidOperationException($"Access request {requestId} not found.");

            // Audit the deletion
            await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
            {
                AccessRequestId = requestId,
                AccessItemId = (int?)null,
                AccessApprovalId = (int?)null,
                EventType = "RequestSoftDeleted",
                Message = $"Access request {requestId} soft-deleted",
                RecipientUserId = 0, // System-generated audit
                RecipientName = "System",
                RecipientRole = "System",
                ActorUserId = (int?)null, // modifiedBy is a string, ActorUserId is int. Can't be mapped directly.
                TicketNumber = (string?)null,
                CreatedBy = modifiedBy
            }, transaction: tx, cancellationToken: ct);
        }, cancellationToken: ct);
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  TRANSACTION DELEGATION
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<IDynamicQueryExecutor, IDbTransaction, Task<TResult>> work,
        CancellationToken ct = default)
    {
        return await _executor.ExecuteInTransactionAsync(
            async tx => await work(_executor, tx),
            cancellationToken: ct);
    }

    public async Task ExecuteInTransactionAsync(
        Func<IDynamicQueryExecutor, IDbTransaction, Task> work,
        CancellationToken ct = default)
    {
        await _executor.ExecuteInTransactionAsync(
            async tx => await work(_executor, tx),
            cancellationToken: ct);
    }
}
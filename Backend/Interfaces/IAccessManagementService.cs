using Server.Models;
using System.Data;

namespace Server.Interfaces;

/// <summary>
/// Core service contract for access request lifecycle management.
/// All methods are async, thread-safe, and transaction-aware.
/// </summary>
public interface IAccessManagementService
{
    // ── SELECT ──────────────────────────────────────────────────────────────

    Task<IEnumerable<UserPortalProfileDto>> GetUserPortalProfilesAsync(CancellationToken ct = default);

    Task<IEnumerable<AccessWorkflowDto>> GetAllActiveAccessWorkflowsAsync(CancellationToken ct = default);

    Task<AccessWorkflowDto?> GetAccessWorkflowByRequestIdAsync(int requestId, CancellationToken ct = default);

    Task<IEnumerable<AccessRequestAuditDto>> GetAllAuditsAsync(CancellationToken ct = default);

    Task<IEnumerable<AccessRequestAuditDto>> GetAuditsByRequestIdAsync(int requestId, CancellationToken ct = default);

    Task<PagedResponseDto<AccessWorkflowDto>> GetPagedAccessWorkflowsAsync(int pageNumber, int pageSize, CancellationToken ct = default);

    // ── INSERT ──────────────────────────────────────────────────────────────

    Task<int> CreateAccessRequestAsync(CreateAccessRequestDto dto, CancellationToken ct = default);

    Task<int> CreateAccessRequestWithItemsAsync(CreateAccessRequestDto requestDto, IEnumerable<CreateAccessItemDto> items, CancellationToken ct = default);

    Task<int> CreateAccessItemAsync(CreateAccessItemDto dto, CancellationToken ct = default);

    Task<int> CreateAccessApprovalAsync(CreateAccessApprovalDto dto, CancellationToken ct = default);

    Task CreateAuditAsync(CreateAuditDto dto, CancellationToken ct = default);

    // ── UPDATE ──────────────────────────────────────────────────────────────

    Task UpdateAccessRequestStatusAsync(UpdateAccessRequestStatusDto dto, CancellationToken ct = default);

    Task UpdateAccessItemStatusAsync(UpdateAccessItemStatusDto dto, CancellationToken ct = default);

    Task UpdateAccessApprovalAsync(UpdateAccessApprovalDto dto, CancellationToken ct = default);

    Task MarkAuditAsReadAsync(int auditId, string modifiedBy, CancellationToken ct = default);

    // ── DELETE / SOFT-DELETE ──────────────────────────────────────────────

    Task SoftDeleteAccessItemAsync(int itemId, string modifiedBy, CancellationToken ct = default);

    Task SoftDeleteAccessRequestAsync(int requestId, string modifiedBy, CancellationToken ct = default);

    // ── TRANSACTION ─────────────────────────────────────────────────────────

    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<IDynamicQueryExecutor, IDbTransaction, Task<TResult>> work, CancellationToken ct = default);

    Task ExecuteInTransactionAsync(Func<IDynamicQueryExecutor, IDbTransaction, Task> work, CancellationToken ct = default);
}
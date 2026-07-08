namespace Server.Models;

public record CreateAccessRequestDto(
    string UserId,
    string ReqTo,
    bool IsAgreed,
    string? ITSRNo,
    string CurrentStatus,
    string? CurrentApproverId,
    string CreatedBy
);

public record CreateAccessItemDto(
    int AccessRequestId,
    string TicketNumber,
    string Status,
    string FolderPath,
    string AccessType,
    string? ConfirmAccessType,
    string? Reason,
    string CreatedBy
);

public record UpdateAccessRequestStatusDto(
    int Id,
    string CurrentStatus,
    string? CurrentApproverId,
    string ModifiedBy
);

public record UpdateAccessItemStatusDto(
    int Id,
    string Status,
    string? HodApproverId,
    string? ItApproverId,
    DateTime? ApprovedAtUtc,
    DateTime? ExpiresAtUtc,
    string? RejectionReason,
    string ModifiedBy
);

public record UpdateAccessApprovalDto(
    int Id,
    string ApprovalStatus,
    string ApprovalLevel,
    string? Comments,
    string ModifiedBy
);

public record CreateAuditDto(
    int? AccessRequestId,
    int? AccessItemId,
    int? AccessApprovalId,
    string EventType,
    string? Message,
    string? RecipientUserId,
    string? RecipientName,
    string? RecipientRole,
    string? ActorUserId,
    string? TicketNumber,
    string CreatedBy
);

public record PagedRequestDto(int PageNumber = 1, int PageSize = 20);

// ── Response DTOs ───────────────────────────────────────────────────────

public class AccessWorkflowDto
{
    public int RequestId { get; set; }
    public int UserId { get; set; }
    public string ReqTo { get; set; } = string.Empty;
    public string? TargetHodName { get; set; }
    public string? TargetHodEmail { get; set; }
    public ulong IsAgreed { get; set; }
    public string? ITSRNo { get; set; }
    public int RequestStatus { get; set; }
    public int? CurrentApproverId { get; set; }
    public int AccessItemId { get; set; }
    public string? TicketNumber { get; set; }
    public int ItemStatus { get; set; }
    public string? FolderPath { get; set; }
    public int AccessType { get; set; }
    public int ConfirmAccessType { get; set; }
    public string? Reason { get; set; }
    public string? RejectionReason { get; set; }
    public int? HodApproverId { get; set; }
    public int? ItApproverId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public int ApprovalId { get; set; }
    public int? ApproverId { get; set; }
    public int ApprovalStatus { get; set; }
    public string? ApprovalLevel { get; set; }
    public string? Comments { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public ulong IsActive { get; set; }
}

public class AccessRequestAuditDto
{
    public int Id { get; set; }
    public int? AccessRequestId { get; set; }
    public int? AccessItemId { get; set; }
    public int? AccessApprovalId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? Message { get; set; }
    public int RecipientUserId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientRole { get; set; } = string.Empty;
    public ulong IsRead { get; set; }
    public int? ActorUserId { get; set; }
    public string? TicketNumber { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public ulong IsActive { get; set; }
}

public class UserPortalProfileDto
{
    public int CMPL_USER_ID { get; set; }
    public string CMPL_USER_NAME { get; set; } = string.Empty;
    public string? EMP_ID { get; set; }
    public string? MAIL_ID { get; set; }
    public long? MOB_NO { get; set; }
    public int? DEPT_ID { get; set; }
    public string? role { get; set; }
    public string? location { get; set; }
    public DateTime CreatedOn { get; set; }
    public string? CreatedBy { get; set; }
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public ulong IsActive { get; set; }
}

public record PagedResponseDto<T>(
    IEnumerable<T> Data,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages
);
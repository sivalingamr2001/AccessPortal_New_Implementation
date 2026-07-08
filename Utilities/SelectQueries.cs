namespace Server.Utilities;

/// <summary>
/// Centralized repository for all MySQL workflow, compliance, and auditing queries.
/// All queries are parameterized-safe; never concatenate user input directly.
/// </summary>
public static class Queries
{
    // ═══════════════════════════════════════════════════════════════════════
    //  SELECT QUERIES
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Retrieves the comprehensive corporate user profiles alongside their portal role assignments and office locations.
    /// </summary>
    public const string GetUserPortalProfiles = @"
        SELECT 
            a.CMPL_USER_ID AS CMPL_USER_ID,
            a.CMPL_USER_NAME AS CMPL_USER_NAME,
            a.EMP_ID AS EMP_ID,
            a.MAIL_ID AS MAIL_ID,
            a.MOB_NO AS MOB_NO,
            a.DEPT_ID AS DEPT_ID,
            b.Role AS role,
            b.Location AS location,
            b.CreatedOn AS CreatedOn,
            b.CreatedBy AS CreatedBy,
            b.ModifiedBy AS ModifiedBy,
            b.ModifiedOn AS ModifiedOn,
            b.IsActive AS IsActive
        FROM dev.cmplusers a
        INNER JOIN dev.jan_portal_users b ON a.CMPL_USER_ID = b.Id;";

    /// <summary>
    /// Pulls full structural access workflow paths, pairing active request headers to individual line items and their supervisor sign-off actions.
    /// Includes an inline collation cast to cleanly evaluate the relationship between ReqTo and the HOD's matching CMPL_USER_ID.
    /// </summary>
    public const string GetActiveAccessWorkflowDetails = @"
        SELECT 
            ar.Id AS RequestId,
            ar.UserId,
            ar.ReqTo,
            hod.CMPL_USER_NAME AS TargetHodName,
            hod.MAIL_ID AS TargetHodEmail,
            ar.IsAgreed,
            ar.ITSRNo,
            ar.CurrentStatus AS RequestStatus,
            ar.CurrentApproverId,
            ai.Id AS AccessItemId,
            ai.TicketNumber,
            ai.Status AS ItemStatus,
            ai.FolderPath,
            ai.AccessType,
            ai.ConfirmAccessType,
            ai.Reason,
            ai.RejectionReason,
            ai.HodApproverId,
            ai.ItApproverId,
            ai.ApprovedAtUtc,
            ai.ExpiresAtUtc,
            aa.Id AS ApprovalId,
            aa.ApproverId,
            aa.ApprovalStatus,
            aa.ApprovalLevel,
            aa.Comments,
            ai.CreatedBy,
            ai.CreatedOn,
            ai.ModifiedBy,
            ai.ModifiedOn,
            ai.IsActive
        FROM dev.jan_access_requests ar 
        INNER JOIN dev.jan_access_items ai ON ar.Id = ai.AccessRequestId 
        LEFT JOIN dev.jan_access_approvals aa ON ar.Id = aa.AccessRequestId AND ai.Id = aa.AccessItemId
        LEFT JOIN dev.cmplusers hod ON ar.ReqTo = CAST(hod.CMPL_USER_ID AS CHAR) COLLATE utf8mb4_0900_ai_ci
        WHERE ai.IsActive = 1;";

    /// <summary>
    /// Dumps the entire history trace log tracking status updates and notifications.
    /// </summary>
    public const string GetAccessRequestAudits = @"
        SELECT 
            Id,
            AccessRequestId,
            AccessItemId,
            AccessApprovalId,
            EventType,
            Message,
            RecipientUserId,
            RecipientName,
            RecipientRole,
            IsRead,
            ActorUserId,
            TicketNumber,
            CreatedBy,
            CreatedOn,
            ModifiedBy,
            ModifiedOn,
            IsActive
        FROM dev.jan_access_req_audits;";

    /// <summary>
    /// Parses compliance audit logs on the fly, extracting separate fields for the Drive (e.g., drive:/D) and the Parent Folder (e.g., drive:/D/Shared).
    /// </summary>
    public const string GetParsedNtfsPermissionsAudit = @"
        SELECT 
            AuditId,
            FolderPath AS FullPath,
            SUBSTRING_INDEX(FolderPath, '/', 2) AS DriveName,
            SUBSTRING_INDEX(FolderPath, '/', 3) AS ParentFolder
        FROM dev.jan_ntfs_permissions_audit
        WHERE IsActive = 1;";

    /// <summary>
    /// Fetches all active directory path mappings assigned to specific operational HOD approvers.
    /// </summary>
    public const string GetActiveFolderMappings = @"
        SELECT 
            Id,
            FolderName,
            PrimaryHodId,
            PrimaryHodName,
            PrimaryHodEmail,
            SecondaryHodId,
            SecondaryHodName,
            SecondaryHodEmail,
            CreatedBy,
            CreatedOn,
            ModifiedBy,
            ModifiedOn,
            IsActive
        FROM dev.jan_folder_mappings 
        WHERE IsActive = 1;";

    // ═══════════════════════════════════════════════════════════════════════
    //  PARAMETERIZED SELECT QUERIES (Safe for user input)
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Get access workflow details filtered by request ID.
    /// Parameter: @RequestId (int)
    /// </summary>
    public const string GetAccessWorkflowByRequestId = @"
        SELECT 
            ar.Id AS RequestId,
            ar.UserId,
            ar.ReqTo,
            hod.CMPL_USER_NAME AS TargetHodName,
            hod.MAIL_ID AS TargetHodEmail,
            ar.IsAgreed,
            ar.ITSRNo,
            ar.CurrentStatus AS RequestStatus,
            ar.CurrentApproverId,
            ai.Id AS AccessItemId,
            ai.TicketNumber,
            ai.Status AS ItemStatus,
            ai.FolderPath,
            ai.AccessType,
            ai.ConfirmAccessType,
            ai.Reason,
            ai.RejectionReason,
            ai.HodApproverId,
            ai.ItApproverId,
            ai.ApprovedAtUtc,
            ai.ExpiresAtUtc,
            aa.Id AS ApprovalId,
            aa.ApproverId,
            aa.ApprovalStatus,
            aa.ApprovalLevel,
            aa.Comments,
            ai.CreatedBy,
            ai.CreatedOn,
            ai.ModifiedBy,
            ai.ModifiedOn,
            ai.IsActive
        FROM dev.jan_access_requests ar 
        INNER JOIN dev.jan_access_items ai ON ar.Id = ai.AccessRequestId 
        LEFT JOIN dev.jan_access_approvals aa ON ar.Id = aa.AccessRequestId AND ai.Id = aa.AccessItemId
        LEFT JOIN dev.cmplusers hod ON ar.ReqTo = CAST(hod.CMPL_USER_ID AS CHAR) COLLATE utf8mb4_0900_ai_ci
        WHERE ai.IsActive = 1 AND ar.Id = @RequestId;";

    /// <summary>
    /// Get audits filtered by request ID.
    /// Parameter: @AccessRequestId (int)
    /// </summary>
    public const string GetAccessRequestAuditsByRequestId = @"
        SELECT 
            Id,
            AccessRequestId,
            AccessItemId,
            AccessApprovalId,
            EventType,
            Message,
            RecipientUserId,
            RecipientName,
            RecipientRole,
            IsRead,
            ActorUserId,
            TicketNumber,
            CreatedBy,
            CreatedOn,
            ModifiedBy,
            ModifiedOn,
            IsActive
        FROM dev.jan_access_req_audits
        WHERE AccessRequestId = @AccessRequestId;";

    /// <summary>
    /// Get NTFS permissions filtered by drive name.
    /// Parameter: @DriveName (string)
    /// </summary>
    public const string GetNtfsPermissionsByDrive = @"
        SELECT 
            AuditId,
            FolderPath AS FullPath,
            SUBSTRING_INDEX(FolderPath, '/', 2) AS DriveName,
            SUBSTRING_INDEX(FolderPath, '/', 3) AS ParentFolder
        FROM dev.jan_ntfs_permissions_audit
        WHERE IsActive = 1 AND SUBSTRING_INDEX(FolderPath, '/', 2) = @DriveName;";

    /// <summary>
    /// Get folder mappings filtered by primary HOD ID.
    /// Parameter: @PrimaryHodId (string)
    /// </summary>
    public const string GetFolderMappingsByHodId = @"
        SELECT 
            Id,
            FolderName,
            PrimaryHodId,
            PrimaryHodName,
            PrimaryHodEmail,
            SecondaryHodId,
            SecondaryHodName,
            SecondaryHodEmail,
            CreatedBy,
            CreatedOn,
            ModifiedBy,
            ModifiedOn,
            IsActive
        FROM dev.jan_folder_mappings 
        WHERE IsActive = 1 AND PrimaryHodId = @PrimaryHodId;";

    // ═══════════════════════════════════════════════════════════════════════
    //  INSERT QUERIES
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Insert a new access request.
    /// Parameters: @UserId, @ReqTo, @IsAgreed, @ITSRNo, @CurrentStatus, @CurrentApproverId, @CreatedBy
    /// </summary>
    public const string InsertAccessRequest = @"
        INSERT INTO dev.jan_access_requests 
            (UserId, ReqTo, IsAgreed, ITSRNo, CurrentStatus, CurrentApproverId, CreatedBy, CreatedOn, IsActive)
        VALUES 
            (@UserId, @ReqTo, @IsAgreed, @ITSRNo, @CurrentStatus, @CurrentApproverId, @CreatedBy, NOW(), 1);
        SELECT LAST_INSERT_ID();";

    /// <summary>
    /// Insert a new access item linked to a request.
    /// Parameters: @AccessRequestId, @TicketNumber, @Status, @FolderPath, @AccessType, @ConfirmAccessType, @Reason, @CreatedBy
    /// </summary>
    public const string InsertAccessItem = @"
        INSERT INTO dev.jan_access_items 
            (AccessRequestId, TicketNumber, Status, FolderPath, AccessType, ConfirmAccessType, Reason, CreatedBy, CreatedOn, IsActive)
        VALUES 
            (@AccessRequestId, @TicketNumber, @Status, @FolderPath, @AccessType, @ConfirmAccessType, @Reason, @CreatedBy, NOW(), 1);
        SELECT LAST_INSERT_ID();";

    /// <summary>
    /// Insert an audit log entry.
    /// Parameters: @AccessRequestId, @AccessItemId, @AccessApprovalId, @EventType, @Message, @RecipientUserId, @RecipientName, @RecipientRole, @ActorUserId, @TicketNumber, @CreatedBy
    /// </summary>
    public const string InsertAccessRequestAudit = @"
        INSERT INTO dev.jan_access_req_audits 
            (AccessRequestId, AccessItemId, AccessApprovalId, EventType, Message, RecipientUserId, RecipientName, RecipientRole, IsRead, ActorUserId, TicketNumber, CreatedBy, CreatedOn, IsActive)
        VALUES 
            (@AccessRequestId, @AccessItemId, @AccessApprovalId, @EventType, @Message, @RecipientUserId, @RecipientName, @RecipientRole, 0, @ActorUserId, @TicketNumber, @CreatedBy, NOW(), 1);";

    /// <summary>
    /// Insert a new approval record for an access item.
    /// Parameters: @AccessRequestId, @AccessItemId, @ApproverId, @ApprovalStatus, @ApprovalLevel, @Comments, @CreatedBy
    /// </summary>
    public const string InsertAccessApproval = @"
        INSERT INTO dev.jan_access_approvals
            (AccessRequestId, AccessItemId, ApproverId, ApprovalStatus, ApprovalLevel, Comments, CreatedBy, CreatedOn, IsActive)
        VALUES
            (@AccessRequestId, @AccessItemId, @ApproverId, @ApprovalStatus, @ApprovalLevel, @Comments, @CreatedBy, NOW(), 1);
        SELECT LAST_INSERT_ID();";


    // ═══════════════════════════════════════════════════════════════════════
    //  UPDATE QUERIES
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Update access request status.
    /// Parameters: @Id, @CurrentStatus, @CurrentApproverId, @ModifiedBy
    /// </summary>
    public const string UpdateAccessRequestStatus = @"
        UPDATE dev.jan_access_requests 
        SET 
            CurrentStatus = @CurrentStatus,
            CurrentApproverId = @CurrentApproverId,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE Id = @Id;";

    /// <summary>
    /// Update access item status and approval details.
    /// Parameters: @Id, @Status, @HodApproverId, @ItApproverId, @ApprovedAtUtc, @ExpiresAtUtc, @RejectionReason, @ModifiedBy
    /// </summary>
    public const string UpdateAccessItemStatus = @"
        UPDATE dev.jan_access_items 
        SET 
            Status = @Status,
            HodApproverId = @HodApproverId,
            ItApproverId = @ItApproverId,
            ApprovedAtUtc = @ApprovedAtUtc,
            ExpiresAtUtc = @ExpiresAtUtc,
            RejectionReason = @RejectionReason,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE Id = @Id;";

    /// <summary>
    /// Update approval record with status and comments.
    /// Parameters: @Id, @ApprovalStatus, @ApprovalLevel, @Comments, @ModifiedBy
    /// </summary>
    public const string UpdateAccessApproval = @"
        UPDATE dev.jan_access_approvals 
        SET 
            ApprovalStatus = @ApprovalStatus,
            ApprovalLevel = @ApprovalLevel,
            Comments = @Comments,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE Id = @Id;";

    /// <summary>
    /// Mark audit log entry as read.
    /// Parameters: @Id, @ModifiedBy
    /// </summary>
    public const string UpdateAuditReadStatus = @"
        UPDATE dev.jan_access_req_audits 
        SET 
            IsRead = 1,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE Id = @Id;";

    // ═══════════════════════════════════════════════════════════════════════
    //  DELETE / SOFT-DELETE QUERIES
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Soft-delete an access item by setting IsActive = 0.
    /// Parameters: @Id, @ModifiedBy
    /// </summary>
    public const string SoftDeleteAccessItem = @"
        UPDATE dev.jan_access_items 
        SET 
            IsActive = 0,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE Id = @Id;";

    /// <summary>
    /// Soft-delete an access request and all its items.
    /// Parameters: @Id, @ModifiedBy
    /// </summary>
    public const string SoftDeleteAccessRequest = @"
        UPDATE dev.jan_access_requests 
        SET 
            IsActive = 0,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE Id = @Id;
        
        UPDATE dev.jan_access_items 
        SET 
            IsActive = 0,
            ModifiedBy = @ModifiedBy,
            ModifiedOn = NOW()
        WHERE AccessRequestId = @Id;";

    /// <summary>
    /// Hard-delete an audit log entry (use with caution).
    /// Parameters: @Id
    /// </summary>
    public const string HardDeleteAudit = @"
        DELETE FROM dev.jan_access_req_audits 
        WHERE Id = @Id;";

    // ═══════════════════════════════════════════════════════════════════════
    //  PAGING QUERIES
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Paged data query for access requests.
    /// Parameters: @Offset, @PageSize
    /// </summary>
    public const string GetAccessRequestsPagedData = @"
        SELECT 
            ar.Id AS RequestId,
            ar.UserId,
            ar.ReqTo,
            hod.CMPL_USER_NAME AS TargetHodName,
            ar.CurrentStatus,
            ar.ITSRNo,
            ai.TicketNumber,
            ai.FolderPath,
            ai.Status AS ItemStatus,
            ai.CreatedOn
        FROM dev.jan_access_requests ar 
        INNER JOIN dev.jan_access_items ai ON ar.Id = ai.AccessRequestId 
        LEFT JOIN dev.cmplusers hod ON ar.ReqTo = CAST(hod.CMPL_USER_ID AS CHAR) COLLATE utf8mb4_0900_ai_ci
        WHERE ai.IsActive = 1
        ORDER BY ar.Id DESC
        LIMIT @PageSize OFFSET @Offset;";

    /// <summary>
    /// Count query for access requests paging.
    /// </summary>
    public const string GetAccessRequestsPagedCount = @"
        SELECT COUNT(*) 
        FROM dev.jan_access_requests ar 
        INNER JOIN dev.jan_access_items ai ON ar.Id = ai.AccessRequestId 
        WHERE ai.IsActive = 1;";
}
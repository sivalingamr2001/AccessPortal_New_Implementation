CREATE TABLE dev.jan_access_requests
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    UserId INT NOT NULL,
    ReqTo TEXT NULL,
    IsAgreed BIT NOT NULL,
    ITSRNo VARCHAR(100) NULL,
    CurrentStatus INT NOT NULL,
    CurrentApproverId INT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.jan_access_items
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AccessRequestId INT NOT NULL,
    TicketNumber VARCHAR(100) NOT NULL,
    Status INT NOT NULL,
    FolderPath VARCHAR(1000) NOT NULL,
    AccessType INT NOT NULL,
    ConfirmAccessType INT NOT NULL,
    Reason VARCHAR(2000) NOT NULL,
    RejectionReason VARCHAR(2000) NULL,
    HodApproverId INT NULL,
    ItApproverId INT NULL,
    ApprovedAtUtc DATETIME NULL,
    ExpiresAtUtc DATETIME NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.jan_access_approvals
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AccessRequestId INT NOT NULL,
    AccessItemId INT NOT NULL,
    ApproverId INT NOT NULL,
    ApprovalStatus INT NOT NULL,
    ApprovalLevel VARCHAR(100) NOT NULL,
    Comments VARCHAR(2000) NOT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.jan_access_req_audits
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AccessRequestId INT NOT NULL,
    AccessItemId INT NULL,
    AccessApprovalId INT NULL,
    EventType VARCHAR(100) NOT NULL,
    Message VARCHAR(2000) NOT NULL,
    RecipientUserId INT NOT NULL,
    RecipientName VARCHAR(255) NOT NULL,
    RecipientRole VARCHAR(100) NOT NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    ActorUserId INT NULL,
    TicketNumber VARCHAR(50) NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.jan_folder_mappings
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    FolderName VARCHAR(500) NOT NULL,
    PrimaryHodId VARCHAR(255) NULL,
    PrimaryHodName VARCHAR(255) NULL,
    PrimaryHodEmail VARCHAR(255) NULL,
    SecondaryHodId VARCHAR(255) NULL,
    SecondaryHodName VARCHAR(255) NULL,
    SecondaryHodEmail VARCHAR(255) NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.jan_portal_users
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Role VARCHAR(100) NOT NULL,
    Location VARCHAR(255) NOT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.jan_ntfs_permissions_audit
(
    AuditId INT PRIMARY KEY,
    ScanDate DATETIME NOT NULL,
    FolderPath TEXT NOT NULL,
    AssignedIdentity VARCHAR(1000) NOT NULL,
    IdentityType VARCHAR(500) NOT NULL,
    AccessControlType VARCHAR(500) NOT NULL,
    FileSystemRights TEXT NOT NULL,
    ResolvedUser VARCHAR(1000) NOT NULL,
    GroupName VARCHAR(1000) NOT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy VARCHAR(100) NULL,
    ModifiedOn DATETIME NULL,
    IsActive BIT NOT NULL DEFAULT 1
);

CREATE TABLE dev.CmplUsers
(
    CMPL_USER_ID INT PRIMARY KEY,
    CMPL_USER_NAME VARCHAR(255) NULL,
    CMPL_USER_KEY VARCHAR(255) NULL,
    EMP_ID VARCHAR(100) NULL,
    MAIL_ID VARCHAR(255) NULL,
    MOB_NO BIGINT NULL,
    DEPT_ID INT NULL
);

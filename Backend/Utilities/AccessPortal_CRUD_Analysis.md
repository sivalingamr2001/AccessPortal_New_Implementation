# AccessPortal_New_Implementation — CRUD & Architecture Analysis

**Scope reviewed:** `Utilities/Scripts.sql`, `Models/Dtos.cs`, `Interfaces/IAccessManagementService.cs`, `Interfaces/IDynamicQueryExecutor.cs`, `Services/AccessManagementService.cs`, `Services/DynamicQueryExecutor .cs`, `Controllers/AccessManagementController.cs`, `Utilities/SelectQueries.cs`, `Program.cs`, `Program.DynamicDapperServiceExtensions.cs`, `Utilities/MySqlConnectionFactory.cs`, `appsettings.json`.

**Verdict up front:** The dynamic Dapper executor itself (`DynamicQueryExecutor`) is solid — connection handling, transactions, paging and streaming are implemented correctly. The problems are one layer up, in how the **Service layer builds INSERT parameter objects** and how the **DTOs map to the real table schema**. Three of these bugs make specific CRUD operations **fail on every single call**, not just edge cases. They are documented below with exact file/line evidence and a real code fix for each — not general advice.

---

## 1. Table structure (from `Scripts.sql`)

| Table | Key columns | Notable constraints |
|---|---|---|
| `dev.jan_access_requests` | `Id` PK auto_increment, `UserId INT NOT NULL`, `ReqTo TEXT NULL`, `IsAgreed BIT NOT NULL`, `CurrentStatus INT NOT NULL`, `CurrentApproverId INT NULL` | soft delete via `IsActive` |
| `dev.jan_access_items` | `AccessRequestId INT NOT NULL`, `Status INT NOT NULL`, `AccessType INT NOT NULL`, **`ConfirmAccessType INT NOT NULL`**, **`Reason VARCHAR(2000) NOT NULL`** | no default for `ConfirmAccessType`/`Reason` |
| `dev.jan_access_approvals` | `AccessRequestId INT NOT NULL`, `AccessItemId INT NOT NULL`, `ApproverId INT NOT NULL`, `ApprovalStatus INT NOT NULL`, `Comments VARCHAR(2000) NOT NULL` | **no INSERT statement exists anywhere in the codebase for this table** (see §2.1) |
| `dev.jan_access_req_audits` | `RecipientUserId INT NOT NULL`, **`RecipientName VARCHAR(255) NOT NULL`**, **`RecipientRole VARCHAR(100) NOT NULL`**, `Message VARCHAR(2000) NOT NULL` | multiple call sites insert `NULL` into these (see §2.2, §2.3) |
| `dev.jan_folder_mappings`, `dev.jan_ntfs_permissions_audit`, `dev.CmplUsers` | read-only reference/import tables | only `SELECT` queries exist for these — correct, no CRUD gap |

---

## 2. Critical issues (each verified against the real code, not theoretical)

### 2.1 CRITICAL — The primary "Read" endpoint can never return a newly created request (missing INSERT for `jan_access_approvals` + wrong JOIN type)

**Evidence:**

`Utilities/SelectQueries.cs` — every workflow read query joins `jan_access_approvals` with an `INNER JOIN`:

```sql
FROM dev.jan_access_requests ar 
INNER JOIN dev.jan_access_items ai ON ar.Id = ai.AccessRequestId 
INNER JOIN dev.jan_access_approvals aa ON ar.Id = aa.AccessRequestId AND ai.Id = aa.AccessItemId
```

This is used by `GetActiveAccessWorkflowDetails`, `GetAccessWorkflowByRequestId`, and `GetAccessRequestsPagedData`.

Now search the entire codebase for anything that inserts a row into `jan_access_approvals`:

```
$ grep -rn "InsertAccessApproval\|INSERT INTO dev.jan_access_approvals\|CreateApproval" --include="*.cs" .
(no matches)
```

`Interfaces/IAccessManagementService.cs` only exposes `UpdateAccessApprovalAsync` — there is **no `CreateAccessApprovalAsync`**, no `InsertAccessApproval` SQL constant, and `AccessManagementController` has no `POST api/AccessManagement/approvals` endpoint. `UpdateAccessApproval` only runs `UPDATE ... WHERE Id = @Id`, which requires a row to already exist.

**Effect:** `POST requests/with-items` (or `POST requests` + `POST items`) creates a request and its items successfully, but no approval row is ever created for it. Because the read queries use `INNER JOIN` against a table that can never have a matching row, the newly created request:
- never appears in `GET api/AccessManagement/workflows`
- returns `404` from `GET api/AccessManagement/workflows/{requestId}` forever
- can never be paged via `GET api/AccessManagement/workflows/paged`
- and `PUT api/AccessManagement/approvals` can never succeed either, because there is no approval `Id` to update (0 rows affected → `InvalidOperationException` → `404`)

This is not an edge case — it happens on **every** create, 100% of the time. The Read (R) and Update-approval (U) paths for the core entity are structurally unreachable.

**Real fix — add the missing INSERT and switch the read joins to `LEFT JOIN`.**

`Utilities/SelectQueries.cs` — add:

```csharp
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
```

`Models/Dtos.cs` — add:

```csharp
public record CreateAccessApprovalDto(
    int AccessRequestId,
    int AccessItemId,
    int ApproverId,
    int ApprovalStatus,
    string ApprovalLevel,
    string Comments,
    string CreatedBy
);
```

`Interfaces/IAccessManagementService.cs` — add under INSERT:

```csharp
Task<int> CreateAccessApprovalAsync(CreateAccessApprovalDto dto, CancellationToken ct = default);
```

`Services/AccessManagementService.cs` — add, and call it inside `CreateAccessRequestWithItemsAsync` right after each item insert so every item is born with a pending approval row:

```csharp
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
```

Inside `CreateAccessRequestWithItemsAsync`, after the `foreach` that inserts items, create the matching approval row per item (using `InsertAsync` so you get the new item's id, instead of the current fire-and-forget `ExecuteAsync`):

```csharp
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
        ApproverId = requestDto.CurrentApproverId,   // pending approver
        ApprovalStatus = 0,                          // 0 = Pending, per your status enum
        ApprovalLevel = "HOD",
        Comments = string.Empty,                     // column is NOT NULL — see §2.4
        item.CreatedBy
    }, transaction: tx, cancellationToken: ct);
}
```

`Controllers/AccessManagementController.cs` — add:

```csharp
[HttpPost("approvals")]
[ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
public async Task<IActionResult> CreateApproval([FromBody] CreateAccessApprovalDto dto, CancellationToken ct)
{
    if (!ModelState.IsValid) return BadRequest(ModelState);
    var id = await _service.CreateAccessApprovalAsync(dto, ct);
    return Created("", new { Id = id, Message = "Approval created." });
}
```

Also switch the three read queries in `SelectQueries.cs` from `INNER JOIN dev.jan_access_approvals` to `LEFT JOIN dev.jan_access_approvals`, so a request/item is still visible even before an approval row exists (defense in depth — the INSERT above is the real fix, the LEFT JOIN prevents the same failure mode from recurring if an approval insert is ever skipped).

---

### 2.2 CRITICAL — `CreateAccessRequestWithItemsAsync` always throws and rolls back the whole transaction

**Evidence** (`Services/AccessManagementService.cs`, lines 166–180):

```csharp
// 3. Audit log
await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
{
    AccessRequestId = requestId,
    AccessItemId = (int?)null,
    AccessApprovalId = (int?)null,
    EventType = "RequestCreated",
    Message = $"Access request created with {items.Count()} items",
    RecipientUserId = requestDto.ReqTo,
    RecipientName = (string?)null,      // <-- hard-coded NULL
    RecipientRole = "HOD",
    ActorUserId = requestDto.UserId,
    TicketNumber = (string?)null,
    CreatedBy = requestDto.CreatedBy
}, transaction: tx, cancellationToken: ct);
```

`RecipientName` is column `VARCHAR(255) NOT NULL` in `dev.jan_access_req_audits` (Scripts.sql line 64). This code passes a **hard-coded `null`** literal, unconditionally, on every call. MySQL rejects the insert with a `NOT NULL constraint` violation (MySqlException 1048), which propagates out of `ExecuteInTransactionAsync`, the transaction rolls back (undoing the request insert and item inserts that had just succeeded), and the caller gets an **unhandled 500** because the controller only catches `InvalidOperationException` (§2.5).

**Result:** `POST api/AccessManagement/requests/with-items` — the endpoint the whole workflow is designed around — fails on **every** call, always, with no way to work around it from the client side (the null isn't derived from any request field, it's a literal in the service).

**Real fix** — populate `RecipientName` from the folder mapping / HOD lookup you already query elsewhere (`GetFolderMappingsByHodId`), or at minimum from the request itself instead of a literal null:

```csharp
await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
{
    AccessRequestId = requestId,
    AccessItemId = (int?)null,
    AccessApprovalId = (int?)null,
    EventType = "RequestCreated",
    Message = $"Access request created with {items.Count()} items",
    RecipientUserId = int.TryParse(requestDto.ReqTo, out var recipientId) ? recipientId : 0,
    RecipientName = requestDto.ReqTo,      // never null — falls back to raw ReqTo if a friendly name isn't resolved
    RecipientRole = "HOD",
    ActorUserId = int.TryParse(requestDto.UserId, out var actorId) ? actorId : (int?)null,
    TicketNumber = (string?)null,
    CreatedBy = requestDto.CreatedBy
}, transaction: tx, cancellationToken: ct);
```

(This also fixes the type mismatch noted in §2.4 — `RecipientUserId`/`ActorUserId` are `INT` columns, not `VARCHAR`.)

---

### 2.3 CRITICAL — `SoftDeleteAccessRequestAsync` always throws, so **Delete never actually deletes**

**Evidence** (`Services/AccessManagementService.cs`, lines 310–324):

```csharp
// Audit the deletion
await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
{
    AccessRequestId = requestId,
    AccessItemId = (int?)null,
    AccessApprovalId = (int?)null,
    EventType = "RequestSoftDeleted",
    Message = $"Access request {requestId} soft-deleted",
    RecipientUserId = (string?)null,   // <-- NOT NULL column, always null
    RecipientName = (string?)null,     // <-- NOT NULL column, always null
    RecipientRole = (string?)null,     // <-- NOT NULL column, always null
    ActorUserId = modifiedBy,
    TicketNumber = (string?)null,
    CreatedBy = modifiedBy
}, transaction: tx, cancellationToken: ct);
```

Three columns that are `NOT NULL` in the schema — `RecipientUserId`, `RecipientName`, `RecipientRole` — are hard-coded to `null` here. This throws on every call, and because it happens **inside the same transaction** as the actual soft-delete (`UPDATE ... SET IsActive = 0`), the rollback undoes the soft-delete too.

**Result:** `DELETE api/AccessManagement/requests/{requestId}` always returns an unhandled 500 and the record is **never** actually deleted, regardless of how many times you call it. This is the same bug pattern as §2.2, in a second place.

**Real fix:**

```csharp
await _executor.ExecuteAsync(Queries.InsertAccessRequestAudit, new
{
    AccessRequestId = requestId,
    AccessItemId = (int?)null,
    AccessApprovalId = (int?)null,
    EventType = "RequestSoftDeleted",
    Message = $"Access request {requestId} soft-deleted",
    RecipientUserId = 0,                // system-generated audit row — use a sentinel "system" user id, not null
    RecipientName = "System",
    RecipientRole = "System",
    ActorUserId = (int?)null,           // this column IS nullable — fine as-is once typed correctly (see §2.4)
    TicketNumber = (string?)null,
    CreatedBy = modifiedBy
}, transaction: tx, cancellationToken: ct);
```

> Note: `modifiedBy` is a username string (e.g. `"jsmith"` or an email) coming from the controller's `[FromBody] string modifiedBy`. It was being assigned to `ActorUserId`, which is `INT NULL` — that would *also* throw a data-conversion error independent of the null issue above, unless `modifiedBy` happens to be a numeric string. See §2.4 for the systemic fix.

---

### 2.4 CRITICAL — DTOs use `string` for columns that are `INT`/`BIT` in the schema, and mark `NOT NULL` columns as nullable

This is the root cause behind §2.2 and §2.3, and it also affects several other operations that haven't been exercised yet but will fail the same way the first time a non-numeric or missing value is submitted.

| DTO field | DTO type | Actual column | Column type | Problem |
|---|---|---|---|---|
| `CreateAccessRequestDto.UserId` | `string` | `jan_access_requests.UserId` | `INT NOT NULL` | throws if not a numeric string |
| `CreateAccessRequestDto.CurrentStatus` | `string` | `.CurrentStatus` | `INT NOT NULL` | same |
| `CreateAccessRequestDto.CurrentApproverId` | `string?` | `.CurrentApproverId` | `INT NULL` | same when non-null |
| `CreateAccessItemDto.Status` / `AccessType` | `string` | `.Status` / `.AccessType` | `INT NOT NULL` | same |
| `CreateAccessItemDto.ConfirmAccessType` | `string?` (nullable) | `.ConfirmAccessType` | **`INT NOT NULL`** | throws whenever caller omits it — and nothing in the DTO signature warns the caller it's required |
| `CreateAccessItemDto.Reason` | `string?` (nullable) | `.Reason` | **`VARCHAR(2000) NOT NULL`** | same |
| `CreateAuditDto.RecipientUserId` / `ActorUserId` | `string?` | `.RecipientUserId (NOT NULL)` / `.ActorUserId (NULL)` | `INT` | type + nullability mismatch |
| `CreateAuditDto.Message` / `RecipientName` / `RecipientRole` | `string?` (nullable) | all **`NOT NULL`** | `VARCHAR` | throws if omitted (proven twice above) |
| `UpdateAccessRequestStatusDto.CurrentStatus` | `string` | `INT NOT NULL` | | type mismatch |
| `UpdateAccessItemStatusDto.Status`, `HodApproverId`, `ItApproverId` | `string`/`string?` | `INT` | | type mismatch |
| `UpdateAccessApprovalDto.ApprovalStatus` | `string` | `INT NOT NULL` | | type mismatch |

Because these are passed straight into Dapper's anonymous-object parameter binding with no conversion, correctness depends entirely on the caller happening to send digit-only strings for id/status fields and non-null values for the "nullable" fields that are actually required. There's no compiler or model-validation safety net — `ModelState.IsValid` doesn't catch this, because C# `string` is always "valid" even when empty or non-numeric.

**Real fix** — change the DTOs to match the schema types, which also gets you automatic `[Required]`-style enforcement from the non-nullable properties + `ModelState` validation for free:

```csharp
public record CreateAccessRequestDto(
    int UserId,
    string ReqTo,
    bool IsAgreed,
    string? ITSRNo,
    int CurrentStatus,
    int? CurrentApproverId,
    string CreatedBy
);

public record CreateAccessItemDto(
    int AccessRequestId,
    string TicketNumber,
    int Status,
    string FolderPath,
    int AccessType,
    int ConfirmAccessType,     // no longer nullable — matches NOT NULL column
    string Reason,             // no longer nullable — matches NOT NULL column
    string CreatedBy
);

public record UpdateAccessRequestStatusDto(
    int Id,
    int CurrentStatus,
    int? CurrentApproverId,
    string ModifiedBy
);

public record UpdateAccessItemStatusDto(
    int Id,
    int Status,
    int? HodApproverId,
    int? ItApproverId,
    DateTime? ApprovedAtUtc,
    DateTime? ExpiresAtUtc,
    string? RejectionReason,
    string ModifiedBy
);

public record UpdateAccessApprovalDto(
    int Id,
    int ApprovalStatus,
    string ApprovalLevel,
    string Comments,           // NOT NULL column — remove the '?'
    string ModifiedBy
);

public record CreateAuditDto(
    int? AccessRequestId,
    int? AccessItemId,
    int? AccessApprovalId,
    string EventType,
    string Message,            // NOT NULL column
    int RecipientUserId,       // NOT NULL column, and INT not string
    string RecipientName,      // NOT NULL column
    string RecipientRole,      // NOT NULL column
    int? ActorUserId,          // nullable INT is correct here
    string? TicketNumber,
    string CreatedBy
);
```

Once these are `int`/`int?` instead of `string`/`string?`, `[ApiController]`'s automatic model binding will reject a request body with `"UserId": "abc"` or a missing `ConfirmAccessType` with a clean `400 Bad Request` **before** it ever reaches the database — instead of a confusing 500 from MySQL after a partially-completed transaction rollback.

---

### 2.5 HIGH — No exception handling beyond `InvalidOperationException`; every DB error becomes an unhandled 500

**Evidence:** every PUT/DELETE action in `AccessManagementController.cs` follows this pattern:

```csharp
try
{
    await _service.UpdateAccessRequestStatusAsync(dto, ct);
    return NoContent();
}
catch (InvalidOperationException ex)
{
    return NotFound(new { ex.Message });
}
```

Nothing catches `MySqlConnector.MySqlException` (constraint violations, deadlocks, connection failures) or any other exception type. `Program.cs` also registers no global exception-handling middleware (`app.UseExceptionHandler(...)` / `app.UseExceptionHandler("/error")` is absent). Combined with §2.2/§2.3, this is exactly why those bugs surface as a bare 500 instead of a diagnosable error.

**Real fix — add global exception handling in `Program.cs`:**

```csharp
var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        var ex = feature?.Error;

        var (status, message) = ex switch
        {
            MySqlConnector.MySqlException mysql when mysql.Number == 1048 // ER_BAD_NULL_ERROR
                => (StatusCodes.Status400BadRequest, "A required field was missing."),
            MySqlConnector.MySqlException mysql when mysql.Number == 1452 // FK violation
                => (StatusCodes.Status400BadRequest, "Referenced record does not exist."),
            InvalidOperationException
                => (StatusCodes.Status404NotFound, ex!.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { Message = message });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
```

---

### 2.6 MEDIUM — `DELETE`/mark-as-read endpoints bind a raw `string` via `[FromBody]`

**Evidence:**

```csharp
[HttpDelete("items/{itemId:int}")]
public async Task<IActionResult> SoftDeleteItem(int itemId, [FromBody] string modifiedBy, CancellationToken ct)

[HttpDelete("requests/{requestId:int}")]
public async Task<IActionResult> SoftDeleteRequest(int requestId, [FromBody] string modifiedBy, CancellationToken ct)

[HttpPut("audits/{auditId:int}/read")]
public async Task<IActionResult> MarkAuditAsRead(int auditId, [FromBody] string modifiedBy, CancellationToken ct)
```

Binding `[FromBody] string` means the request body must be the **raw JSON string literal** `"jsmith"` (with quotes, nothing else) — not `{"modifiedBy":"jsmith"}`, which is what any reasonable client (and Swagger's "Try it out") will naturally send. That produces a `400` from the JSON input formatter before your code even runs. In addition, many HTTP clients, proxies, and API gateways drop the body on `DELETE` requests entirely, so `modifiedBy` may never arrive even when the JSON is correct.

**Real fix** — use a small body DTO (or move it to a query parameter, since it's metadata, not a resource representation):

```csharp
public record ModifiedByRequest(string ModifiedBy);

[HttpDelete("items/{itemId:int}")]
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
```

Apply the same change to `SoftDeleteRequest` and `MarkAuditAsRead`.

---

## 3. Things that are correctly implemented (no action needed)

- `DynamicQueryExecutor` — connection lifecycle (`AsyncConnectionWrapper`), transaction commit/rollback, paging via `Task.WhenAll`, and streaming via `DbDataReader.GetRowParser<T>()` are all implemented correctly and are safe to keep as-is.
- Parameterized SQL — every query in `SelectQueries.cs` uses `@Param` placeholders; there is no string concatenation of user input anywhere, so classic SQL injection is not present in this codebase regardless of the regex guard's effectiveness.
- Soft-delete pattern (`IsActive = 0`) is applied consistently across `jan_access_items` and `jan_access_requests`.
- `SoftDeleteAccessRequest` SQL correctly cascades the soft-delete to child `jan_access_items` rows in the same statement batch.
- `NamedConnectionFactory` / vendor auto-detection correctly resolves the MySQL connection string in `appsettings.json` (`server=...;port=3306;...` matches the `MySql` heuristic).

---

## 4. Priority summary

| # | Issue | Operation broken | Severity | Fails on |
|---|---|---|---|---|
| 2.1 | Missing `jan_access_approvals` INSERT + `INNER JOIN` | Read (workflow GET), Update (approvals) | **Critical** | Every request, 100% |
| 2.2 | Hard-coded `NULL` into `RecipientName` in `CreateAccessRequestWithItemsAsync` | Create (`requests/with-items`) | **Critical** | Every call, 100% |
| 2.3 | Hard-coded `NULL` into 3 `NOT NULL` audit columns in `SoftDeleteAccessRequestAsync` | Delete (`requests/{id}`) | **Critical** | Every call, 100% |
| 2.4 | DTO/schema type mismatches (`string` vs `INT`) + nullable DTO fields for `NOT NULL` columns | Create, Update (all endpoints) | **Critical** (root cause of 2.2/2.3, latent elsewhere) | Any non-numeric or omitted value |
| 2.5 | No global exception handling for DB errors | All | High | Any DB constraint/connectivity error |
| 2.6 | `[FromBody] string` on DELETE/PUT | Delete, Update (audit read) | Medium | Standard JSON object bodies, some proxies |

Fix order: **2.1 → 2.4 → 2.2/2.3 → 2.5 → 2.6.** Fixing 2.4 first (typed DTOs) makes 2.2 and 2.3 harder to reintroduce, since the compiler will now flag a `null` being passed where a non-nullable `int`/`string` is expected.

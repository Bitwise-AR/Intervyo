# .NET Backend Architecture & Request Flow

This guide explains the backend architecture of the Intervyo project, specifically focusing on the [AssessmentService](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Services/AssessmentServiceImpl.cs#16-29) as a representative example. It follows a modern, decoupled **Clean Architecture / Layered Pattern**.

## Key Components

### 1. Middleware
Middleware sits between the request and the controller. It handles cross-cutting concerns like logging, authentication, and error handling.
- **Example**: [ErrorHandlingMiddleware.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Middleware/ErrorHandlingMiddleware.cs) catches all unhandled exceptions and converts them into standardized JSON responses (Problem Details).
- **Example 2 (Security)**: [UserStatusMiddleware.cs](file:///e:/Intervyo%20new/backend/src/Services/Identity/Middleware/UserStatusMiddleware.cs) in Identity Service blocks requests from deactivated accounts.
- **Registration**: Registered in [Program.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Program.cs#L91) using `app.UseMiddleware<T>()`.

### 2. Controller
Controllers handle incoming HTTP requests, validate input (often using DTOs and FluentValidation), and delegate business logic to Services.
- **Example**: [AssessmentController.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Controllers/AssessmentController.cs) defines endpoints like `POST api/assessments/attempts`.
- **Role**: Coordinate the flow, status codes, and response mapping.

### 3. Service (Business Logic)
The Service layer contains the core business rules of the application. It coordinates between different repositories and external clients (e.g., Gemini AI, Identity Service).
- **Example**: [AssessmentServiceImpl.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Services/AssessmentServiceImpl.cs) implements the logic for starting an attempt, deducting credits via `IIdentityClient`, and validating prerequisites.

### 4. Repository (Data Access)
Repositories abstract the data persistence logic away from the business layer. They interact directly with the [DbContext](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Data/AssessmentDbContext.cs#6-57).
- **Example**: [AssessmentRepository.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Repositories/AssessmentRepository.cs) performs SQL operations using EF Core, such as saving a new `QuizAttempt`.

### 5. Data (DbContext & Migrations)
This layer defines how the application interacts with the physical database.
- **Example**: [AssessmentDbContext.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Data/AssessmentDbContext.cs) maps C# classes (Entities) to SQL tables.

### 6. Models (Entities)
Entities represent the data structure as it exists in the database.
- **Example**: [QuizAttempt.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Models/Entities/QuizAttempt.cs) corresponds to a row in the `QuizAttempts` table.

### 7. DTOs (Data Transfer Objects)
DTOs define the contract for the API. They are used to receive data from the client ([Request](file:///e:/Intervyo%20new/backend/src/Services/Assessment/DTOs/AssessmentDtos.cs#19-24) DTOs) and return data to the client ([Response](file:///e:/Intervyo%20new/backend/src/Services/Assessment/DTOs/AssessmentDtos.cs#118-123) DTOs). This prevents exposing internal database models directly.
- **Example**: [AssessmentDtos.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/DTOs/AssessmentDtos.cs) contains [StartAttemptRequest](file:///e:/Intervyo%20new/backend/src/Services/Assessment/DTOs/AssessmentDtos.cs#72-77) and [AttemptResultDto](file:///e:/Intervyo%20new/backend/src/Services/Assessment/DTOs/AssessmentDtos.cs#94-109).

---

## Complete Request Flow: "Starting an Assessment"

Let's trace what happens when a user calls `POST /api/assessments/attempts`.

```mermaid
sequenceDiagram
    participant Client
    participant Middleware as ErrorHandlingMiddleware
    participant Auth as Auth Middleware (JWT)
    participant Controller as AssessmentController
    participant Service as AssessmentService
    participant Repo as AssessmentRepository
    participant DB as SQL Database

    Client->>Middleware: HTTP POST Request
    activate Middleware
    Middleware->>Auth: Pass through
    Auth->>Auth: Validate JWT Token
    Auth->>Controller: StartAttempt(request)
    activate Controller
    
    Controller->>Service: StartAttemptAsync(dto)
    activate Service
    
    Service->>Service: Business Logic (e.g. deduct credits)
    Service->>Repo: StartAttemptAsync(user, topic)
    activate Repo
    
    Repo->>DB: INSERT INTO QuizAttempts...
    DB-->>Repo: Saved (AttemptId)
    Repo-->>Service: Return AttemptId
    deactivate Repo
    
    Service-->>Controller: Return AttemptId
    deactivate Service
    
    Controller-->>Client: 201 Created (AttemptId)
    deactivate Controller
    deactivate Middleware
```

### Flow Breakdown with Code Points:

1.  **Entry Point**: The request enters [Program.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Program.cs), passes through [ErrorHandlingMiddleware.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Middleware/ErrorHandlingMiddleware.cs), and undergoes [JWT Authentication](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Program.cs#L20-L37).
2.  **Controller Input**: [AssessmentController](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Controllers/AssessmentController.cs#16-21) receives the [StartAttemptRequest](file:///e:/Intervyo%20new/backend/src/Services/Assessment/DTOs/AssessmentDtos.cs#72-77) DTO.
    - [AssessmentController.cs:L171](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Controllers/AssessmentController.cs#L171)
3.  **Service Logic**: [AssessmentServiceImpl](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Services/AssessmentServiceImpl.cs#16-29) handles the logic, such as calling the Identity service to deduct credits before allowing the attempt.
    - [AssessmentServiceImpl.cs:L113](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Services/AssessmentServiceImpl.cs#L113)
4.  **Database Persistence**: [AssessmentRepository](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Repositories/AssessmentRepository.cs#8-360) uses the [AssessmentDbContext](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Data/AssessmentDbContext.cs#6-57) to save the record.
    - [AssessmentRepository.cs:L249](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Repositories/AssessmentRepository.cs#L249)
5.  **Entity Mapping**: The Repository maps the data into a `QuizAttempt` entity which is saved to the database as defined in [AssessmentDbContext.cs](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Data/AssessmentDbContext.cs).
6.  **Response**: The system returns a success DTO back through the layers until the Controller sends a JSON response to the user.

---

## What is Custom Middleware?

**Middleware** is a piece of code that sits in the application's request pipeline to handle requests and responses. A **Custom Middleware** is one you write yourself to handle logic that should run for every (or many) requests, such as:
- Global Exception Handling
- Custom Authentication/Authorization checks
- Request Content Logging
- Header Manipulation

### How it Works ([InvokeAsync](file:///e:/Intervyo%20new/backend/src/Services/Identity/Middleware/UserStatusMiddleware.cs#17-47))

Every middleware has an [InvokeAsync(HttpContext context)](file:///e:/Intervyo%20new/backend/src/Services/Identity/Middleware/UserStatusMiddleware.cs#17-47) method. It receives the `HttpContext` and a `RequestDelegate` (usually called `_next`).
1. **Pre-processing**: Logic that runs before the next middleware (e.g., logging).
2. **`await _next(context)`**: Passes the request to the next component in the pipeline.
3. **Post-processing**: Logic that runs after the response comes back (e.g., adding headers).

### Implementation in this Project

#### 1. [ErrorHandlingMiddleware](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Middleware/ErrorHandlingMiddleware.cs#6-54)
Found in almost every service (e.g., [Assessment Service](file:///e:/Intervyo%20new/backend/src/Services/Assessment/Middleware/ErrorHandlingMiddleware.cs)). It wraps the entire request in a `try-catch` block.
```csharp
public async Task InvokeAsync(HttpContext context)
{
    try { await _next(context); }
    catch (Exception ex) { await HandleExceptionAsync(context, ex); }
}
```

#### 2. [UserStatusMiddleware](file:///e:/Intervyo%20new/backend/src/Services/Identity/Middleware/UserStatusMiddleware.cs#11-16)
Found in the [Identity Service](file:///e:/Intervyo%20new/backend/src/Services/Identity/Middleware/UserStatusMiddleware.cs). It's a security middleware that checks if a user is still active before allowing them to proceed.
- **Why?** If an admin deactivates a user while they are logged in, their JWT token is still technically valid until it expires. This middleware checks the database on **every** request to ensure the user hasn't been banned or deactivated mid-session.

# Intervyo: System Detail & Architecture Document

Welcome to **Intervyo**, a cutting-edge, AI-powered Mock Interview and Assessment Runner Platform. Intervyo is designed to evaluate candidate technical capabilities through interactive, automated testing and customized, resume-tailored mock interview sessions evaluated by Google Gemini AI.

This document details the complete design, microservice architecture, API networks, data flows, and developer setup instructions for the entire Intervyo ecosystem.

---

## 🗺️ Architectural Overview

Intervyo is built on a decoupled, event-driven, and layered **Microservices Architecture**. It leverages an API Gateway for request routing and custom middleware for security and global error handling.

### System Diagram

```mermaid
graph TD
    Client[Angular 18 Frontend Client] <==>|HTTP / WebSockets SignalR| Gateway[Ocelot API Gateway :5000]

    subgraph Backend Microservices [DotNET Core Downstream Services]
        Gateway ==>|/api/auth & /api/admin| Identity[Identity Service :5001]
        Gateway ==>|/api/assessments| Assessment[Assessment Service :5002]
        Gateway ==>|/api/interviews| Interview[Interview Service :5003]
        Gateway ==>|/api/subscriptions| Subscription[Subscription Service :5004]
        Gateway ==>|/api/analytics| Analytics[Analytics Service :5005]
        Gateway ==>|/api/notifications & /hub| Notification[Notification Service :5038]
    end

    subgraph Message Broker
        Subscription -.->|Publish events| RabbitMQ{RabbitMQ Broker}
    end

    subgraph Third-Party Integrations
        Interview -->|Generate Content / Feedback| Gemini[Google Gemini AI API]
        Subscription -->|Billing Checkout & Webhooks| Razorpay[Razorpay Payment Gateway]
    end

    subgraph Data & Storage
        Identity -->|EF Core| DB1[(Identity DB)]
        Assessment -->|EF Core| DB2[(Assessment DB)]
        Interview -->|EF Core| DB3[(Interview DB)]
        Subscription -->|EF Core| DB4[(Subscription DB)]
        Analytics -->|EF Core| DB5[(Analytics DB)]
    end
```

---

## 🛠️ Technology Stack

Intervyo integrates modern tools to provide a premium, fast, and secure developer and user experience:

### Frontend Client
* **Framework:** Angular 18 (TypeScript) utilizing standard component hierarchy and reactive forms.
* **Styling:** Tailwind CSS for modular, clean utility styling and glassmorphic user interface designs.
* **Routing & Guards:** Integrated auth-based navigation routing (guards verify token presence, role permissions, and active statuses).
* **Communication:** Standard HttpClient services coupled with Microsoft SignalR core clients for real-time web-socket updates.

### Backend & Middleware
* **Core Runtime:** .NET Core (C#) employing Clean Architecture (Controller -> Service -> Repository -> EF Core Data Layers).
* **API Routing & Proxy:** Ocelot API Gateway as a single entry point running on port `5000`.
* **Database Access:** Entity Framework Core (EF Core) mapped to SQL-compliant databases.
* **Authentication:** JWT Bearer authentication namespace splits for Candidate and Admin operations.
* **Inter-Service Communication:** Direct inter-service HTTP communications (via typed `HttpClient`) and decoupled message events via **RabbitMQ** (using queue `subscription_events`).
* **Real-time Notifications:** ASP.NET Core SignalR providing bidirectional socket connections.

### AI & Third-Party Services
* **AI Model:** Google Gemini AI API (`gemini-2.5-flash`) for dynamic, resume-adapted interview generation and detailed candidate reviews.
* **Resume Engine:** Custom document parser implementing **PdfPig** for PDF extractions and **OpenXml** for Word `.docx` documents.
* **Payment Engine:** Razorpay Payment API for subscription transactions, secure billing validation (HMAC SHA-256), and dynamic credit updates.
* **Email System:** SMTP-based mail services for sending automatic invoice receipts and detailed assessment scorecard PDFs.

---

## 🧩 Microservices Directory

Here is the functional breakdown, port configuration, and routing map of Intervyo's backend components:

| Microservice | Port | API Scope | Key Responsibilities |
| :--- | :--- | :--- | :--- |
| **API Gateway** | `5000` | Gateway (Upstream) | Manages reverse-proxy routing through Ocelot, routing all unified `/api` requests to backend nodes. |
| **Identity Service** | `5001` | `/api/auth`, `/api/admin/users` | Handles candidate and admin logins/registrations, password reset flows, credit deduction logic, and real-time JWT active status verification via custom middleware. |
| **Assessment Service** | `5002` | `/api/assessments` | Operates CRUD controls on topics and quiz question pools. Registers score attempt metrics and broadcasts custom test scorecards to candidates via email. |
| **Interview Service** | `5003` | `/api/interviews` | Coordinates mock sessions. Parses uploaded PDF/Word/Text resumes to inject rich contextual data into Gemini AI to generate custom, open-ended evaluation transcripts. |
| **Subscription Service**| `5004` | `/api/subscriptions` | Offers checkout order initialization with Razorpay, validates digital webhook signatures, adds plan credits to user balances, and publishes events to RabbitMQ. |
| **Analytics Service** | `5005` | `/api/analytics` | Gathers historical attempt data, indexes audit log streams, and powers user-specific dashboards. |
| **Notification Service** | `5038` | `/api/notifications`, `/hub` | Houses SignalR WebSockets and structures user-specific connection socket groups using `userId` properties. |

---

## 🔄 Core System & Data Flows

### 1. Assessment Attempt & Scoreboard Generation
When a user launches and submits a quiz assessment, the system processes requests through several decoupled services:

```mermaid
sequenceDiagram
    participant Candidate as Candidate Frontend
    participant Gateway as Ocelot Gateway
    participant Assessment as Assessment Service
    participant Identity as Identity Service
    
    Candidate->>Gateway: POST /api/assessments/attempts
    Gateway->>Assessment: Forward Start Request
    activate Assessment
    
    Assessment->>Identity: Deduct credits (10 Credits)
    Note over Identity: Deducts 10 user credits<br/>Validates balance
    Identity-->>Assessment: Deduction Successful
    
    Assessment->>Assessment: Retrieve Topic Questions
    Assessment-->>Gateway: 201 Created (AttemptId)
    deactivate Assessment
    Gateway-->>Candidate: Return Attempt ID (Quiz Ready)
    
    Note over Candidate: User submits completed answers
    
    Candidate->>Gateway: POST /api/assessments/attempts/{id}/submit
    Gateway->>Assessment: Process Submission
    activate Assessment
    Assessment->>Assessment: Score attempt & compute statistics
    
    opt Email Scorecard Reporting
        Assessment->>Assessment: Send scorecard email (SMTP)
    end
    
    Assessment-->>Gateway: Return 200 OK (AttemptResultDto)
    deactivate Assessment
    Gateway-->>Candidate: Present Scorecard Result
```

---

### 2. AI-Powered Resume-Tailored Interview Flow
The customized mock interview engine leverages natural language processing to emulate high-quality mock interview settings:

```mermaid
sequenceDiagram
    participant Candidate as Candidate Frontend
    participant Gateway as Ocelot Gateway
    participant Interview as Interview Service
    participant Gemini as Gemini AI API
    
    Candidate->>Gateway: POST /api/interviews/sessions (With Resume File & Target Role)
    Gateway->>Interview: Initiate Session Setup
    activate Interview
    
    Interview->>Interview: ResumeParser parses document<br/>(Extracts Text from PDF/Docx/Txt)
    
    Interview->>Gemini: Request custom questions (Prompt: Target Role + Parsed Resume)
    activate Gemini
    Gemini-->>Interview: Returns exact JSON string array of customized questions
    deactivate Gemini
    
    Interview->>Interview: Saves mock session record to Database
    Interview-->>Gateway: Return 201 Created (Session DTO)
    deactivate Interview
    Gateway-->>Candidate: Render Custom AI Interview Screen
    
    Note over Candidate: User records/types transcript responses
    
    Candidate->>Gateway: POST /api/interviews/sessions/{sessionId}/feedback
    Gateway->>Interview: Request Performance Evaluation
    activate Interview
    Interview->>Gemini: Compile session questions & user transcripts
    activate Gemini
    Gemini-->>Interview: Generate constructive rating and feedback comment
    deactivate Gemini
    Interview->>Interview: Save feedback metrics
    Interview-->>Gateway: Return Feedback JSON
    deactivate Interview
    Gateway-->>Candidate: Display overall performance results
```

---

### 3. Payment Checkout & Subscription Webhook Fulfillment
Subscriptions use checkout signatures and webhooks to decouple billing processing from direct credit allocations:

```mermaid
sequenceDiagram
    participant Candidate as Candidate Frontend
    participant Gateway as Ocelot Gateway
    participant SubService as Subscription Service
    participant Razorpay as Razorpay API
    participant Identity as Identity Service
    participant RabbitMQ as RabbitMQ Queue
    
    Candidate->>Gateway: POST /api/subscriptions/checkout (PlanId, UserId)
    Gateway->>SubService: Create checkout session
    activate SubService
    SubService->>Razorpay: Initialize checkout Order (INR Currency)
    Razorpay-->>SubService: Return Order ID details
    SubService-->>Gateway: Return Order ID
    deactivate SubService
    Gateway-->>Candidate: Display Razorpay Payment Popup
    
    Note over Candidate: Candidate pays via card/UPI
    
    Razorpay->>Gateway: Webhook POST /api/subscriptions/webhook (Payment Captured Event)
    Gateway->>SubService: Forward Hook
    activate SubService
    
    SubService->>SubService: Verify HMAC SHA-256 Webhook Signature
    
    SubService->>SubService: Fulfill subscription DB log
    
    SubService->>Identity: Add Credits (Monthly: 500 | Yearly: 6000)
    Note over Identity: Increases user balance
    Identity-->>SubService: Credits successfully added
    
    SubService->>RabbitMQ: Publish Saga Event (SubscriptionCreatedEvent)
    
    opt Send Billing Invoice
        SubService->>SubService: Send billing invoice email via SMTP
    end
    
    SubService-->>Gateway: 200 OK Response
    deactivate SubService
```

---

## 🔑 Custom Security Middleware

The backend services implement security pipelines to ensure only authorized operations are handled.

### 🛡️ Active User Verification Mid-Session (`UserStatusMiddleware`)
Typically, standard JWT tokens are valid until they naturally expire (e.g., 1 hour). If an administrator suspends or deactivates a user, the user might still call APIs until their token expires. 

To solve this, Intervyo features a dedicated custom `UserStatusMiddleware` on the `Identity Service` request pipeline:
1. Every API call entering through the Gateway intercepting candidate scopes goes through validation checks.
2. The middleware interceptor decodes the caller's JWT user identity and queries the Identity database on **every single request**.
3. If the user’s account has been deactivated, the pipeline is immediately terminated. The middleware bypasses downstream controllers and sends an instant HTTP `401 Unauthorized` block, keeping the system safe from rogue activity.

---

## 📁 System Project Structure

This directory map showcases the overall codebase distribution:

```text
Intervyo/
│
├── frontend/                               # Angular 18 SPA Client
│   ├── src/
│   │   ├── app/
│   │   │   ├── admin/                      # Admin Dashboard, user management, and quiz creators
│   │   │   ├── auth/                       # Login, registration, password recovery views
│   │   │   ├── candidate/                  # Candidate dashboards, quiz runners, and AI mocks
│   │   │   ├── core/                       # Auth/Admin Guards, HTTP interceptors, API models
│   │   │   └── shared/                     # Dashboard shell pages, landing views, navigation menus
│   │   └── index.html
│   ├── tailwind.config.js                  # Global Tailwind layout parameters
│   └── package.json
│
├── backend/                                # .NET Core Microservices Environment
│   ├── src/
│   │   ├── ApiGateway/                     # Ocelot Reverse Proxy setup
│   │   └── Services/
│   │       ├── Identity/                   # Authentication & profile database
│   │       ├── Assessment/                 # Quiz operations & scorecard emails
│   │       ├── Interview/                  # Google Gemini, PdfPig, & OpenXml parsers
│   │       ├── Subscription/               # Razorpay billing webhook configurations
│   │       ├── Analytics/                  # Metrics logger & performance histories
│   │       └── Notification/               # SignalR Socket Hub servers
│   │
│   └── tests/                              # XUnit microservices test suite projects
│
├── session_topics.csv                      # Seeding catalog of default assessment/interview domains
├── Intervyo_Microservices.postman_json     # Integrated endpoint API test collection
└── 01-normal-user-with-responses.ps1       # Automated end-to-end user simulation script
```

---

## 🚀 Running the Platform

Follow these steps to spin up and test Intervyo on a local development environment:

### Prerequisites
* **Runtime:** [.NET 8.0 SDK / .NET 10.0 SDK](https://dotnet.microsoft.com/download)
* **Frontend:** [Node.js (v18+)](https://nodejs.org/) & Angular CLI
* **Services:** RabbitMQ broker server running locally (Port `5672`)
* **API Credentials:** Valid Google Gemini API Key configured in your application secrets or local `appsettings.json`.

### Backend Initialization
1. Open the solution file `backend/Intervyo.slnx` inside your IDE (e.g. Visual Studio) or launch services individually via dotnet CLI:
   ```bash
   # Run the API Gateway
   cd backend/src/ApiGateway
   dotnet run
   
   # In separate terminals, run each required service under backend/src/Services/*
   cd backend/src/Services/Identity && dotnet run
   cd backend/src/Services/Assessment && dotnet run
   cd backend/src/Services/Interview && dotnet run
   cd backend/src/Services/Subscription && dotnet run
   cd backend/src/Services/Analytics && dotnet run
   cd backend/src/Services/Notification && dotnet run
   ```

### Frontend Client Startup
1. Open the frontend folder and install standard dependencies:
   ```bash
   cd frontend
   npm install
   ```
2. Fire up the development environment server:
   ```bash
   npm run dev
   ```
   *Navigate to `http://localhost:4200` to view the beautiful glassmorphic client interface.*

### Automated System Flow Verification
To quickly test and verify complete system flows (including API Gateway routing, microservice databases, and API behaviors), run the included PowerShell scripts:
```powershell
# Run the candidate simulation script to test assessments, payments, and AI services
./01-normal-user-with-responses.ps1

# Run the administrator simulation script to verify system configuration controls
./02-admin-user-with-responses.ps1
```

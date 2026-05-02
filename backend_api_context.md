# Intervyo Backend Context for Frontend Development

This document provides a comprehensive overview of the backend environment, including microservices, api routes, required request payloads, and base configuration. This can be used to set up the Angular frontend HTTP client and routing infrastructure properly.

## General Context

- **Base URL:** `http://localhost:5000` (All traffic routes through the API Gateway)
- **Authentication:** JWT Bearer tokens placed in the `Authorization` header (`Bearer <TOKEN>`).
- **Roles:** The system has Candidate users and Admin users. The routing is namespaced between `/api/...` and `/api/admin/...`.

## API Endpoints

### 1. Identity Service (Candidates)
Handles candidate user authentication and profiles.

- **Register Candidate**
  - `POST /api/auth/register`
  - Body: `{"fullName": "Jane Doe", "email": "jane@example.com", "password": "..."}`
- **Login Candidate**
  - `POST /api/auth/login`
  - Body: `{"email": "jane@example.com", "password": "..."}`
- **Get Profile**
  - `GET /api/auth/profile`
- **Forgot Password**
  - `POST /api/auth/forgot-password`
  - Body: `{"email": "jane@example.com"}`
- **Reset Password with OTP**
  - `POST /api/auth/reset-password`
  - Body: `{"email": "jane@example.com", "otpCode": "123456", "newPassword": "..."}`

---

### 2. Identity Service (Admin)
Handles admin portal authentication and user management.

- **Register Admin**
  - `POST /api/admin/auth/register`
  - Body: `{"fullName": "Admin", "email": "admin@intervyo.com", "password": "..."}`
- **Login Admin**
  - `POST /api/admin/auth/login`
  - Body: `{"email": "admin@intervyo.com", "password": "..."}`
- **Admin Dashboard Data**
  - `GET /api/admin/auth/dashboard`
- **Deactivate User**
  - `POST /api/admin/users/{targetUserId}/deactivate`
- **Promote User to Admin**
  - `POST /api/admin/users/{targetUserId}/promote`

---

### 3. Assessment Service
Manages topics, questions, and attempt submissions.

- **Get Topics**
  - `GET /api/assessments/topics`
- **Create Topic (Admin Only)**
  - `POST /api/assessments/topics`
  - Body: `{"name": "...", "description": "..."}`
- **Get Questions by Topic**
  - `GET /api/assessments/topics/{topicId}/questions`
- **Create Question (Admin Only)**
  - `POST /api/assessments/questions`
  - Body: `{"topicId": "...", "text": "...", "difficultyLevel": 2, "options": [{"text": "...", "isCorrect": true}]}`
- **Start Attempt**
  - `POST /api/assessments/attempts`
  - Body: `{"userId": "...", "topicId": "..."}`
- **Submit Attempt**
  - `POST /api/assessments/attempts/{attemptId}/submit`
  - Body: `{"answers": [{"questionId": "...", "selectedOptionIndex": 0}]}`
- **Get Result**
  - `GET /api/assessments/attempts/{attemptId}/result`

---

### 4. Interview Service
Manages mock interview sessions, answers, and feedback.

- **Create Session**
  - `POST /api/interviews/sessions`
  - Body: `{"userId": "...", "topicName": "...", "scheduledAt": "2026-04-10T10:00:00Z", "questions": [...]}`
- **Get Session**
  - `GET /api/interviews/sessions/{sessionId}`
- **Get User Sessions**
  - `GET /api/interviews/sessions/user/{userId}`
- **Submit Response**
  - `POST /api/interviews/sessions/{sessionId}/responses`
  - Body: `{"questionId": "...", "responseText": "..."}`
- **Add Feedback (Admin Only)**
  - `POST /api/interviews/sessions/{sessionId}/feedback`
  - Body: `{"overallRating": 5, "comments": "..."}`

---

### 5. Subscription Service
Manages subscription plans, checking out, and payments via Razorpay.

- **Get Plans**
  - `GET /api/subscriptions/plans`
- **Get My Subscription**
  - `GET /api/subscriptions/my/{userId}`
- **Subscribe**
  - `POST /api/subscriptions/subscribe`
  - Body: `{"userId": "...", "planId": "...", "email": "...", "fullName": "..."}`
- **Checkout**
  - `POST /api/subscriptions/checkout`
  - Body: `{"userId": "...", "planId": "...", "email": "...", "fullName": "..."}`
- **Razorpay Webhook**
  - `POST /api/subscriptions/webhook`
  - Headers: Requires `X-Razorpay-Signature`
  - Payload: Handles `payment.captured` events
- **Cancel Subscription**
  - `POST /api/subscriptions/cancel`
  - Body: `{"userId": "...", "email": "...", "fullName": "..."}`

---

### 6. Analytics Service
Tracks stats, overall performance, and activity logs.

- **Get User Performance**
  - `GET /api/analytics/performance/{userId}`
- **Get Topic Stats**
  - `GET /api/analytics/topics/{userId}`
- **Record Attempt**
  - `POST /api/analytics/record-attempt`
  - Body: `{"userId": "...", "topicId": "...", "score": 85}`
- **Log Activity**
  - `POST /api/analytics/log`
  - Body: `{"userId": "...", "activityType": "...", "description": "..."}`
- **Get Activity Logs**
  - `GET /api/analytics/activity/{userId}`

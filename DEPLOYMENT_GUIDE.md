# 🚀 Intervyo Platform - Complete Step-by-Step Deployment Guide

This guide will walk you through deploying the complete **Intervyo** system (Angular 18 Frontend, 7 .NET Microservices, SQL Databases, RabbitMQ, Google Gemini AI, and Razorpay) to get a live link accessible to anyone.

---

## 📁 1. Git & GitHub Repository Rules

### ✅ Files That SHOULD Be Pushed to GitHub
- All backend C# source code (`backend/src/...`)
- All frontend Angular source code (`frontend/src/...`, `frontend/package.json`, `frontend/tailwind.config.js`, `frontend/angular.json`)
- Multi-stage Dockerfiles (`backend/src/ApiGateway/Dockerfile`, `backend/src/Services/*/Dockerfile`)
- Microservices solution files (`backend/Intervyo.slnx`, `*.csproj`)
- Seeding data & collections (`session_topics.csv`, `Intervyo_Microservices.postman_collection.json`)
- Orchestration & documentation (`docker-compose.yml`, `.env.example`, `.gitignore`, `README.md`)

### ❌ Files That MUST NOT Be Pushed to GitHub
- Local secrets & environment files containing live credentials (`.env`, `appsettings.Production.json`, `appsettings.Local.json`)
- C# build binaries (`bin/`, `obj/`, `*.dll`, `*.exe`, `*.pdb`)
- Node.js & Angular build outputs (`node_modules/`, `.angular/`, `dist/`, `*.log`, `*.err`)
- IDE metadata (`.vs/`, `.vscode/`, `*.user`, `*.suo`)

> [!TIP]
> The root `.gitignore` file created in your workspace automatically prevents these sensitive and build-output files from being committed.

---

## 🐙 Step 1: Push Code to GitHub

1. Initialize git and check status:
   ```bash
   git status
   ```
2. Add all sanitized files to staging:
   ```bash
   git add .
   ```
3. Commit your codebase:
   ```bash
   git commit -m "Chore: Prepare Intervyo platform for live deployment with Docker and Angular env"
   ```
4. Push to your GitHub repository:
   ```bash
   git remote add origin https://github.com/YOUR_GITHUB_USERNAME/intervyo.git
   git branch -M main
   git push -u origin main
   ```

---

## 🗄️ Step 2: Database Setup (Cloud SQL Server / PostgreSQL)

Intervyo microservices automatically run **EF Core Migrations** on startup (`db.Database.MigrateAsync()`), so database tables will be auto-created upon first connection!

### Option A: Free PostgreSQL / SQL Server on Railway.app / Render
1. Go to [Railway.app](https://railway.app) or [Render.com](https://render.com).
2. Click **New Project** -> **Provision Database** -> **PostgreSQL** or **SQL Server**.
3. Copy the production Connection String (e.g. `Server=...,Database=...,User Id=...,Password=...`).

---

## 🐰 Step 3: RabbitMQ Broker Setup (CloudAMQP)

Subscription Service uses RabbitMQ for publishing saga events.

1. Go to [CloudAMQP.com](https://www.cloudamqp.com/) and create a free account.
2. Create a new instance (Select the **Lemur** free plan).
3. Copy your CloudAMQP **AMQP URL** or host/username/password credentials from the dashboard:
   - HostName: `snoop.rmq.cloudamqp.com` (Example)
   - Port: `5672`
   - Username: `<your_instance_user>`
   - Password: `<your_instance_password>`

---

## 🐳 Step 4: Deploying Backend Microservices & API Gateway

### Option A: Deployment via Docker Compose on Cloud VPS (DigitalOcean / Hetzner / AWS EC2) - *Recommended*

1. Provision a Cloud VPS (Ubuntu 24.04 LTS, \$4-\$6/mo).
2. SSH into your server and clone your GitHub repository:
   ```bash
   git clone https://github.com/YOUR_GITHUB_USERNAME/intervyo.git
   cd intervyo
   ```
3. Create your live `.env` file using the provided template:
   ```bash
   cp .env.example .env
   nano .env
   ```
4. Update `.env` with your real keys:
   - `GEMINI_API_KEY`: Your Google Gemini API Key
   - `RAZORPAY_KEY_ID`: Your Razorpay Key ID
   - `RAZORPAY_KEY_SECRET`: Your Razorpay Key Secret
   - `SMTP_PASSWORD`: Your Gmail App Password
   - `JWT_SECRET`: A secure 32+ character random string
5. Launch all 7 microservices + SQL Server + RabbitMQ in 1 command:
   ```bash
   docker compose up -d --build
   ```
6. Verify containers are running healthily:
   ```bash
   docker compose ps
   ```
   *Your API Gateway will now be live on `http://YOUR_SERVER_IP:5000` or `https://api.yourdomain.com`!*

---

### Option B: Platform-as-a-Service Deployment (Render.com / Railway.app)

1. Connect your GitHub repository to **Render.com** or **Railway.app**.
2. Deploy each Dockerfile located under `backend/src/`:
   - `ApiGateway` (Port 8080 mapped to Gateway service)
   - `Identity`, `Assessment`, `Interview`, `Subscription`, `Analytics`, `Notification`
3. Configure the environment variables on each service dashboard:
   - `Gemini__ApiKey`
   - `EmailSettings__Password`
   - `Razorpay__KeyId`, `Razorpay__KeySecret`
   - `ConnectionStrings__DefaultConnection`

---

## 🌐 Step 5: Deploying Angular 18 Frontend (Vercel / Netlify)

1. Open `frontend/src/environments/environment.prod.ts` and set `apiBaseUrl` to your live backend API Gateway URL:
   ```typescript
   export const environment = {
     production: true,
     apiBaseUrl: 'https://YOUR_BACKEND_GATEWAY_URL/api',
     geminiApiKey: 'YOUR_GEMINI_API_KEY',
     razorpayKey: 'YOUR_RAZORPAY_KEY_ID'
   };
   ```
2. Push changes to GitHub:
   ```bash
   git add frontend/src/environments/environment.prod.ts
   git commit -m "Update production API URL"
   git push
   ```
3. Go to [Vercel.com](https://vercel.com) or [Netlify.com](https://netlify.com):
   - Click **Add New Project** -> Import your GitHub repository.
   - Set **Root Directory**: `frontend`
   - Set **Framework Preset**: Angular
   - Set **Build Command**: `npm run build`
   - Set **Output Directory**: `dist/frontend/browser` (or `dist/frontend`)
4. Click **Deploy**.

🎉 **Vercel will generate your live link** (e.g. `https://intervyo-app.vercel.app`)!

---

## 💳 Step 6: Razorpay Webhook Configuration

1. Log into your [Razorpay Dashboard](https://dashboard.razorpay.com/).
2. Navigate to **Settings** -> **Webhooks** -> **Add New Webhook**.
3. Set Webhook URL to:
   `https://YOUR_BACKEND_GATEWAY_URL/api/subscriptions/webhook`
4. Select active event: `payment.captured`.
5. Copy Secret and set it as `RAZORPAY_WEBHOOK_SECRET` in your backend environment variables.

---

## 📋 Summary Checklist Before Going Live

| Area | Verified Item | Status |
| :--- | :--- | :---: |
| **Git** | Verified no passwords or `.env` pushed to GitHub | ✅ |
| **Backend** | API Gateway running on port `5000` / HTTPS | ✅ |
| **Database** | SQL databases connected & EF migrations applied | ✅ |
| **AI** | Google Gemini API Key configured in `appsettings`/`.env` | ✅ |
| **Billing** | Razorpay test/live key pair & webhook set | ✅ |
| **Email** | SMTP app password verified for sending scorecards | ✅ |
| **Frontend** | Angular deployed on Vercel/Netlify with live API URL | ✅ |

Your Intervyo platform is ready to serve candidates worldwide! 🚀

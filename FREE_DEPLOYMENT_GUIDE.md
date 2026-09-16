# 🆓 100% Free Deployment Guide for Intervyo

You do **NOT** need to pay a single dollar or enter a credit card to get your Intervyo project live on the internet!

Here is the exact **100% FREE stack** to host your entire system with a public HTTPS link:

```text
┌───────────────────────────────────┬───────────────────────────┬──────────────┐
│ Component                         │ Provider                  │ Cost         │
├───────────────────────────────────┼───────────────────────────┼──────────────┤
│ 🌐 Angular Frontend               │ Vercel                    │ $0.00        │
│ ⚙️ Backend API Gateway & Services │ Render.com / Koyeb        │ $0.00        │
│ 🗄️ Online SQL Database            │ MonsterASP / Render DB    │ $0.00        │
│ 🐰 RabbitMQ Broker                │ CloudAMQP (Lemur Plan)    │ $0.00        │
│ 🤖 Google Gemini AI               │ Google AI Studio          │ $0.00        │
└───────────────────────────────────┴───────────────────────────┴──────────────┘
```

---

## 🚀 Step 1: Get Free RabbitMQ (CloudAMQP)

1. Go to **[CloudAMQP.com](https://www.cloudamqp.com/)** and sign up for free (no credit card required).
2. Click **Create New Instance**.
3. Select the **Lemur (Free)** plan.
4. Name your project `intervyo-rabbitmq` and click **Create**.
5. Click on your instance and copy the **URL** (looks like `amqps://user:pass@snoop.rmq.cloudamqp.com/vhost`).

---

## 🗄️ Step 2: Get a Free Online Database (MonsterASP.net / Render)

Since Intervyo uses SQL Server (MSSQL), **MonsterASP.net** provides a 100% free online SQL Server database:

1. Go to **[MonsterASP.net](https://www.monsterasp.net/)** and register a free account.
2. Under **Databases**, click **Create MS SQL Database**.
3. Name your database `IdentityDb` (and repeat for `AssessmentDb`, `InterviewDb`, `SubscriptionDb`, `AnalyticsDb` or use a unified connection string).
4. Copy your database connection string:
   `Server=mssql.monsterasp.net;Database=db_name;User Id=db_user;Password=db_pass;`

---

## 🐳 Step 3: Deploy Backend Services Free on Render.com

**Render.com** lets you host Docker containers for \$0/month forever.

1. Go to **[Render.com](https://render.com/)** and sign up for free using your GitHub account.
2. Click **New +** -> **Web Service**.
3. Connect your GitHub repository (`intervyo`).
4. Set **Root Directory**: `backend`
5. Set **Environment**: `Docker`
6. Set **Dockerfile Path**: `src/ApiGateway/Dockerfile`
7. In the **Environment Variables** section, add your free secrets:
   - `ConnectionStrings__DefaultConnection`: *(Your free database string from Step 2)*
   - `Gemini__ApiKey`: *(Your free key from Google AI Studio)*
   - `JWT_SECRET`: `IntervyoSuperSecretKeyThatIsAtLeast32CharactersLong!`
   - `RabbitMQ__HostName`: *(Host from CloudAMQP in Step 1)*
8. Click **Create Web Service**.

🎉 Render will build your Docker container and give you a free live backend URL:
👉 `https://intervyo-api.onrender.com`

---

## 🌐 Step 4: Deploy Frontend Free on Vercel

1. Open `frontend/src/environments/environment.prod.ts` on your computer.
2. Update `apiBaseUrl` with your new free Render API URL:
   ```typescript
   export const environment = {
     production: true,
     apiBaseUrl: 'https://intervyo-api.onrender.com/api',
     geminiApiKey: 'YOUR_FREE_GEMINI_API_KEY',
     razorpayKey: 'rzp_test_YOUR_KEY'
   };
   ```
3. Push to GitHub:
   ```bash
   git add .
   git commit -m "Update production API URL to Render"
   git push
   ```
4. Go to **[Vercel.com](https://vercel.com/)** and sign in with GitHub.
5. Click **Add New** -> **Project** -> Select `intervyo`.
6. Set **Root Directory**: `frontend`
7. Set **Framework**: Angular
8. Click **Deploy**.

🎉 **You now have your live website link for $0.00!**
👉 `https://intervyo.vercel.app`

---

## 💡 Quick Tips for Free Tier Hosting

- **No Credit Card Required**: None of the tools listed above (Vercel, Render, CloudAMQP, Google AI Studio, MonsterASP) require a credit card for their free plans.
- **Auto-Sleep on Render**: Free backend web services on Render go to sleep after 15 minutes of inactivity. When someone opens your website, the first request takes ~20 seconds to wake up the server. Subsequent requests are fast!
- **Auto-Deployments**: Whenever you push code to GitHub (`git push`), both Vercel and Render will automatically update your live site for free!

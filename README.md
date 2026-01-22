# Orion - Full-Stack Microsoft Entra + Azure SQL

A **production-ready** monorepo with Next.js 16 frontend, ASP.NET Core 10 backend, Microsoft Entra authentication, and Entra-only Azure SQL.

**Status**: ✅ Ready to run locally | **Config**: ✅ All filled in | **Roles**: Items.ReadWrite & Items.Read

---

## 📋 Table of Contents

1. [Quick Start](#-quick-start-3-steps)
2. [Features](#-features)
3. [Your Configuration](#-your-configuration)
4. [Architecture](#-architecture)
5. [Setup Guide](#-detailed-setup-guide)
6. [How Roles Work](#-how-roles-work)
7. [API Reference](#-api-reference)
8. [Database Schema](#-database-schema)
9. [Troubleshooting](#-troubleshooting)
10. [File Structure](#-file-structure)

---

## 🚀 Quick Start (3 Steps)

### 1️⃣ Grant SQL Access (2 minutes)

```bash
az login
az account show --query user.id -o tsv
```

Copy your OID, then in **Azure Portal** → **SQL Database OrionDB** → **Query Editor**, run:

```sql
CREATE USER [50a7a1b1-f98b-4281-ad86-a0ab43235d6b] FROM EXTERNAL PROVIDER;
ALTER ROLE db_owner ADD MEMBER [50a7a1b1-f98b-4281-ad86-a0ab43235d6b];
```

### 2️⃣ Run Backend (Terminal 1)

```bash
cd /Users/lina/Workspace/Orion/server
dotnet restore
dotnet ef database update
dotnet run
```

✅ Expected: "Now listening on: https://localhost:5001"

### 3️⃣ Run Frontend (Terminal 2)

```bash
cd /Users/lina/Workspace/Orion/web
pnpm install
pnpm dev
```

✅ Expected: "Local: http://localhost:3000"

Then open **http://localhost:3000** and sign in with Microsoft!

---

## ✨ Features

### Authentication & Authorization
- ✅ Microsoft Entra login (MSAL)
- ✅ JWT bearer token validation
- ✅ Two access levels: **Items.ReadWrite** (write) & **Items.Read** (read-only)
- ✅ Role-based access control (RBAC)
- ✅ Auto-user creation on first login

### Frontend (Next.js 16 + React 19)
- ✅ SPA with MSAL authentication
- ✅ Token acquisition with delegated scope
- ✅ Microsoft Graph integration (user profile, avatar)
- ✅ Items CRUD UI (create/edit/delete)
- ✅ RBAC-aware UI (hide write controls for read-only users)
- ✅ Loading states and error handling

### Backend (ASP.NET Core 10)
- ✅ JWT validation (issuer + audience + signature)
- ✅ Role extraction from token claims
- ✅ RBAC enforcement at API layer
- ✅ EF Core with auto-migrations
- ✅ CORS configured for localhost:3000

### Database (Azure SQL)
- ✅ Entra-only authentication (no SQL passwords)
- ✅ Token-based access using `DefaultAzureCredential`
- ✅ Auto-schema creation via EF migrations
- ✅ Three tables: Users, Items, AuditLogs
- ✅ AuditLog tracking on all mutations

---

## 📊 Your Configuration

All values are **already filled in**:

```
Tenant ID:        f589fef6-207c-4a96-af0f-648b02218b1b
SPA Client ID:    91770f31-0271-4eee-8dd9-678c57326b07
API Client ID:    5f574afe-b0a0-4a3c-94a1-63b1e35ebde8
SQL Server:       orion-sql-lina.database.windows.net
Database:         OrionDB
API Scope:        api://5f574afe-b0a0-4a3c-94a1-63b1e35ebde8/Data.Read
Web Port:         3000
API Port:         5001

App Roles:
├─ Items.ReadWrite (ID: 52302b49-2a88-4d86-80ae-30730671afed)
│  └─ Write access to Items API
│
└─ Items.Read (ID: 04eb1c50-9d5b-40ec-acc6-e1f2db620aaa)
   └─ Read-only access to Items API
```

**Backend**: `server/appsettings.json`  
**Frontend**: `web/.env.local`

---

## 🔄 Architecture

```
┌─────────────────────────────────────┐
│  Browser (http://localhost:3000)    │
│  Next.js 16 + React 19 + MSAL      │
│  • Login with Microsoft             │
│  • Show items, create/edit/delete   │
│  • Role-aware UI controls           │
└──────────────┬──────────────────────┘
               │ HTTPS + Bearer Token
               │ Scope: api://5f574afe.../Data.Read
               ▼
┌──────────────────────────────────────┐
│  API (https://localhost:5001)        │
│  ASP.NET Core 10 + EF Core          │
│  • Validate JWT                      │
│  • Extract role from token           │
│  • Auto-create user on first login   │
│  • Enforce RBAC (Items.ReadWrite ok, │
│    Items.Read read-only)             │
│  • POST/PUT/DELETE require write     │
│  • GET works for all roles           │
└──────────────┬──────────────────────┘
               │ HTTPS + Bearer Token
               │ Scope: https://database.windows.net/.default
               ▼
┌──────────────────────────────────────┐
│  Azure SQL (Entra-only)              │
│  • orion-sql-lina.database.windows.net│
│  • Database: OrionDB                 │
│  • Users, Items, AuditLogs tables    │
│  • No SQL passwords                  │
└──────────────────────────────────────┘
```

---

## 📖 Detailed Setup Guide

### Prerequisites

- ✅ Azure subscription with SQL Server access
- ✅ .NET 10 SDK (`dotnet --version`)
- ✅ pnpm (`pnpm --version`)
- ✅ Azure CLI (`az --version`)
- ✅ Entra AD admin set on SQL Server (see troubleshooting if needed)
- ✅ App roles created (Items.ReadWrite & Items.Read)
- ✅ Users assigned to one of the roles

### Step 1: Verify Prerequisites in Azure

1. **SQL Server Networking**
   - Go to **SQL servers** → **orion-sql-lina** → **Networking**
   - Ensure **"Deny public network access"** is **OFF**
   - Add your IP if needed: **"+ Add your client IPv4 address"**

2. **Entra AD Admin**
   - Go to **SQL servers** → **orion-sql-lina** → **Microsoft Entra ID**
   - Ensure you're set as the admin (zhaolina.biz@outlook.com)

3. **App Roles**
   - Go to **App registrations** → **orion-web**
   - Click **App roles** (left sidebar)
   - Verify `Items.ReadWrite` and `Items.Read` exist

4. **User Assignments**
   - Go to **Enterprise applications** → **orion-web**
   - Click **Users and groups**
   - Verify you're assigned to `Items.ReadWrite` or `Items.Read`

### Step 2: Get Your OID

```bash
az login
az account show --query user.id -o tsv
```

This outputs your **Object ID (OID)** - you'll need it for SQL access.

### Step 3: Grant SQL Database Access

1. Go to **Azure Portal** → **SQL databases** → **OrionDB**
2. Click **Query Editor** tab (left sidebar)
3. Sign in with your Azure account
4. Run this SQL (replace with your OID):

```sql
CREATE USER [50a7a1b1-f98b-4281-ad86-a0ab43235d6b] FROM EXTERNAL PROVIDER;
ALTER ROLE db_owner ADD MEMBER [50a7a1b1-f98b-4281-ad86-a0ab43235d6b];
```

✅ You should see: "Command(s) completed successfully"

### Step 4: Configure & Run Backend

```bash
cd /Users/lina/Workspace/Orion/server

# Check config is filled
cat appsettings.json | grep -E "TenantId|ClientId|Server|Database"

# Install packages
dotnet restore

# Create database schema
dotnet ef database update

# Run backend
dotnet run
```

✅ Expected output:
```
info: Microsoft.AspNetCore.Hosting.Diagnostics
      Now listening on: https://localhost:5001
```

Keep this terminal running!

### Step 5: Configure & Run Frontend

**Open a NEW terminal:**

```bash
cd /Users/lina/Workspace/Orion/web

# Check config is filled
cat .env.local | grep NEXT_PUBLIC

# Install packages (first time only)
pnpm install

# Run frontend
pnpm dev
```

✅ Expected output:
```
▲ Next.js 16.1.4
- Local:        http://localhost:3000
```

Keep this terminal running!

### Step 6: Test End-to-End

1. **Open** http://localhost:3000 in browser
2. **Click** "Sign in with Microsoft"
3. **Sign in** with your Azure account (zhaolina.biz@outlook.com)
4. **You should see:**
   - Your profile (name, email, avatar)
   - Your role: **Items.ReadWrite** or **Items.Read**
   - If **Items.ReadWrite**: Create/Edit/Delete buttons visible ✅
   - If **Items.Read**: Read-only view, no write buttons ✅

5. **Test CRUD** (if you have Items.ReadWrite):
   - Create item: Enter title + content → "Create Item" button
   - Read: Items appear in list
   - Update: Click "Edit" → modify → "Update Item"
   - Delete: Click "Delete" button

6. **Verify Database**:
   - Open **Query Editor** in Azure Portal
   - Run: `SELECT * FROM dbo.Users;`
   - Run: `SELECT * FROM dbo.Items;`
   - Run: `SELECT * FROM dbo.AuditLogs;`

---

## 🔑 How Roles Work

### Two Access Levels

Your system uses **two app roles** for granular access control:

| Role | What They Can Do | Where It Comes From |
|------|------------------|-------------------|
| **Items.ReadWrite** | Read + Create + Edit + Delete items | Web App app role |
| **Items.Read** | Read items only (read-only) | Web App app role |

### Token Flow

```
1. User signs in with Microsoft
   ↓
2. Entra checks: does user have Items.ReadWrite or Items.Read role?
   ↓
3. Entra issues JWT with role in token:
   {
     "roles": ["Items.ReadWrite"],
     "aud": "5f574afe-b0a0-4a3c-94a1-63b1e35ebde8",
     ...
   }
   ↓
4. Frontend stores token in localStorage
   ↓
5. Frontend calls API with: Authorization: Bearer <token>
   ↓
6. Backend validates JWT (issuer + audience + signature)
   ↓
7. Backend extracts role from token claim
   ↓
8. On FIRST LOGIN: User auto-created in DB with role from token
   On SUBSEQUENT LOGINS: User role updated if token role changed
   ↓
9. API checks role for each request:
   - GET /api/items: ✅ Both roles allowed
   - POST /api/items: ✅ Only Items.ReadWrite allowed
   - PUT /api/items/{id}: ✅ Only Items.ReadWrite allowed
   - DELETE /api/items/{id}: ✅ Only Items.ReadWrite allowed
```

### Managing Roles

#### Assign Write Access (Items.ReadWrite)

1. **Azure Portal** → **Enterprise applications** → **orion-web**
2. **Users and groups** → **Add user/group**
3. Select user → Role: **Items.ReadWrite** → **Assign**
4. Wait **5-10 minutes** for token to refresh
5. User's next login includes `roles: ["Items.ReadWrite"]`

#### Assign Read-Only (Items.Read)

1. **Enterprise applications** → **orion-web** → **Users and groups**
2. **Add user/group**
3. Select user → Role: **Items.Read** → **Assign**
4. Wait **5-10 minutes**
5. User's next login includes `roles: ["Items.Read"]`

#### Revoke All Access

1. **Enterprise applications** → **orion-web** → **Users and groups**
2. Find user → Click **X** to remove
3. User loses all access on next login

---

## 📡 API Reference

All endpoints require `Authorization: Bearer <token>` header.

### GET /api/me
Returns current user profile.

**Response:**
```json
{
  "id": 1,
  "oid": "50a7a1b1-f98b-4281-ad86-a0ab43235d6b",
  "email": "zhaolina.biz@outlook.com",
  "name": "Lina Zhao",
  "role": "ItemsReadWrite"
}
```

### GET /api/items
Get all items. **Any role allowed**.

**Response:**
```json
[
  {
    "id": 1,
    "title": "My First Item",
    "content": "Description here",
    "createdBy": "Lina Zhao",
    "createdAt": "2024-01-23T10:00:00Z"
  }
]
```

### POST /api/items
Create new item. **Items.ReadWrite only**.

**Request Body:**
```json
{
  "title": "New Item",
  "content": "Description"
}
```

**Response:** `201 Created`
```json
{
  "id": 2,
  "title": "New Item",
  "content": "Description"
}
```

### PUT /api/items/{id}
Update item. **Items.ReadWrite only**.

**Request Body:**
```json
{
  "title": "Updated Title",
  "content": "Updated content"
}
```

**Response:**
```json
{
  "id": 2,
  "title": "Updated Title",
  "content": "Updated content"
}
```

### DELETE /api/items/{id}
Delete item. **Items.ReadWrite only**.

**Response:** `204 No Content`

---

## 🗄️ Database Schema

Auto-created by EF Core on first run.

```sql
-- Users table (role-based access control)
CREATE TABLE dbo.Users (
  Id INT PRIMARY KEY IDENTITY(1,1),
  Oid NVARCHAR(256) UNIQUE NOT NULL,
  Email NVARCHAR(256) NOT NULL,
  Name NVARCHAR(256) NOT NULL,
  Role INT NOT NULL DEFAULT 0,  -- 0=ItemsRead, 1=ItemsReadWrite
  CreatedAt DATETIME NOT NULL,
  UpdatedAt DATETIME NOT NULL
);

-- Items table (read/write by ItemsReadWrite, read-only by ItemsRead)
CREATE TABLE dbo.Items (
  Id INT PRIMARY KEY IDENTITY(1,1),
  Title NVARCHAR(512) NOT NULL,
  Content NVARCHAR(MAX) NOT NULL,
  CreatedByUserId INT NOT NULL,
  CreatedAt DATETIME NOT NULL,
  UpdatedByUserId INT,
  UpdatedAt DATETIME,
  FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id),
  FOREIGN KEY (UpdatedByUserId) REFERENCES dbo.Users(Id)
);

-- AuditLogs table (tracks all mutations)
CREATE TABLE dbo.AuditLogs (
  Id INT PRIMARY KEY IDENTITY(1,1),
  ActorUserId INT NOT NULL,
  Action NVARCHAR(50) NOT NULL,  -- Create, Update, Delete
  Entity NVARCHAR(50) NOT NULL,  -- Item, User
  EntityId INT NOT NULL,
  Payload NVARCHAR(MAX),  -- JSON of changes
  CreatedAt DATETIME NOT NULL,
  FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(Id)
);
```

---

## 🆘 Troubleshooting

### "Cannot connect to Azure SQL"

**Cause**: Public network access disabled or firewall blocking.

**Fix:**
1. Go to **SQL servers** → **orion-sql-lina** → **Networking**
2. Toggle **"Deny public network access"** to **OFF**
3. OR add your IP: **"+ Add your client IPv4 address"**

### "Principal could not be found" (SQL error)

**Cause**: Entra AD admin not set on SQL Server.

**Fix:**
1. Go to **SQL servers** → **orion-sql-lina** → **Microsoft Entra ID**
2. Click **"Set admin"**
3. Search and select: **zhaolina.biz@outlook.com**
4. Click **Save**
5. Wait 2-3 minutes
6. Try SQL command again

### "401 Unauthorized" from API

**Cause**: Token invalid or not being sent.

**Fix:**
1. Open **DevTools** → **Network** tab
2. Check API request headers have: `Authorization: Bearer <token>`
3. If missing, MSAL token acquisition failed
4. Try: Clear browser cache → sign out → sign back in
5. Check browser console for MSAL errors

### "User not found in database"

**Cause**: User created in Entra but not yet in app DB.

**Fix**: Auto-creation happens on first API call. Try:
1. Reload the page
2. Make a new API request (e.g., fetch items)
3. User should be created

### "Role not showing as Items.ReadWrite"

**Cause**: Role changes take 5-10 minutes to appear in token.

**Fix:**
1. Clear browser cache: **Ctrl+Shift+Delete** (Windows) or **Cmd+Shift+Delete** (Mac)
2. Delete localhost cookies
3. Close and reopen browser
4. Sign in again
5. Wait up to 10 minutes for token refresh

### "SSL certificate error" on HTTPS

**Cause**: Dev cert not trusted.

**Fix:**
```bash
dotnet dev-certs https --trust
cd /Users/lina/Workspace/Orion/server
dotnet run
```

### "CORS error" from frontend

**Cause**: API origin not in CORS allowlist.

**Fix:**
1. Check `server/appsettings.json`:
   ```json
   "Cors": {
     "AllowedOrigins": [
       "http://localhost:3000",
       "https://localhost:3000"
     ]
   }
   ```
2. Restart backend: `dotnet run`

### Package version conflicts

**Cause**: NuGet dependency version mismatch.

**Fix:**
```bash
cd /Users/lina/Workspace/Orion/server
dotnet add package Azure.Identity --version 1.14.2
dotnet restore
dotnet build
```

---

## 📂 File Structure

```
Orion/
├── README.md (this file)
├── Orion.sln
│
├── server/                          (ASP.NET Core 10 API)
│   ├── Program.cs                   ← DI setup, JWT auth, middleware
│   ├── appsettings.json             ← Config (filled with your values)
│   ├── server.csproj                ← NuGet packages
│   ├── Models/
│   │   ├── AppUser.cs               ← User with role (ItemsRead/ItemsReadWrite)
│   │   ├── Item.cs                  ← Item entity
│   │   └── AuditLog.cs              ← Audit log entity
│   ├── Data/
│   │   ├── AppDbContext.cs          ← EF Core DbContext
│   │   ├── SqlTokenProvider.cs      ← Gets Entra token for SQL
│   │   └── SqlConnectionInterceptor.cs ← Injects token into SQL connection
│   ├── Services/
│   │   └── UserContextService.cs    ← Extracts roles from token, auto-creates users
│   ├── Controllers/
│   │   ├── ItemsController.cs       ← CRUD endpoints + RBAC
│   │   └── MeController.cs          ← GET /api/me endpoint
│   └── Middleware/
│       └── UserContextMiddleware.cs  ← Populates user context from token
│
└── web/                             (Next.js 16 SPA)
    ├── README.md
    ├── package.json                 ← Dependencies (MSAL, Graph, etc.)
    ├── .env.local                   ← Config (filled with your values)
    ├── tsconfig.json
    ├── next.config.ts
    ├── app/
    │   ├── page.tsx                 ← Main UI (login, items, CRUD)
    │   ├── page.module.css          ← Styling
    │   ├── layout.tsx
    │   └── globals.css
    └── lib/
        ├── msal-config.ts           ← MSAL setup with scopes
        ├── hooks.ts                 ← useAuth, useFetchProfile, useGraph
        └── api.ts                   ← HTTP client for backend API
```

---

## 🔐 Security Features

- ✅ **JWT Validation**: Issuer, audience, and signature checked
- ✅ **Role-Based RBAC**: Enforced at API layer
- ✅ **No SQL Passwords**: Entra-only auth with token-based access
- ✅ **Bearer Token Flow**: Stateless, RESTful architecture
- ✅ **CORS Configured**: Restricted to localhost:3000
- ✅ **AuditLog**: All mutations tracked with actor OID
- ✅ **Token Refresh**: Automatic via MSAL

---

## 🎯 Next Steps

1. ✅ Grant SQL access (1 SQL command)
2. ✅ Run backend (`dotnet run`)
3. ✅ Run frontend (`pnpm dev`)
4. ✅ Sign in at http://localhost:3000
5. ✅ Test CRUD operations
6. ✅ Query database to see Users, Items, AuditLogs
7. (Optional) Assign another user Items.Read role and test
8. (Optional) Deploy to Azure App Service + Static Web Apps

---

## 📚 Technologies

### Frontend
- **Next.js 16** - React framework
- **React 19** - UI library
- **MSAL for JavaScript** - Authentication
- **Microsoft Graph Client** - Profile/avatar
- **TypeScript** - Type safety

### Backend
- **ASP.NET Core 10** - Web API
- **Entity Framework Core 10** - ORM
- **Azure.Identity** - Entra token provider
- **System.IdentityModel.Tokens.Jwt** - JWT validation

### Infrastructure
- **Azure SQL Database** - Entra-only auth
- **Microsoft Entra** - Identity provider
- **Azure App Registrations** - OAuth config

---

## ✅ Checklist

Before going live:

- [ ] SQL Server public access enabled or firewall configured
- [ ] Entra AD admin set on SQL Server
- [ ] App roles created (Items.ReadWrite & Items.Read)
- [ ] Users assigned to appropriate roles
- [ ] OID granted SQL access (CREATE USER)
- [ ] Backend running (`dotnet run`)
- [ ] Frontend running (`pnpm dev`)
- [ ] Can sign in at http://localhost:3000
- [ ] Profile displays correctly (name, email, avatar, role)
- [ ] CRUD operations work according to your role
- [ ] AuditLog tracking working

---

## 📞 Support

- **Setup issues**: See Troubleshooting section above
- **Azure Entra docs**: [learn.microsoft.com/en-us/entra](https://learn.microsoft.com/en-us/entra)
- **MSAL.js docs**: [GitHub MSAL](https://github.com/AzureAD/microsoft-authentication-library-for-js)
- **EF Core docs**: [learn.microsoft.com/en-us/ef/core](https://learn.microsoft.com/en-us/ef/core)

---

## 🎉 Summary

✅ **Full-stack system implemented**  
✅ **All configuration filled in**  
✅ **Two access levels** (Items.ReadWrite & Items.Read)  
✅ **Token-based RBAC** (no email/OID allowlist)  
✅ **Entra-only SQL** (no passwords)  
✅ **Auto-user creation** on first login  
✅ **AuditLog tracking** on all mutations  
✅ **Ready to run locally and deploy to Azure**  

**Let's go!** 🚀

---

*Created: January 2026*  
*Status: ✅ READY TO DEPLOY*  
*Roles: Items.ReadWrite & Items.Read*

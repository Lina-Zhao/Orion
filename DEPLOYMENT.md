# Deployment Configuration

This guide provides comprehensive setup instructions for deploying the Orion web application to Azure App Service using Docker containers and GitHub Actions.

## Overview

The deployment pipeline uses:

- **GitHub Actions**: CI/CD automation
- **Azure Container Registry (ACR)**: Docker image storage
- **Azure App Service**: Container hosting
- **Docker**: Multi-stage builds for optimized images

## Quick Start

### Prerequisites

- Azure subscription with active billing
- GitHub repository with Admin access
- Azure CLI installed locally (optional but recommended)

### 5-Minute Setup

1. **Create Azure resources** (see Azure Portal Setup section)
2. **Add GitHub secrets** (see GitHub Configuration section)
3. **Push code to main** or trigger workflow manually
4. **Monitor deployment** in GitHub Actions → Workflows

---

## Docker Configuration

### Multi-Stage Build Strategy

The [Dockerfile](web/Dockerfile) uses three stages:

1. **deps**: Installs all dependencies (both prod and dev)
2. **builder**: Compiles the Next.js application
3. **production**: Runtime image with only production dependencies

**Benefits:**

- Smaller final image size (~200MB vs ~500MB)
- Faster deployments
- Improved security with non-root user
- Health checks included

### Building Locally

```bash
cd web

# Build production image
docker build -t orion-web:latest .

# Run locally
docker run -p 3000:3000 \
  -e NEXT_PUBLIC_API_BASE_URL=https://your-api.com \
  -e NEXT_PUBLIC_SPA_CLIENT_ID=your-client-id \
  -e NEXT_PUBLIC_TENANT_ID=your-tenant-id \
  orion-web:latest

# Visit http://localhost:3000
```

---

## Azure Portal Setup (Step by Step)

### Step 1: Create Resource Group

```bash
az group create \
  --name orion-rg \
  --location eastus
```

Or via Portal:

1. Azure Portal → Resource groups → Create
2. Name: `orion-rg`
3. Region: `East US` (or your preferred region)

### Step 2: Create Azure Container Registry (ACR)

**Via Azure CLI:**

```bash
az acr create \
  --resource-group orion-rg \
  --name orionregistry \
  --sku Standard \
  --location eastus
```

**Via Portal:**

1. Azure Portal → Create a resource → Container Registry
2. Resource Group: `orion-rg`
3. Registry name: `orionregistry` (must be globally unique, lowercase)
4. Location: `East US`
5. SKU: `Standard`
6. Create

**Get ACR Credentials:**

```bash
az acr credential show \
  --resource-group orion-rg \
  --name orionregistry
```

Save these values:

- `loginServer`: e.g., `orionregistry.azurecr.io`
- `username`
- `password`

### Step 3: Create Azure App Service Plan

**Via Azure CLI:**

```bash
az appservice plan create \
  --name orion-plan \
  --resource-group orion-rg \
  --sku B2 \
  --is-linux
```

**Via Portal:**

1. Azure Portal → App Service plans → Create
2. Resource Group: `orion-rg`
3. Name: `orion-plan`
4. Operating System: `Linux`
5. Region: `East US`
6. Pricing Tier: `B2` (Standard) for production, `B1` for testing
7. Create

### Step 4: Create Azure App Service (Docker Container)

**Via Azure CLI:**

```bash
az webapp create \
  --resource-group orion-rg \
  --plan orion-plan \
  --name orion-web-app \
  --deployment-container-image-name orionregistry.azurecr.io/web:latest
```

**Via Portal:**

1. Azure Portal → App Services → Create
2. Resource Group: `orion-rg`
3. Name: `orion-web-app` (globally unique)
4. Publish: `Docker Container`
5. Operating System: `Linux`
6. App Service Plan: `orion-plan`
7. Next → Docker
   - Image Source: `Azure Container Registry`
   - Registry: `orionregistry`
   - Image: `web`
   - Tag: `latest`
8. Create

### Step 5: Configure Container Settings

```bash
az webapp config container set \
  --name orion-web-app \
  --resource-group orion-rg \
  --docker-custom-image-name orionregistry.azurecr.io/web:latest \
  --docker-registry-server-url https://orionregistry.azurecr.io \
  --docker-registry-server-username <username> \
  --docker-registry-server-password <password>
```

### Step 6: Enable Container Logging

```bash
az webapp log config \
  --name orion-web-app \
  --resource-group orion-rg \
  --docker-container-logging filesystem
```

### Step 7: Configure App Settings

**Via Azure CLI:**

```bash
az webapp config appsettings set \
  --name orion-web-app \
  --resource-group orion-rg \
  --settings \
    NODE_ENV=production \
    WEBSITES_PORT=3000 \
    NEXT_PUBLIC_API_BASE_URL="https://your-backend-api.azurewebsites.net" \
    NEXT_PUBLIC_SPA_CLIENT_ID="your-azure-ad-client-id" \
    NEXT_PUBLIC_TENANT_ID="your-azure-ad-tenant-id"
```

**Via Portal:**

1. App Service → Settings → Configuration
2. Add New Application Setting for each:
   - `NODE_ENV` = `production`
   - `WEBSITES_PORT` = `3000`
   - `NEXT_PUBLIC_API_BASE_URL` = Your API URL
   - `NEXT_PUBLIC_SPA_CLIENT_ID` = Your Azure AD Client ID
   - `NEXT_PUBLIC_TENANT_ID` = Your Azure AD Tenant ID
3. Save

### Step 8: Create Service Principal

```bash
az ad sp create-for-rbac \
  --name OrionDeploymentSP \
  --role Contributor \
  --scopes /subscriptions/{SUBSCRIPTION_ID}/resourceGroups/orion-rg \
  --json-auth > azure_credentials.json
```

Copy the entire JSON output (keep it secure!)

### Step 9: Configure GitHub Repository Secrets

Go to GitHub Repository → Settings → Secrets and variables → Actions

Add these secrets:

| Secret Name                   | Value                             |
| ----------------------------- | --------------------------------- |
| `AZURE_CREDENTIALS`           | Full JSON from Step 8             |
| `AZURE_REGISTRY_LOGIN_SERVER` | `orionregistry.azurecr.io`        |
| `AZURE_REGISTRY_USERNAME`     | From ACR credentials              |
| `AZURE_REGISTRY_PASSWORD`     | From ACR credentials (access key) |
| `AZURE_APP_SERVICE_NAME`      | `orion-web-app`                   |

---

## GitHub Actions Workflow

### File Location

[`.github/workflows/deploy-web.yml`](.github/workflows/deploy-web.yml)

### Trigger Conditions

**Automatic:**

- Push to `main` branch with changes in `web/**` or workflow file

**Manual:**

- Go to Actions tab → Deploy Web App to Azure App Service → Run workflow

### Workflow Steps

1. **Build**: Compile Next.js application
2. **Push**: Upload Docker image to ACR with tags:
   - `latest`
   - Commit SHA
   - Short commit hash
3. **Deploy**: Update App Service with new image
4. **Verify**: Health check to confirm deployment

### Monitoring Deployments

1. GitHub → Actions tab
2. Click "Deploy Web App to Azure App Service"
3. Monitor real-time logs
4. Check for errors in each step

### View Application Logs

```bash
az webapp log tail \
  --name orion-web-app \
  --resource-group orion-rg
```

---

## Environment Variables

Configure these in Azure App Service (Settings → Configuration → Application settings):

```env
# Node.js Configuration
NODE_ENV=production
WEBSITES_PORT=3000

# Next.js Public Environment Variables
NEXT_PUBLIC_API_BASE_URL=https://your-api-domain.azurewebsites.net
NEXT_PUBLIC_SPA_CLIENT_ID=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
NEXT_PUBLIC_TENANT_ID=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
```

---

## Azure AD Configuration

### Register Application (if not already done)

1. Azure Portal → Azure Active Directory → App registrations → New registration
2. Name: `Orion Web App`
3. Supported account types: "Accounts in this organizational directory only"
4. Redirect URI: `https://orion-web-app.azurewebsites.net`
5. Register

### Add Redirect URIs

1. App registration → Authentication
2. Add Platform → Web
3. Redirect URIs:
   - `https://orion-web-app.azurewebsites.net`
   - `https://orion-web-app.azurewebsites.net/auth/callback`
   - `http://localhost:3000` (for local development)

### Grant API Permissions

1. API permissions → Add a permission
2. Microsoft Graph → Delegated permissions
3. Select: `User.Read`
4. Grant admin consent

---

## Scaling & Performance

### App Service Plan Sizes

| Plan | vCPU | RAM    | Use Case            |
| ---- | ---- | ------ | ------------------- |
| B1   | 1    | 1.75GB | Development/Testing |
| B2   | 2    | 3.5GB  | Production (small)  |
| B3   | 4    | 7GB    | Production (medium) |
| P1V2 | 1    | 3.5GB  | Premium with SSD    |

### Auto-scaling (Optional)

```bash
az monitor autoscale create \
  --resource-group orion-rg \
  --resource-name orion-plan \
  --resource-type "Microsoft.Web/serverfarms" \
  --min-count 1 \
  --max-count 3 \
  --name scale-rule
```

---

## Troubleshooting

### Application won't start

Check logs:

```bash
az webapp log tail --name orion-web-app --resource-group orion-rg
```

Common issues:

- Missing environment variables
- Incorrect PORT setting
- Node.js version incompatibility

### Deployment timeout

- Check Docker image size (should be ~200MB)
- Verify ACR connectivity
- Check App Service plan resources

### Health check failing

Ensure application responds to HTTP on port 3000:

```bash
# Local test
curl http://localhost:3000
```

### Environment variables not loaded

1. Verify in Portal: App Service → Configuration
2. Restart App Service
3. Check for typos in variable names

---

## Testing Deployment

### Local Validation

```bash
# Build image
docker build -t orion-web:test ./web

# Run container
docker run -p 3000:3000 \
  -e NODE_ENV=production \
  -e NEXT_PUBLIC_API_BASE_URL=https://api.example.com \
  -e NEXT_PUBLIC_SPA_CLIENT_ID=test-id \
  -e NEXT_PUBLIC_TENANT_ID=test-tenant \
  orion-web:test

# Test endpoint
curl http://localhost:3000
```

### Azure Testing

After deployment:

```bash
# Check app status
az webapp show \
  --name orion-web-app \
  --resource-group orion-rg \
  --query state

# Test endpoint
curl https://orion-web-app.azurewebsites.net
```

---

## Cleanup (When Needed)

```bash
# Delete entire resource group
az group delete \
  --name orion-rg \
  --yes --no-wait

# Or delete individual resources
az acr delete --name orionregistry --resource-group orion-rg --yes
az webapp delete --name orion-web-app --resource-group orion-rg
az appservice plan delete --name orion-plan --resource-group orion-rg --yes
```

---

## Additional Resources

- [Next.js Deployment Docs](https://nextjs.org/docs/deployment)
- [Azure App Service Docker Support](https://learn.microsoft.com/en-us/azure/app-service/configure-language-nodejs)
- [GitHub Actions Azure Login](https://github.com/Azure/login)
- [Azure Container Registry Best Practices](https://learn.microsoft.com/en-us/azure/container-registry/container-registry-best-practices)

---

## Support

For issues:

1. Check application logs: `az webapp log tail`
2. Review GitHub Actions workflow logs
3. Verify all secrets are correctly configured
4. Check Azure portal for resource health status

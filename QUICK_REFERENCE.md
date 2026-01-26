# Quick Reference - Next.js 16 + Azure App Service + Docker Deployment

## 📋 Pre-Deployment Checklist

- [ ] Azure subscription with active billing
- [ ] GitHub repository with Admin access
- [ ] Azure CLI installed (`az --version`)
- [ ] Docker installed locally (for testing)
- [ ] Code pushed to `main` branch

## 🚀 Quick Start (5 minutes)

### Option 1: Automated Setup (Recommended)

```bash
# Make script executable
chmod +x scripts/setup-azure.sh

# Run setup script
./scripts/setup-azure.sh

# Copy secrets to GitHub
# (Script will output all required secrets)
```

### Option 2: Manual Setup

Follow [DEPLOYMENT.md](../DEPLOYMENT.md) → Azure Portal Setup section

## 🔑 Required GitHub Secrets

```
AZURE_CREDENTIALS          (Full JSON from Service Principal)
AZURE_REGISTRY_LOGIN_SERVER (e.g., orionregistry.azurecr.io)
AZURE_REGISTRY_USERNAME     (ACR admin username)
AZURE_REGISTRY_PASSWORD     (ACR admin password)
AZURE_APP_SERVICE_NAME      (e.g., orion-web-app)
```

## 🎯 Environment Variables (App Service)

Set in Azure Portal → App Service → Configuration → Application settings:

```
NODE_ENV=production
WEBSITES_PORT=3000
NEXT_PUBLIC_API_BASE_URL=https://your-api.azurewebsites.net
NEXT_PUBLIC_SPA_CLIENT_ID=<your-azure-ad-client-id>
NEXT_PUBLIC_TENANT_ID=<your-azure-ad-tenant-id>
```

## 📚 Key Configuration Files

| File                                                                    | Purpose                               |
| ----------------------------------------------------------------------- | ------------------------------------- |
| [web/Dockerfile](../web/Dockerfile)                                     | Multi-stage Docker build (3 stages)   |
| [web/.dockerignore](../web/.dockerignore)                               | Files excluded from Docker image      |
| [web/next.config.ts](../web/next.config.ts)                             | Next.js config with standalone output |
| [.github/workflows/deploy-web.yml](../.github/workflows/deploy-web.yml) | GitHub Actions CI/CD pipeline         |
| [DEPLOYMENT.md](../DEPLOYMENT.md)                                       | Comprehensive deployment guide        |

## 🔍 Monitoring

### View Live Logs

```bash
az webapp log tail --name orion-web-app --resource-group orion-rg
```

### Check Deployment Status

```bash
az webapp show \
  --name orion-web-app \
  --resource-group orion-rg \
  --query state
```

### Test Endpoint

```bash
curl https://orion-web-app.azurewebsites.net
```

## 🧪 Local Testing

### Build Image

```bash
cd web
docker build -t orion-web:test .
```

### Run Container

```bash
docker run -p 3000:3000 \
  -e NEXT_PUBLIC_API_BASE_URL=https://api.example.com \
  -e NEXT_PUBLIC_SPA_CLIENT_ID=test-id \
  -e NEXT_PUBLIC_TENANT_ID=test-tenant \
  orion-web:test
```

### Access App

```
http://localhost:3000
```

## 🔧 Troubleshooting

### Application won't start

```bash
# Check logs
az webapp log tail --name orion-web-app --resource-group orion-rg

# Check if app is running
curl -v https://orion-web-app.azurewebsites.net
```

### Docker build fails

```bash
# Verify Dockerfile syntax
docker build --no-cache -t orion-web:test ./web

# Check image size
docker images orion-web
```

### Deployment timeout

- Check ACR connectivity
- Verify App Service plan has sufficient resources
- Monitor GitHub Actions logs

### Environment variables not loaded

```bash
# List all app settings
az webapp config appsettings list \
  --name orion-web-app \
  --resource-group orion-rg
```

## 📊 Cost Estimation (Monthly)

| Service            | Plan          | Cost           |
| ------------------ | ------------- | -------------- |
| App Service        | B2 (Standard) | ~$65           |
| Container Registry | Standard      | ~$10           |
| Storage (optional) | Pay-as-you-go | ~$5            |
| **Total**          |               | **~$80/month** |

(Use B1 for testing: ~$45/month)

## 🚀 Deployment Process

1. **Commit code** to main branch
2. **GitHub Actions** automatically triggers
3. **Docker image** builds (3 stages)
4. **Image pushed** to ACR
5. **App Service** pulls and runs container
6. **Health check** verifies deployment
7. ✅ App available at `https://orion-web-app.azurewebsites.net`

Typical deployment time: **3-5 minutes**

## 📖 Learn More

- [Next.js 16 Deployment Docs](https://nextjs.org/docs/deployment)
- [Azure App Service for Node.js](https://learn.microsoft.com/en-us/azure/app-service/configure-language-nodejs)
- [Docker Best Practices](https://docs.docker.com/develop/dev-best-practices/)
- [Azure Container Registry](https://learn.microsoft.com/en-us/azure/container-registry/)

## 🗑️ Cleanup

```bash
# Delete all resources
az group delete --name orion-rg --yes --no-wait
```

## ❓ FAQ

**Q: Can I deploy to staging first?**
A: Yes, modify the workflow input to select "staging" environment

**Q: How do I rollback a deployment?**
A: Use `docker tag` to retag previous image as `latest`, then trigger redeployment

**Q: Can I use a different App Service plan?**
A: Yes, adjust SKU in setup script or Azure Portal

**Q: How do I scale horizontally?**
A: Enable auto-scaling in App Service Plan → Scale up

---

**Last Updated**: January 2026
**Next.js Version**: 16.1.4
**Node.js**: 20-alpine
**Deployment Platform**: Azure App Service

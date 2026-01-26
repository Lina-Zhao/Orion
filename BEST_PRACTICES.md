# Best Practices - Next.js 16 + Azure App Service Deployment

## 🏗️ Architecture Overview

```
┌─────────────────┐
│  GitHub Repo    │
└────────┬────────┘
         │ (push to main)
         ▼
┌─────────────────┐
│  GitHub Actions │ (Build & Push)
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│ Azure Container │ (Image Storage)
│   Registry      │
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│  Azure App      │ (Container Runtime)
│  Service        │
└─────────────────┘
```

## 📦 Docker Best Practices Applied

### 1. Multi-Stage Builds

**Why**: Reduces final image size from ~500MB to ~200MB

```dockerfile
FROM node:20-alpine AS deps          # Stage 1: Dependencies
FROM node:20-alpine AS builder       # Stage 2: Build
FROM node:20-alpine AS production    # Stage 3: Runtime only
```

### 2. Alpine Linux Base Image

**Why**: Minimal, secure, fast to pull

- Size: ~5MB base vs ~900MB Ubuntu
- Security: Fewer packages = smaller attack surface
- Speed: Faster pulls and deployments

### 3. Non-Root User

**Why**: Security hardening

```dockerfile
RUN addgroup -g 1001 -S nodejs && \
    adduser -S nextjs -u 1001
USER nextjs
```

### 4. Health Checks

**Why**: Ensures Azure knows when app is healthy

```dockerfile
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
    CMD node -e "require('http').get(...)"
```

### 5. Frozen Lockfile

**Why**: Reproducible builds

```bash
pnpm install --frozen-lockfile
```

### 6. Optimized Caching

**Why**: Faster rebuilds

- Copy package.json first (rarely changes)
- Copy source code last (changes frequently)
- Use Docker layer caching

## 🔐 Security Best Practices

### 1. Service Principal with Scoped Permissions

```bash
az ad sp create-for-rbac \
  --role Contributor \
  --scopes /subscriptions/{ID}/resourceGroups/orion-rg
```

**Why**: Limits damage if credentials compromised

### 2. GitHub Secrets Management

- ✅ Store credentials in GitHub Secrets
- ❌ Never commit .env files
- ✅ Use per-environment secrets
- ✅ Rotate credentials regularly

### 3. Non-Root Container Execution

```dockerfile
USER nextjs  # Never run as root
```

**Why**: Prevents privilege escalation

### 4. HTTPS Enforcement

- ✅ Azure App Service provides SSL/TLS
- ✅ Trust proxy header for HTTPS detection
- ✅ Set X-Forwarded-Proto header

## 📊 Performance Optimization

### 1. Image Size Optimization

```
node:20          → 900MB (bloated)
node:20-alpine   → 180MB (optimized)
Standalone build → 200MB (final)
```

### 2. Layer Caching Strategy

```dockerfile
COPY package.json   # Layer 1 (rarely changes)
RUN npm install     # Layer 2 (cached if package.json unchanged)
COPY src/           # Layer 3 (changes often, rebuilds from here)
RUN npm build       # Layer 4 (rebuilds only if src changed)
```

### 3. Production Dependency Installation

```bash
pnpm install --frozen-lockfile --prod  # Only production deps
```

### 4. Next.js Standalone Output

```typescript
// next.config.ts
output: 'standalone'; // Optimizes for Docker
```

## 🚀 CI/CD Pipeline Best Practices

### 1. Automated Testing (Future Enhancement)

```yaml
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/setup-node@v4
      - run: pnpm test
      - run: pnpm lint
```

### 2. Semantic Versioning

```yaml
tags: |
  registry/image:latest              # Always update
  registry/image:${{ github.sha }}   # Unique per commit
  registry/image:v1.2.3              # Version tags (future)
```

### 3. Deployment Verification

```yaml
- name: Verify Deployment
  run: curl -f https://app.azurewebsites.net/ || exit 1
```

### 4. Build Caching

```yaml
cache-from: type=gha # Use GitHub Actions cache
cache-to: type=gha,mode=max
```

**Why**: Faster builds, reduced bandwidth

## 📈 Scalability Considerations

### 1. Stateless Application Design

- ✅ No local file storage (use Azure Storage)
- ✅ No server-side sessions (use Redis/Azure Cache)
- ✅ Horizontal scaling ready

### 2. Environment-Specific Configuration

```bash
# Staging
NEXT_PUBLIC_API_BASE_URL=https://api-staging.azurewebsites.net

# Production
NEXT_PUBLIC_API_BASE_URL=https://api-prod.azurewebsites.net
```

### 3. Auto-Scaling Setup

```bash
az monitor autoscale create \
  --resource-group orion-rg \
  --max-count 3 \
  --min-count 1
```

## 🔍 Monitoring & Logging

### 1. Enable Container Logging

```bash
az webapp log config \
  --docker-container-logging filesystem
```

### 2. View Logs

```bash
az webapp log tail --name orion-web-app --resource-group orion-rg
```

### 3. Application Insights Integration (Optional)

```bash
az monitor app-insights component create \
  --app orion-insights \
  --location eastus \
  --resource-group orion-rg
```

### 4. Health Check Monitoring

- Dockerfile includes HTTP health check
- Azure monitors container health every 30s
- Automatic restart on failure

## 🔄 Update & Maintenance

### 1. Updating Dependencies

```bash
# Update package.json locally
pnpm update

# Commit and push
git push origin main

# GitHub Actions automatically builds and deploys
```

### 2. Updating Node.js Version

```bash
# 1. Update Dockerfile
FROM node:22-alpine

# 2. Update next.config.ts if needed
# 3. Test locally
docker build -t orion-web:test .

# 4. Commit and deploy
git push origin main
```

### 3. Scheduled Deployments

```yaml
schedule:
  - cron: '0 2 * * 0' # Every Sunday at 2 AM UTC
```

## 💾 Backup & Disaster Recovery

### 1. Database Backups (If using Azure SQL)

```bash
az sql db backup create \
  --resource-group orion-rg \
  --server orion-db-server \
  --database oriondb
```

### 2. Application Backups

```bash
# App Service automatically keeps deployment history
# Rollback to previous version:
az webapp deployment slot swap \
  --name orion-web-app \
  --resource-group orion-rg \
  --slot staging
```

### 3. Container Image Retention

- Keep last 5 versions in ACR
- Tag with semantic versions
- Archive old images to storage

## 📋 Deployment Checklist

Before deploying to production:

- [ ] All tests passing (`pnpm run build`)
- [ ] No console errors in browser DevTools
- [ ] All environment variables documented
- [ ] Health check endpoint responds correctly
- [ ] HTTPS certificates valid
- [ ] Azure AD app registration updated
- [ ] Secrets stored in GitHub (not in code)
- [ ] Monitoring configured
- [ ] Backup strategy in place
- [ ] Team trained on deployment process

## 🆘 Troubleshooting Guide

| Issue                    | Cause                      | Solution                               |
| ------------------------ | -------------------------- | -------------------------------------- |
| Container won't start    | Missing PORT env var       | Add `WEBSITES_PORT=3000`               |
| Health check fails       | App not responding         | Check logs: `az webapp log tail`       |
| Image too large          | Including dev dependencies | Use `--prod` flag or multi-stage build |
| Slow deployments         | No cache, large image      | Enable GHA cache, use alpine           |
| Azure AD fails           | Redirect URI mismatch      | Add App Service URL to Azure AD        |
| Environment vars missing | Not set in portal          | Set in Configuration → App settings    |

## 📚 Reference Links

- [Next.js 16 Docs](https://nextjs.org/docs)
- [Docker Best Practices](https://docs.docker.com/develop/dev-best-practices/)
- [Azure App Service Docs](https://learn.microsoft.com/en-us/azure/app-service/)
- [GitHub Actions Documentation](https://docs.github.com/en/actions)
- [OWASP Container Security](https://owasp.org/www-project-container-security/)

---

**Last Updated**: January 2026
**Version**: 1.0
**Status**: Production Ready ✅

#!/bin/bash
# ========================================
# Azure Deployment Setup Script
# Automates creation of all required resources
# ========================================

set -e

# Configuration
RESOURCE_GROUP="orion-rg"
LOCATION="eastus"
ACR_NAME="orionregistry"
APP_PLAN_NAME="orion-plan"
APP_SERVICE_NAME="orion-web-app"
SERVICE_PRINCIPAL_NAME="OrionDeploymentSP"
SKU="B2"

echo "🚀 Starting Azure Deployment Setup..."
echo "=========================================="

# Color codes for output
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# 1. Create Resource Group
echo -e "${BLUE}1/8 Creating Resource Group...${NC}"
az group create \
  --name $RESOURCE_GROUP \
  --location $LOCATION
echo -e "${GREEN}✓ Resource Group created${NC}\n"

# 2. Create Container Registry
echo -e "${BLUE}2/8 Creating Azure Container Registry...${NC}"
az acr create \
  --resource-group $RESOURCE_GROUP \
  --name $ACR_NAME \
  --sku Standard \
  --location $LOCATION
echo -e "${GREEN}✓ Container Registry created${NC}\n"

# 3. Get ACR credentials
echo -e "${BLUE}3/8 Retrieving ACR Credentials...${NC}"
ACR_LOGIN_SERVER=$(az acr show \
  --resource-group $RESOURCE_GROUP \
  --name $ACR_NAME \
  --query loginServer \
  --output tsv)

ACR_USERNAME=$(az acr credential show \
  --resource-group $RESOURCE_GROUP \
  --name $ACR_NAME \
  --query "username" \
  --output tsv)

ACR_PASSWORD=$(az acr credential show \
  --resource-group $RESOURCE_GROUP \
  --name $ACR_NAME \
  --query "passwords[0].value" \
  --output tsv)

echo -e "${GREEN}✓ ACR Credentials retrieved${NC}"
echo "  Login Server: $ACR_LOGIN_SERVER"
echo "  Username: $ACR_USERNAME\n"

# 4. Create App Service Plan
echo -e "${BLUE}4/8 Creating App Service Plan...${NC}"
az appservice plan create \
  --name $APP_PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --sku $SKU \
  --is-linux
echo -e "${GREEN}✓ App Service Plan created${NC}\n"

# 5. Create App Service (Docker)
echo -e "${BLUE}5/8 Creating App Service...${NC}"
az webapp create \
  --resource-group $RESOURCE_GROUP \
  --plan $APP_PLAN_NAME \
  --name $APP_SERVICE_NAME \
  --deployment-container-image-name $ACR_LOGIN_SERVER/web:latest
echo -e "${GREEN}✓ App Service created${NC}\n"

# 6. Configure Container Settings
echo -e "${BLUE}6/8 Configuring Container Settings...${NC}"
az webapp config container set \
  --name $APP_SERVICE_NAME \
  --resource-group $RESOURCE_GROUP \
  --docker-custom-image-name $ACR_LOGIN_SERVER/web:latest \
  --docker-registry-server-url https://$ACR_LOGIN_SERVER \
  --docker-registry-server-username $ACR_USERNAME \
  --docker-registry-server-password "$ACR_PASSWORD"
echo -e "${GREEN}✓ Container Settings configured${NC}\n"

# 7. Enable Logging
echo -e "${BLUE}7/8 Enabling Container Logging...${NC}"
az webapp log config \
  --name $APP_SERVICE_NAME \
  --resource-group $RESOURCE_GROUP \
  --docker-container-logging filesystem
echo -e "${GREEN}✓ Logging enabled${NC}\n"

# 8. Create Service Principal
echo -e "${BLUE}8/8 Creating Service Principal for CI/CD...${NC}"

SUBSCRIPTION_ID=$(az account show --query id -o tsv)

az ad sp create-for-rbac \
  --name $SERVICE_PRINCIPAL_NAME \
  --role Contributor \
  --scopes /subscriptions/$SUBSCRIPTION_ID/resourceGroups/$RESOURCE_GROUP \
  --json-auth > azure_credentials.json

echo -e "${GREEN}✓ Service Principal created${NC}\n"

# Display Summary
echo -e "${GREEN}=========================================="
echo "✅ Azure Setup Complete!"
echo "==========================================${NC}\n"

echo -e "${YELLOW}📋 GitHub Secrets to Add:${NC}"
echo ""
echo "1. AZURE_CREDENTIALS:"
cat azure_credentials.json
echo ""
echo "2. AZURE_REGISTRY_LOGIN_SERVER: $ACR_LOGIN_SERVER"
echo "3. AZURE_REGISTRY_USERNAME: $ACR_USERNAME"
echo "4. AZURE_REGISTRY_PASSWORD: $ACR_PASSWORD"
echo "5. AZURE_APP_SERVICE_NAME: $APP_SERVICE_NAME"
echo ""

echo -e "${YELLOW}📝 Next Steps:${NC}"
echo "1. Copy the azure_credentials.json content to GitHub secret: AZURE_CREDENTIALS"
echo "2. Add other secrets listed above to GitHub"
echo "3. Set environment variables in App Service:"
echo "   - NEXT_PUBLIC_API_BASE_URL"
echo "   - NEXT_PUBLIC_SPA_CLIENT_ID"
echo "   - NEXT_PUBLIC_TENANT_ID"
echo "4. Trigger the GitHub Actions workflow"
echo ""

echo -e "${YELLOW}🔍 View Logs:${NC}"
echo "az webapp log tail --name $APP_SERVICE_NAME --resource-group $RESOURCE_GROUP"
echo ""

echo -e "${YELLOW}🧹 Cleanup (if needed):${NC}"
echo "az group delete --name $RESOURCE_GROUP --yes --no-wait"

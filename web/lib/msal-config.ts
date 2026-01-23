import { Configuration, PublicClientApplication, BrowserCacheLocation } from "@azure/msal-browser";

const msalConfig: Configuration = {
  auth: {
    clientId: process.env.NEXT_PUBLIC_SPA_CLIENT_ID!,
    authority: `https://login.microsoftonline.com/${process.env.NEXT_PUBLIC_TENANT_ID}`,
    redirectUri: typeof window !== "undefined" ? window.location.origin : undefined,
    postLogoutRedirectUri: typeof window !== "undefined" ? window.location.origin : undefined,
  },
  cache: {
    cacheLocation: BrowserCacheLocation.LocalStorage,
    storeAuthStateInCookie: false,
  },
};

export const pca = new PublicClientApplication(msalConfig);

export const scopes = {
  graph: ["User.Read"],
  api: [`api://5f574afe-b0a0-4a3c-94a1-63b1e35ebde8/Data.Read`],
};

export const loginRequest = {
  scopes: ["openid", "profile", "email", ...scopes.graph, ...scopes.api],
};

import { useCallback, useEffect, useState } from "react";
import { AccountInfo, AuthenticationResult } from "@azure/msal-browser";

import { pca, scopes } from "./msal-config";

export interface UserProfile {
  displayName: string | null;
  userPrincipalName: string | null;
  mail: string | null;
  id: string | null;
  jobTitle: string | null;
}

export interface ApiUser {
  id: number;
  oid: string;
  email: string;
  name: string;
  role: string;
}

export const useAuth = () => {
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [account, setAccount] = useState<AccountInfo | null>(null);
  const [accessToken, setAccessToken] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const login = useCallback(async () => {
    try {
      const result = await pca.loginPopup({
        scopes: ["openid", "profile", "email"],
      });
      setAccount(result.account);
      setIsAuthenticated(true);
      return result.account;
    } catch (error) {
      console.error("Login failed:", error);
      throw error;
    }
  }, []);

  const logout = useCallback(() => {
    pca.logoutPopup({
      postLogoutRedirectUri: window.location.origin,
    });
    setIsAuthenticated(false);
    setAccount(null);
    setAccessToken(null);
  }, []);

  const getApiAccessToken = useCallback(async () => {
    if (!account) {
      throw new Error("User not authenticated");
    }

    try {
      const result = await pca.acquireTokenSilent({
        account,
        scopes: scopes.api,
      });
      return result.accessToken;
    } catch (error) {
      // Fallback to popup if silent fails
      const result = await pca.acquireTokenPopup({
        scopes: scopes.api,
      });
      return result.accessToken;
    }
  }, [account]);

  const getGraphAccessToken = useCallback(async () => {
    if (!account) {
      throw new Error("User not authenticated");
    }

    try {
      const result = await pca.acquireTokenSilent({
        account,
        scopes: scopes.graph,
      });
      return result.accessToken;
    } catch (error) {
      const result = await pca.acquireTokenPopup({
        scopes: scopes.graph,
      });
      return result.accessToken;
    }
  }, [account]);

  useEffect(() => {
    const checkAuth = async () => {
      const accounts = pca.getAllAccounts();
      if (accounts.length > 0) {
        setAccount(accounts[0]);
        setIsAuthenticated(true);

        try {
          const token = await pca.acquireTokenSilent({
            account: accounts[0],
            scopes: scopes.api,
          });
          setAccessToken(token.accessToken);
        } catch (error) {
          console.warn("Could not acquire token silently:", error);
        }
      }
      setLoading(false);
    };

    checkAuth();
  }, []);

  return {
    isAuthenticated,
    account,
    accessToken,
    loading,
    login,
    logout,
    getApiAccessToken,
    getGraphAccessToken,
  };
};

export const useFetchProfile = (accessToken: string | null) => {
  const [profile, setProfile] = useState<UserProfile | null>(null);
  const [avatar, setAvatar] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!accessToken) {
      setLoading(false);
      return;
    }

    const fetchProfile = async () => {
      try {
        const response = await fetch("https://graph.microsoft.com/v1.0/me", {
          headers: {
            Authorization: `Bearer ${accessToken}`,
          },
        });

        if (!response.ok) {
          throw new Error(`Graph API error: ${response.statusText}`);
        }

        const data = await response.json();
        setProfile(data);

        // Fetch avatar
        try {
          const photoResponse = await fetch("https://graph.microsoft.com/v1.0/me/photo/$value", {
            headers: {
              Authorization: `Bearer ${accessToken}`,
            },
          });

          if (photoResponse.ok) {
            const blob = await photoResponse.blob();
            const url = URL.createObjectURL(blob);
            setAvatar(url);
          }
        } catch (photoError) {
          console.warn("Could not fetch avatar:", photoError);
        }
      } catch (err) {
        setError(err instanceof Error ? err.message : String(err));
      } finally {
        setLoading(false);
      }
    };

    fetchProfile();
  }, [accessToken]);

  return { profile, avatar, loading, error };
};

"use client";

import { useEffect, useState } from "react";

import { apiClient, Item } from "@/lib/api";
import { ApiUser,useAuth, useFetchProfile } from "@/lib/hooks";
import { canArchive,normalizeStatus } from "@/lib/itemStatus";
import { canWrite } from "@/lib/rbac";

import styles from "./page.module.css";

export default function Home() {
  const { isAuthenticated, account, loading: authLoading, login, logout, getApiAccessToken, getGraphAccessToken } = useAuth();
  const [apiAccessToken, setApiAccessToken] = useState<string | null>(null);
  const [graphAccessToken, setGraphAccessToken] = useState<string | null>(null);
  const [apiUser, setApiUser] = useState<ApiUser | null>(null);
  const [items, setItems] = useState<Item[]>([]);
  const [newItemTitle, setNewItemTitle] = useState("");
  const [newItemContent, setNewItemContent] = useState("");
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editTitle, setEditTitle] = useState("");
  const [editContent, setEditContent] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<string | null>(null);

  const { profile, avatar } = useFetchProfile(graphAccessToken);

  // Get access tokens and user info
  useEffect(() => {
    if (!isAuthenticated || authLoading) return;

    const fetchTokensAndUser = async () => {
      try {
        const apiToken = await getApiAccessToken();
        setApiAccessToken(apiToken);

        const graphToken = await getGraphAccessToken();
        setGraphAccessToken(graphToken);

        // Get API user
        try {
          const user = await apiClient.getMe(apiToken);
          setApiUser(user);
        } catch (err) {
          setApiError(err instanceof Error ? err.message : "Failed to fetch user");
        }
      } catch (err) {
        setError(err instanceof Error ? err.message : "Failed to get access tokens");
      }
    };

    fetchTokensAndUser();
  }, [isAuthenticated, authLoading, getApiAccessToken, getGraphAccessToken]);

  // Fetch items
  const loadItems = async () => {
    if (!apiAccessToken) return;
    try {
      setLoading(true);
      const fetchedItems = await apiClient.getItems(apiAccessToken);
      setItems(fetchedItems);
      setApiError(null);
    } catch (err) {
      setApiError(err instanceof Error ? err.message : "Failed to fetch items");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (apiAccessToken) {
      loadItems();
    }
  }, [apiAccessToken]);

  const handleCreateItem = async () => {
    if (!apiAccessToken || !newItemTitle.trim() || !newItemContent.trim()) return;

    try {
      setLoading(true);
      await apiClient.createItem(apiAccessToken, newItemTitle, newItemContent);
      setNewItemTitle("");
      setNewItemContent("");
      await loadItems();
      setApiError(null);
    } catch (err) {
      setApiError(err instanceof Error ? err.message : "Failed to create item");
    } finally {
      setLoading(false);
    }
  };

  const handleUpdateItem = async () => {
    if (!apiAccessToken || editingId === null || !editTitle.trim() || !editContent.trim()) return;

    try {
      setLoading(true);
      await apiClient.updateItem(apiAccessToken, editingId, editTitle, editContent);
      setEditingId(null);
      setEditTitle("");
      setEditContent("");
      await loadItems();
      setApiError(null);
    } catch (err) {
      setApiError(err instanceof Error ? err.message : "Failed to update item");
    } finally {
      setLoading(false);
    }
  };

  const handleDeleteItem = async (id: number) => {
    if (!apiAccessToken || !confirm("Are you sure?")) return;

    try {
      setLoading(true);
      await apiClient.deleteItem(apiAccessToken, id);
      await loadItems();
      setApiError(null);
    } catch (err) {
      setApiError(err instanceof Error ? err.message : "Failed to delete item");
    } finally {
      setLoading(false);
    }
  };

  const handleArchiveItem = async (id: number) => {
    if (!apiAccessToken || !confirm("Archive this item?")) return;

    try {
      setLoading(true);
      await apiClient.archiveItem(apiAccessToken, id);
      await loadItems();
      setApiError(null);
    } catch (err) {
      setApiError(err instanceof Error ? err.message : "Failed to archive item");
    } finally {
      setLoading(false);
    }
  };

  const startEdit = (item: Item) => {
    setEditingId(item.id);
    setEditTitle(item.title);
    setEditContent(item.content);
  };

  const cancelEdit = () => {
    setEditingId(null);
    setEditTitle("");
    setEditContent("");
  };

  if (authLoading) {
    return (
      <div className={styles.container}>
        <p>Loading...</p>
      </div>
    );
  }

  if (!isAuthenticated) {
    return (
      <div className={styles.container}>
        <div className={styles.header}>
          <h1>Orion - Items Manager</h1>
        </div>
        <button onClick={login} className={styles.loginButton}>
          Sign in with Microsoft
        </button>
      </div>
    );
  }

  return (
    <div className={styles.container}>
      <div className={styles.header}>
        <h1>Orion - Items Manager</h1>
        <div className={styles.userSection}>
          {avatar && (
            <img src={avatar} alt="Avatar" className={styles.avatar} />
          )}
          <div className={styles.userInfo}>
            <p className={styles.userName}>{profile?.displayName || account?.name}</p>
            <p className={styles.userEmail}>{profile?.mail || account?.username}</p>
            {apiUser && <p className={styles.userRole}>{apiUser.role}</p>}
          </div>
          <button onClick={logout} className={styles.logoutButton}>
            Sign out
          </button>
        </div>
      </div>

      {error && <div className={styles.error}>{error}</div>}
      {apiError && <div className={styles.error}>{apiError}</div>}

      {canWrite(apiUser?.role) && (
        <div className={styles.createSection}>
          <h2>Create New Item</h2>
          <input
            type="text"
            placeholder="Title"
            value={newItemTitle}
            onChange={(e) => setNewItemTitle(e.target.value)}
            className={styles.input}
          />
          <textarea
            placeholder="Content"
            value={newItemContent}
            onChange={(e) => setNewItemContent(e.target.value)}
            className={styles.textarea}
          />
          <button
            onClick={handleCreateItem}
            disabled={loading || !newItemTitle.trim() || !newItemContent.trim()}
            className={styles.button}
          >
            {loading ? "Creating..." : "Create Item"}
          </button>
        </div>
      )}

      <div className={styles.itemsSection}>
        <h2>Items</h2>
        {loading && !items.length ? (
          <p>Loading items...</p>
        ) : items.length === 0 ? (
          <p>No items found.</p>
        ) : (
          <div className={styles.itemsList}>
            {items.map((item) => (
              <div key={item.id} className={styles.itemCard}>
                {editingId === item.id ? (
                  <div className={styles.editForm}>
                    <input
                      type="text"
                      value={editTitle}
                      onChange={(e) => setEditTitle(e.target.value)}
                      className={styles.input}
                    />
                    <textarea
                      value={editContent}
                      onChange={(e) => setEditContent(e.target.value)}
                      className={styles.textarea}
                    />
                    <div className={styles.editButtons}>
                      <button
                        onClick={handleUpdateItem}
                        disabled={loading}
                        className={styles.button}
                      >
                        Save
                      </button>
                      <button
                        onClick={cancelEdit}
                        disabled={loading}
                        className={styles.cancelButton}
                      >
                        Cancel
                      </button>
                    </div>
                  </div>
                ) : (
                  <>
                    <h3>{item.title}</h3>
                    <p>{item.content}</p>
                    <p className={styles.itemMeta}>
                      Status:{" "}
                      <span className={styles.statusBadge}>
                        {normalizeStatus(item.status)}
                      </span>
                    </p>
                    <p className={styles.itemMeta}>
                      Created by {item.createdBy} on {new Date(item.createdAt).toLocaleDateString()}
                    </p>
                    {canWrite(apiUser?.role) && (
                      <div className={styles.itemActions}>
                        <button
                          onClick={() => startEdit(item)}
                          disabled={loading}
                          className={styles.editButton}
                        >
                          Edit
                        </button>
                        {canArchive(apiUser?.role, item.status) && (
                          <button
                            onClick={() => handleArchiveItem(item.id)}
                            disabled={loading}
                            className={styles.editButton}
                          >
                            Archive
                          </button>
                        )}
                        <button
                          onClick={() => handleDeleteItem(item.id)}
                          disabled={loading}
                          className={styles.deleteButton}
                        >
                          Delete
                        </button>
                      </div>
                    )}
                  </>
                )}
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

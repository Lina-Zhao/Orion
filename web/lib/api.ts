const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL || "https://localhost:5001";

export interface Item {
  id: number;
  title: string;
  content: string;
  createdBy: string;
  createdAt: string;
  updatedAt?: string;
  // Serialized from the C# ItemStatus enum. Arrives as a number (0=Active,
  // 1=Archived) since no JsonStringEnumConverter is configured server-side,
  // but the string form is accepted defensively. See lib/itemStatus.ts.
  status?: number | string;
}

export interface ApiUser {
  id: number;
  oid: string;
  email: string;
  name: string;
  role: string;
}

async function makeRequest(
  method: string,
  endpoint: string,
  accessToken: string,
  body?: unknown
) {
  const url = `${API_BASE_URL}${endpoint}`;
  const options: RequestInit = {
    method,
    headers: {
      "Authorization": `Bearer ${accessToken}`,
      "Content-Type": "application/json",
    },
  };

  if (body) {
    options.body = JSON.stringify(body);
  }

  const response = await fetch(url, options);

  if (!response.ok) {
    let errorMessage = `HTTP ${response.status}`;
    try {
      const errorData = await response.json();
      errorMessage = errorData.message || errorMessage;
    } catch {}
    throw new Error(errorMessage);
  }

  if (response.status === 204) {
    return null;
  }

  return response.json();
}

export const apiClient = {
  async getMe(accessToken: string): Promise<ApiUser> {
    return makeRequest("GET", "/api/me", accessToken);
  },

  async getItems(accessToken: string): Promise<Item[]> {
    return makeRequest("GET", "/api/items", accessToken);
  },

  async getItem(accessToken: string, id: number): Promise<Item> {
    return makeRequest("GET", `/api/items/${id}`, accessToken);
  },

  async createItem(
    accessToken: string,
    title: string,
    content: string
  ): Promise<Item> {
    return makeRequest("POST", "/api/items", accessToken, { title, content });
  },

  async updateItem(
    accessToken: string,
    id: number,
    title: string,
    content: string
  ): Promise<Item> {
    return makeRequest("PUT", `/api/items/${id}`, accessToken, {
      title,
      content,
    });
  },

  async deleteItem(accessToken: string, id: number): Promise<void> {
    return makeRequest("DELETE", `/api/items/${id}`, accessToken);
  },

  async archiveItem(accessToken: string, id: number): Promise<Item> {
    return makeRequest("PUT", `/api/items/${id}/archive`, accessToken);
  },
};

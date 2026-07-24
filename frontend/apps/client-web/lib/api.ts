export type ShoppingListResponse = {
  id: number;
  clientId: number;
  name: string;
  status: string;
  lastTransactionId?: string;
  products: string[];
};

export type ShoppingListUpdateResult = {
  isPending: boolean;
  isCompleted: boolean;
  newListId?: number;
  remainingProducts: string[];
};

const apiBase = process.env.NEXT_PUBLIC_CLIENT_API_BASE_URL ?? "http://localhost:5001";

async function request<T>(path: string, error: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${apiBase}${path}`, options);
  if (!response.ok) {
    const detail = await response.text();
    throw new Error(detail || error);
  }
  return response.json() as Promise<T>;
}

export async function createClient(name: string): Promise<{ id: number; name: string }> {
  return request("/api/clients", "Impossible de creer le client", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ name })
  });
}

export async function createShoppingList(payload: {
  clientId: number;
  name: string;
  products: string[];
}): Promise<ShoppingListResponse> {
  return request("/api/shopping-lists", "Impossible de creer la liste", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload)
  });
}

export async function updateShoppingList(listId: number, payload: { name: string; products: string[] }): Promise<ShoppingListResponse> {
  return request(`/api/shopping-lists/${listId}`, "Impossible de modifier la liste", {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload)
  });
}

export async function submitShoppingList(listId: number, storeId: number): Promise<{ transactionId: string }> {
  return request(`/api/shopping-lists/${listId}/submit`, "Soumission impossible", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ storeId })
  });
}

export async function updateFromLogs(listId: number): Promise<ShoppingListUpdateResult> {
  return request(`/api/shopping-lists/${listId}/update-from-logs`, "Mise a jour impossible", { method: "POST" });
}

export async function getShoppingList(listId: number): Promise<ShoppingListResponse> {
  return request(`/api/shopping-lists/${listId}`, "Impossible de charger la nouvelle liste");
}

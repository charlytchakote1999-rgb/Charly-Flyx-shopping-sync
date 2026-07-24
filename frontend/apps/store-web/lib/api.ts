export type SubmissionEvent = {
  transactionId: string;
  listId: number;
  clientId: number;
  storeId: number;
  products: string[];
};

export type ProcessResult = {
  transactionId: string;
  listId: number;
  storeId: number;
  boughtProducts: string[];
};

const apiBase = process.env.NEXT_PUBLIC_STORE_API_BASE_URL ?? "http://localhost:5002";

async function request<T>(path: string, error: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${apiBase}${path}`, options);
  if (!response.ok) throw new Error(error);
  return response.json() as Promise<T>;
}

export async function createStore(name: string): Promise<{ id: number; name: string }> {
  return request("/api/stores", "Impossible de creer le magasin", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ name })
  });
}

export async function getPending(storeId: number): Promise<SubmissionEvent[]> {
  return request(`/api/stores/${storeId}/pending-transactions`, "Impossible de lire les transactions en attente");
}

export async function processTransaction(storeId: number, transactionId: string): Promise<ProcessResult> {
  return request(`/api/stores/${storeId}/process-transaction/${transactionId}`, "Echec du traitement", { method: "POST" });
}

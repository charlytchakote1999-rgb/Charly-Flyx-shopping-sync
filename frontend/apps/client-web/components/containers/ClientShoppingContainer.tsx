"use client";

import { useState } from "react";
import { createClient, createShoppingList, getShoppingList, submitShoppingList, updateFromLogs, updateShoppingList, type ShoppingListResponse, type ShoppingListUpdateResult } from "@/lib/api";
import { Panel } from "@/components/ui/Panel";

export function ClientShoppingContainer() {
  // Etats des formulaires et de la liste actuellement affichee.
  const [clientName, setClientName] = useState("Alice");
  const [clientId, setClientId] = useState<number | null>(null);
  const [listName, setListName] = useState("Courses semaine");
  const [productsInput, setProductsInput] = useState("Lait, Pain, Oeufs, Pates");
  const [storeId, setStoreId] = useState("1");
  const [list, setList] = useState<ShoppingListResponse | null>(null);
  const [lastUpdate, setLastUpdate] = useState<ShoppingListUpdateResult | null>(null);
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState<string>("");
  const [error, setError] = useState<string>("");

  // Execute un appel API en gerant le chargement, le succes et les erreurs au meme endroit.
  async function run<T>(action: () => Promise<T>, onSuccess: (value: T) => void) {
    setLoading(true);
    setError("");
    setMessage("");
    try {
      const result = await action();
      onSuccess(result);
    } catch (e) {
      const text = e instanceof Error ? e.message : "Erreur inconnue";
      setError(text);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="container">
      <h1 className="title">Portail Client - Listes de courses</h1>

      <Panel title="1) Creer un client">
        <div className="form-row">
          <input value={clientName} onChange={(e) => setClientName(e.target.value)} placeholder="Nom du client" />
          <button
            disabled={loading}
            onClick={() => run(() => createClient(clientName), (c) => {
              // Memorise l'identifiant necessaire pour creer une liste pour ce client.
              setClientId(c.id);
              setMessage(`Client cree avec id ${c.id}`);
            })}
          >
            Creer
          </button>
        </div>
      </Panel>

      <Panel title="2) Creer une liste">
        <div className="form-row">
          <input value={listName} onChange={(e) => setListName(e.target.value)} placeholder="Nom de la liste" />
          <input value={productsInput} onChange={(e) => setProductsInput(e.target.value)} placeholder="Produit1, Produit2" />
          <button
            disabled={loading || clientId === null}
            onClick={() => run(
              () => {
                // Transforme le texte separe par des virgules en liste de produits.
                const products = productsInput.split(",").map((x) => x.trim());
                // Une liste restante est au statut Draft et peut donc etre modifiee.
                return list?.status === "Draft"
                  ? updateShoppingList(list.id, { name: listName, products })
                  : createShoppingList({ clientId: clientId ?? 0, name: listName, products });
              },
              (saved) => {
                setList(saved);
                setMessage(list?.status === "Draft" ? "Liste modifiee" : `Liste creee avec id ${saved.id}`);
              }
            )}
          >
            {list?.status === "Draft" ? "Enregistrer les modifications" : "Creer la liste"}
          </button>
        </div>
      </Panel>

      <Panel title="3) Soumettre au magasin">
        <div className="form-row">
          <input type="number" min="1" value={storeId} onChange={(e) => setStoreId(e.target.value)} placeholder="Store ID" />
          <button
            disabled={loading || list === null}
            onClick={() => run(
              () => {
                // Valide l'identifiant du magasin avant d'envoyer la soumission.
                const id = Number(storeId);
                if (!Number.isInteger(id) || id < 1) throw new Error("L'identifiant du magasin doit etre un nombre entier.");
                return submitShoppingList(list?.id ?? 0, id);
              },
              (resp) => {
                // Met a jour l'affichage sans attendre un nouveau chargement de la liste.
                if (list) setList({ ...list, status: "Submitted", lastTransactionId: resp.transactionId });
                setMessage(`Soumis. TransactionId: ${resp.transactionId}`);
              }
            )}
          >
            Soumettre
          </button>
        </div>
      </Panel>

      <Panel title="4) Mettre a jour ma liste depuis les logs">
        <button
          disabled={loading || list === null}
          onClick={() => run(async () => {
            // Lit le resultat traite par le magasin dans Application Insights.
            const result = await updateFromLogs(list?.id ?? 0);
            // Charge la nouvelle liste si des produits restent a acheter.
            const newList = result.newListId ? await getShoppingList(result.newListId) : null;
            return { result, newList };
          }, ({ result, newList }) => {
            setLastUpdate(result);
            if (result.isPending) setMessage("Transaction encore en attente de traitement magasin.");
            else if (result.isCompleted) setMessage("Tous les produits ont ete achetes. Liste terminee.");
            else if (newList) {
              // Affiche la liste restante comme le nouveau brouillon modifiable.
              setList(newList);
              setListName(newList.name);
              setProductsInput(newList.products.join(", "));
              setMessage(`Nouvelle liste active: ${newList.id}`);
            }
          })}
        >
          Mettre a jour ma liste
        </button>
      </Panel>

      {list && (
        <Panel title="Liste active">
          <p className="notice">ID: {list.id} | Statut: {list.status}</p>
          <ul className="list">
            {list.products.map((p) => <li key={p}>{p}</li>)}
          </ul>
        </Panel>
      )}

      {lastUpdate && (
        <Panel title="Dernier resultat de mise a jour">
          <p className="notice">Pending: {String(lastUpdate.isPending)} | Completed: {String(lastUpdate.isCompleted)}</p>
          {lastUpdate.remainingProducts.length > 0 && (
            <ul className="list">
              {lastUpdate.remainingProducts.map((p) => <li key={p}>{p}</li>)}
            </ul>
          )}
        </Panel>
      )}

      {message && <p className="success">{message}</p>}
      {error && <p className="error">{error}</p>}
      {/* Indique clairement a l'utilisateur qu'un appel API est en cours. */}
      {loading && <p className="notice">Chargement...</p>}
    </div>
  );
}

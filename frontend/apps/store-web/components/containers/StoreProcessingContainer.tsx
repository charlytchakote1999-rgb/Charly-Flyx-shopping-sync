"use client";

import { useState } from "react";
import { createStore, getPending, processTransaction, type ProcessResult, type SubmissionEvent } from "@/lib/api";
import { Panel } from "@/components/ui/Panel";

export function StoreProcessingContainer() {
  // Etats du magasin courant, des transactions Azure et des messages de l'interface.
  const [name, setName] = useState("Magasin Centre");
  const [storeId, setStoreId] = useState<number | null>(1);
  const [pending, setPending] = useState<SubmissionEvent[]>([]);
  const [lastProcessed, setLastProcessed] = useState<ProcessResult | null>(null);
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  // Centralise la gestion du chargement et des erreurs pour chaque appel API.
  async function run<T>(action: () => Promise<T>, onSuccess: (value: T) => void) {
    setLoading(true);
    setError("");
    setMessage("");
    try {
      const data = await action();
      onSuccess(data);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erreur inconnue");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="container">
      <h1>Portail Magasin - Traitement des transactions</h1>

      <Panel title="1) Creer un magasin">
        <div className="form-row">
          <input value={name} onChange={(e) => setName(e.target.value)} placeholder="Nom du magasin" />
          <button
            disabled={loading}
            onClick={() => run(() => createStore(name), (s) => {
              // Conserve l'identifiant du magasin pour les etapes suivantes.
              setStoreId(s.id);
              setMessage(`Magasin cree: ${s.id}`);
            })}
          >
            Creer
          </button>
        </div>
      </Panel>

      <Panel title="2) Lire les soumissions en attente">
        <button
          disabled={loading || storeId === null}
          onClick={() => run(() => getPending(storeId ?? 0), (tx) => {
            // Cette API lit les evenements ListSubmitted dans Application Insights.
            setPending(tx);
            setMessage(`${tx.length} transaction(s) en attente`);
          })}
        >
          Rafraichir
        </button>
        <ul>
          {pending.map((tx) => (
            <li key={tx.transactionId}>
              <strong>{tx.transactionId}</strong> | Liste {tx.listId} | Produits: {tx.products.join(", ")}
              <div>
                <button
                  disabled={loading}
                  onClick={() => run(
                    () => processTransaction(storeId ?? 0, tx.transactionId),
                    (result) => {
                      // Le resultat a ete publie dans Azure et peut etre relu par le Client.
                      setLastProcessed(result);
                      setMessage(`Transaction traitee: ${result.transactionId}`);
                    }
                  )}
                >
                  Traiter
                </button>
              </div>
            </li>
          ))}
        </ul>
      </Panel>

      {lastProcessed && (
        <Panel title="Derniere transaction traitee">
          <p className="notice">ID: {lastProcessed.transactionId}</p>
          <p className="notice">Produits achetes: {lastProcessed.boughtProducts.join(", ") || "Aucun"}</p>
        </Panel>
      )}

      {message && <p className="notice">{message}</p>}
      {error && <p className="error">{error}</p>}
      {/* Affiche un indicateur pendant une requete vers l'API Magasin. */}
      {loading && <p className="notice">Chargement...</p>}
    </div>
  );
}

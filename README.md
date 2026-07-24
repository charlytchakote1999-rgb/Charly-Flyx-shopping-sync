# Charly-Flyx-shopping-sync
N-tier shopping list app with .NET microservices, Next.js frontends, and Application Insights sync.

## Presentation du projet

Flyx est une application N-tiers composee de deux microservices .NET (`ClientService` et `StoreService`) et de deux applications web Next.js (`client-web` et `store-web`).
Les services Client et Magasin ont des bases SQLite separees et ne communiquent jamais directement entre eux.
La synchronisation passe uniquement par Azure Application Insights avec un `TransactionId` (Guid) partage dans les evenements.

## Fonctionnalites

- Creation d'un client.
- Creation et modification d'une liste de courses.
- Soumission de la liste a un magasin (creation d'une transaction tracee dans Application Insights).
- Lecture des transactions en attente cote Magasin.
- Selection aleatoire des produits effectivement achetes.
- Ecriture du resultat (`ListProcessed`) dans Application Insights.
- Mise a jour cote Client :
    - si tout est achete, la liste est cloturee ;
    - sinon, une nouvelle liste "restante" est creee et reste modifiable.

## Technologies

- Backend : C#, .NET 8, ASP.NET Core Web API.
- ORM / Data access : Entity Framework Core 8, SQLite.
- Frontend : Next.js 14 (App Router), React 18, TypeScript strict.
- Monorepo : npm workspaces.
- Service tiers : Azure Application Insights (ecriture + lecture des evenements).

## Architecture (resume)

- `ClientService`
    - `Api` : endpoints REST.
    - `Application` : logique metier des listes.
    - `Domain` : entites metier.
    - `Infrastructure/Persistence` : EF Core + repositories SQLite.
    - `Infrastructure/Insights` : publication et lecture des evenements Azure.

- `StoreService`
    - memes couches ; logique metier centree sur le traitement de transaction et la selection aleatoire.

Communication inter-services :

1. Client publie `ListSubmitted` dans Application Insights.
2. Magasin lit `ListSubmitted`, traite, puis publie `ListProcessed`.
3. Client lit `ListProcessed` pour finaliser ou recreer une liste restante.

## Arborescence

```text
backend/
    ClientService/
    StoreService/
database/
    client-init.sql
    store-init.sql
frontend/
    package.json
    apps/
        client-web/
        store-web/
```

## Installation

Prerequis :

- .NET SDK 8+
- Node.js + npm

Etapes :

1. Ouvrir un terminal dans `frontend`.
2. Installer les dependances :

```bash
npm install
```

## Configuration

Configurer Azure Application Insights dans :

- `backend/ClientService/appsettings.json`
- `backend/StoreService/appsettings.json`

Sections requises :

```json
"ApplicationInsights": {
    "ConnectionString": "InstrumentationKey=..."
},
"InsightsQuery": {
    "AppId": "...",
    "ApiKey": "...",
    "BaseUrl": "https://api.applicationinsights.io/v1/apps"
}
```

Notes :

- `ConnectionString` est utilisee pour ecrire les evenements.
- `AppId` + `ApiKey` sont utilises pour lire les evenements.
- Ne pas versionner les secrets en clair.

## Lancement

Lancer dans des terminaux separes :

1. API Client

```bash
cd backend/ClientService
dotnet run
```

2. API Magasin

```bash
cd backend/StoreService
dotnet run
```

3. Portail Client

```bash
cd frontend
npm run dev:client
```

4. Portail Magasin

```bash
cd frontend
npm run dev:store
```

URLs attendues :

- Client Web : `http://localhost:3000`
- Store Web : `http://localhost:3001`
- API Client : `http://localhost:5001`
- API Store : `http://localhost:5002`

## Demonstration

1. Ouvrir le portail Client (`3000`) et creer un client.
2. Creer une liste non vide (ex: Lait, Pain, Oeufs) et la soumettre au magasin.
3. Ouvrir le portail Magasin (`3001`), creer le magasin, rafraichir puis traiter la transaction.
4. Revenir au portail Client et cliquer sur "Mettre a jour ma liste".
5. Verifier le resultat :
     - tout achete -> liste terminee ;
     - produits restants -> nouvelle liste brouillon creee avec les produits non achetes.

Le point cle de la demonstration est la communication indirecte via Application Insights, sans appel HTTP direct entre `ClientService` et `StoreService`.

import "./globals.css";
import type { ReactNode } from "react";

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="fr">
      <body>
        <div className="bg-shape" />
        <main className="page">{children}</main>
      </body>
    </html>
  );
}

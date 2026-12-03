// Résultats du benchmark « TopModel à l'ère de l'IA » : 18 runs (CRUD Agence)
// + 6 runs de la tâche d'évolution transversale.
// Sources : bench-topmodel/results-v2, results-evo2, review-v4, review-evo.

export interface Run {
  model: "Sonnet" | "Haiku" | "Qwen";
  /** Numéro de run dans le benchmark source. */
  run: string;
  variant: "TopModel" | "Standard";
  /** Durée du run en secondes. */
  duree: number;
  /** Coût API en USD ; null pour Qwen (passé par Copilot, coût non disponible). */
  cout: number | null;
  /** Tokens de sortie en milliers. */
  sortie: number;
  /** Note globale /20 (GRILLE-QUALITE). */
  noteGlobale: number;
  /** Note sur le périmètre généré par TopModel /20 (GRILLE-PERIMETRE). */
  notePerimetre: number;
}

export const runs: readonly Run[] = [
  // Sonnet — paires 04 / 05 / 06
  { model: "Sonnet", run: "04", variant: "TopModel", duree: 514, cout: 1.38, sortie: 52, noteGlobale: 16.5, notePerimetre: 17.75 },
  { model: "Sonnet", run: "04", variant: "Standard", duree: 486, cout: 1.42, sortie: 56, noteGlobale: 14, notePerimetre: 17.5 },
  { model: "Sonnet", run: "05", variant: "TopModel", duree: 422, cout: 1.18, sortie: 38, noteGlobale: 15, notePerimetre: 17.75 },
  { model: "Sonnet", run: "05", variant: "Standard", duree: 460, cout: 1.3, sortie: 51, noteGlobale: 15, notePerimetre: 18 },
  { model: "Sonnet", run: "06", variant: "TopModel", duree: 660, cout: 1.34, sortie: 45, noteGlobale: 15.5, notePerimetre: 19 },
  { model: "Sonnet", run: "06", variant: "Standard", duree: 519, cout: 1.44, sortie: 54, noteGlobale: 16, notePerimetre: 18.5 },
  // Haiku — paires 07 / 08 / 09
  { model: "Haiku", run: "07", variant: "TopModel", duree: 605, cout: 0.68, sortie: 94, noteGlobale: 16, notePerimetre: 18.5 },
  { model: "Haiku", run: "07", variant: "Standard", duree: 584, cout: 0.64, sortie: 95, noteGlobale: 16.5, notePerimetre: 17 },
  { model: "Haiku", run: "08", variant: "TopModel", duree: 610, cout: 0.67, sortie: 87, noteGlobale: 15, notePerimetre: 19 },
  { model: "Haiku", run: "08", variant: "Standard", duree: 910, cout: 0.66, sortie: 103, noteGlobale: 15.5, notePerimetre: 17.5 },
  { model: "Haiku", run: "09", variant: "TopModel", duree: 538, cout: 0.7, sortie: 81, noteGlobale: 15.5, notePerimetre: 18.5 },
  { model: "Haiku", run: "09", variant: "Standard", duree: 434, cout: 0.43, sortie: 76, noteGlobale: 16, notePerimetre: 16.5 },
  // Qwen (Copilot) — paires 01 / 02 / 03
  { model: "Qwen", run: "01", variant: "TopModel", duree: 1442, cout: null, sortie: 98, noteGlobale: 15, notePerimetre: 17.5 },
  { model: "Qwen", run: "01", variant: "Standard", duree: 1373, cout: null, sortie: 125, noteGlobale: 16, notePerimetre: 18.5 },
  { model: "Qwen", run: "02", variant: "TopModel", duree: 1250, cout: null, sortie: 94, noteGlobale: 12, notePerimetre: 18.5 },
  { model: "Qwen", run: "02", variant: "Standard", duree: 1535, cout: null, sortie: 87, noteGlobale: 16, notePerimetre: 17.5 },
  { model: "Qwen", run: "03", variant: "TopModel", duree: 2379, cout: null, sortie: 100, noteGlobale: 16.5, notePerimetre: 19 },
  { model: "Qwen", run: "03", variant: "Standard", duree: 3141, cout: null, sortie: 188, noteGlobale: 14.5, notePerimetre: 16.5 },
] as const;

export const runLabels = runs.map((r) => `${r.model} · ${r.run} · ${r.variant}`);

// Tâche d'évolution transversale (Sonnet) : fichiers modifiés à la main par paire
// et évolution (fichiers régénérés exclus, .tmd compris).
export const evoRunFiles = {
  labels: [
    "P01 · Matricule + téléphone",
    "P01 · Renommage Profil",
    "P01 · Référence Service",
    "P01 · Délégation",
    "P02 · Matricule + téléphone",
    "P02 · Renommage Profil",
    "P02 · Référence Service",
    "P02 · Délégation",
    "P03 · Matricule + téléphone",
    "P03 · Renommage Profil",
    "P03 · Référence Service",
    "P03 · Délégation",
  ],
  topmodel: [12, 9, 13, 24, 10, 8, 13, 21, 12, 7, 14, 21],
  standard: [15, 12, 16, 27, 17, 11, 18, 25, 16, 12, 18, 25],
} as const;

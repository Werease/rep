import { createContext, useContext } from "react";
import type { Session } from "../features/account/types";
import type { Project } from "../features/projects/types";

type Context = {
  session: Session;
  refresh: () => Promise<Session | undefined>;
  version: number;
  favorites: string[];
  toggleFavorite: (p: Project) => void;
  toast: (message: string) => void;
  auth: (action?: () => void) => void;
  run: (action: () => void) => void;
};

export const AppContext = createContext<Context>(null!);

export const useApp = () => useContext(AppContext);

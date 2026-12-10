import type { ReactNode } from "react";
import { useSession } from "../api/session";
import { Forbidden } from "./Forbidden";
import { RequireUser } from "./RequireUser";

/** Vain adminille; muu kirjautunut näkee "Ei oikeutta" (kriteeri 34). Backend tarkistaa oikeuden silti (kielto 14). */
export function RequireAdmin({ children }: { children: ReactNode }) {
    const { account } = useSession();
    return <RequireUser>{account?.rooli === "admin" ? children : <Forbidden />}</RequireUser>;
}

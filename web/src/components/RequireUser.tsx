import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router";
import { needsOnboarding, useSession } from "../api/session";
import { Loading } from "./Loading";

function returnPath(location: { pathname: string; search: string }): string {
    return encodeURIComponent(location.pathname + location.search);
}

/**
 * Vain kirjautuneelle; vierailija ohjataan kirjautumaan ja takaisin (kriteeri 19).
 * Ilman näyttönimeä tai hyväksyttyjä sääntöjä ohjataan aloitusnäkymään (kriteeri 22, sääntö 24).
 */
export function RequireUser({ children, allowIncomplete = false }: { children: ReactNode; allowIncomplete?: boolean }) {
    const { account, ready } = useSession();
    const location = useLocation();
    if (!ready) return <Loading />;
    if (account === null) return <Navigate to={`/kirjaudu?paluu=${returnPath(location)}`} replace />;
    if (!allowIncomplete && needsOnboarding(account)) return <Navigate to={`/aloitus?paluu=${returnPath(location)}`} replace />;
    return children;
}

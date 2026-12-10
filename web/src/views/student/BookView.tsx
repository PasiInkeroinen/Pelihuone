import { Navigate, useSearchParams } from "react-router";
import { today } from "../../i18n/format";

const dayPattern = /^\d{4}-\d{2}-\d{2}$/;

/**
 * Varaa (spec 010 Näkymät): varaaminen tehdään päivänäkymän tuntiruudukossa (kriteerit 24 ja 47), joten osoite ohjaa sinne
 * valitulla pisteellä. Vierailija ohjataan ensin kirjautumaan (reitti on RequireUserin takana).
 */
export function BookView() {
    const [params] = useSearchParams();
    const day = params.get("paiva") ?? "";
    const station = params.get("piste");
    const query = station ? `?${new URLSearchParams({ piste: station }).toString()}` : "";
    return <Navigate to={`/paiva/${dayPattern.test(day) ? day : today()}${query}`} replace />;
}

import type { Schemas } from "../../api/client";
import { useLoad } from "../../api/useLoad";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Page } from "../../components/Page";
import { RoomMap } from "../../components/RoomMap";
import { stationState } from "../../components/StationCard";
import type { StationState } from "../../components/StatusChip";
import { useI18n } from "../../i18n";

interface MapData {
    stations: Schemas["StationResponse"][];
    now: Schemas["StationNowResponse"][];
    floorPlan: Schemas["ImageResponse"] | undefined;
}

/** Huonekartta (spec 010 kriteeri 13): pisteet sijaintiensa mukaan pohjapiirroksen päällä; piste ilman sijaintia luetellaan kartan alla. */
export function MapView() {
    const { t } = useI18n();
    const data = useLoad<MapData>(async (api) => {
        const [stations, now, images] = await Promise.all([
            api.get<Schemas["StationResponse"][]>("/api/v1/pelipisteet"),
            api.get<Schemas["StationNowResponse"][]>("/api/v1/saatavuus/nyt"),
            api.get<Schemas["ImageResponse"][]>("/api/v1/kuvat?laji=pohjapiirros"),
        ]);
        return { stations, now, floorPlan: images[0] };
    }, []);

    const states: Record<string, StationState> = Object.fromEntries(
        (data.data?.now ?? []).map((station) => [station.pelipiste, stationState(station)]),
    );

    return (
        <Page title={t("kartta.otsikko")} subtitle={data.data?.floorPlan?.kuvateksti || undefined}>
            {data.error && <ErrorMessage error={data.error} onRetry={data.reload} />}
            {!data.data && !data.error && <Loading />}
            {data.data && <RoomMap stations={data.data.stations} states={states} floorPlanUrl={data.data.floorPlan?.osoite} />}
        </Page>
    );
}

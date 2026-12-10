import { Route, Routes } from "react-router";
import { AppShell } from "./components/AppShell";
import { RequireAdmin } from "./components/RequireAdmin";
import { RequireUser } from "./components/RequireUser";
import { AdminEventsView } from "./views/admin/AdminEventsView";
import { ContentView } from "./views/admin/ContentView";
import { FeedbackView } from "./views/admin/FeedbackView";
import { OverviewView } from "./views/admin/OverviewView";
import { SettingsView } from "./views/admin/SettingsView";
import { StationsAdminView } from "./views/admin/StationsAdminView";
import { UsersView } from "./views/admin/UsersView";
import { DayView } from "./views/public/DayView";
import { EventsView } from "./views/public/EventsView";
import { GamesView } from "./views/public/GamesView";
import { LoginView } from "./views/public/LoginView";
import { MapView } from "./views/public/MapView";
import { MoreView } from "./views/public/MoreView";
import { NewsView } from "./views/public/NewsView";
import { NotFoundView } from "./views/public/NotFoundView";
import { NowView } from "./views/public/NowView";
import { RoomInfoView } from "./views/public/RoomInfoView";
import { AccountView } from "./views/student/AccountView";
import { BookingView } from "./views/student/BookingView";
import { BookView } from "./views/student/BookView";
import { FaultReportView } from "./views/student/FaultReportView";
import { GameRequestsView } from "./views/student/GameRequestsView";
import { Onboarding } from "./views/student/Onboarding";
import { OwnBookingsView } from "./views/student/OwnBookingsView";

/**
 * Reitit (spec 010, Näkymät). Rooli rajaa näkyvät reitit (sääntö 20): vierailijalle julkiset, kirjautuneelle omat, adminille hallinta.
 * Backend tarkistaa oikeuden jokaisessa pyynnössä; tämä vain piilottaa (kielto 14).
 */
export function AppRoutes() {
    return (
        <Routes>
            <Route element={<AppShell />}>
                <Route index element={<NowView />} />
                <Route path="paiva" element={<DayView />} />
                <Route path="paiva/:paiva" element={<DayView />} />
                <Route path="kartta" element={<MapView />} />
                <Route path="tila" element={<RoomInfoView />} />
                <Route path="pelit" element={<GamesView />} />
                <Route path="tiedotteet" element={<NewsView />} />
                <Route path="tapahtumat" element={<EventsView />} />
                <Route path="kirjaudu" element={<LoginView />} />
                <Route path="lisaa" element={<MoreView />} />

                <Route
                    path="aloitus"
                    element={
                        <RequireUser allowIncomplete>
                            <Onboarding />
                        </RequireUser>
                    }
                />
                <Route
                    path="varaa"
                    element={
                        <RequireUser>
                            <BookView />
                        </RequireUser>
                    }
                />
                <Route
                    path="omat"
                    element={
                        <RequireUser>
                            <OwnBookingsView />
                        </RequireUser>
                    }
                />
                <Route
                    path="varaus/:id"
                    element={
                        <RequireUser>
                            <BookingView />
                        </RequireUser>
                    }
                />
                <Route
                    path="oma"
                    element={
                        <RequireUser allowIncomplete>
                            <AccountView />
                        </RequireUser>
                    }
                />
                <Route
                    path="toiveet"
                    element={
                        <RequireUser allowIncomplete>
                            <GameRequestsView />
                        </RequireUser>
                    }
                />
                <Route
                    path="vikailmoitus"
                    element={
                        <RequireUser allowIncomplete>
                            <FaultReportView />
                        </RequireUser>
                    }
                />

                <Route
                    path="admin"
                    element={
                        <RequireAdmin>
                            <OverviewView />
                        </RequireAdmin>
                    }
                />
                <Route
                    path="admin/tapahtumat"
                    element={
                        <RequireAdmin>
                            <AdminEventsView />
                        </RequireAdmin>
                    }
                />
                <Route
                    path="admin/pelipisteet"
                    element={
                        <RequireAdmin>
                            <StationsAdminView />
                        </RequireAdmin>
                    }
                />
                <Route
                    path="admin/asetukset"
                    element={
                        <RequireAdmin>
                            <SettingsView />
                        </RequireAdmin>
                    }
                />
                <Route
                    path="admin/kayttajat"
                    element={
                        <RequireAdmin>
                            <UsersView />
                        </RequireAdmin>
                    }
                />
                <Route
                    path="admin/sisalto"
                    element={
                        <RequireAdmin>
                            <ContentView />
                        </RequireAdmin>
                    }
                />
                <Route
                    path="admin/palaute"
                    element={
                        <RequireAdmin>
                            <FeedbackView />
                        </RequireAdmin>
                    }
                />
                <Route path="*" element={<NotFoundView />} />
            </Route>
        </Routes>
    );
}

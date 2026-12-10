import type { TokenStore } from "./api/client";
import { SessionProvider } from "./api/session";
import { I18nProvider } from "./i18n";
import { AppRoutes } from "./routes";
import { ThemeProvider } from "./theme/theme";

/**
 * Sovellus ilman reititintä: selain antaa BrowserRouterin (main.tsx), testit MemoryRouterin.
 * @param fetchFn Selaimen fetch tai testien FakeApi.
 * @param tokens Istuntotunnisteen säilö.
 */
export function App({ fetchFn, tokens }: { fetchFn: typeof fetch; tokens: TokenStore }) {
    return (
        <ThemeProvider>
            <I18nProvider>
                <SessionProvider fetchFn={fetchFn} tokens={tokens}>
                    <AppRoutes />
                </SessionProvider>
            </I18nProvider>
        </ThemeProvider>
    );
}

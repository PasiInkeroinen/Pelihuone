import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router";
import { createLocalTokenStore } from "./api/client";
import { App } from "./App";
import "./theme/tokens.css";

const root = document.getElementById("root");
if (!root) throw new Error("index.html:stä puuttuu #root.");

createRoot(root).render(
    <StrictMode>
        <BrowserRouter>
            <App fetchFn={window.fetch.bind(window)} tokens={createLocalTokenStore()} />
        </BrowserRouter>
    </StrictMode>,
);

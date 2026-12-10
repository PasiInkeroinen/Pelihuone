import type { ReactNode } from "react";

/** Onnistumisen kuittaus, joka luetaan ruudunlukijalla. */
export function Notice({ children }: { children: ReactNode }) {
    return (
        <p role="status" className="rounded-md bg-free-container p-gutter-md font-body text-body-md text-on-free-container">
            {children}
        </p>
    );
}

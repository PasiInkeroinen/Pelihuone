import type { ReactNode } from "react";

/** Kortti: rajattu alue sisällölle. */
export function Card({
    children,
    className = "",
    as: Tag = "section",
}: {
    children: ReactNode;
    className?: string;
    as?: "section" | "article" | "div";
}) {
    return (
        <Tag className={`flex flex-col gap-gutter-md rounded-md border border-outline-variant bg-surface-lowest p-gutter-md ${className}`}>
            {children}
        </Tag>
    );
}

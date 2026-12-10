import type { ReactNode } from "react";

/** Näkymän otsikko ja sisältö. */
export function Page({
    title,
    subtitle,
    actions,
    children,
}: {
    title: string;
    subtitle?: string;
    actions?: ReactNode;
    children: ReactNode;
}) {
    return (
        <div className="mx-auto flex w-full max-w-6xl flex-col gap-gutter-lg">
            <header className="flex flex-col gap-gutter-sm sm:flex-row sm:items-end sm:justify-between">
                <div className="flex flex-col gap-gutter-xs">
                    <h1 className="font-display text-display-sm text-on-surface lg:text-display-lg">{title}</h1>
                    {subtitle && <p className="font-body text-body-md text-on-surface-muted">{subtitle}</p>}
                </div>
                {actions && <div className="flex flex-wrap gap-gutter-sm">{actions}</div>}
            </header>
            {children}
        </div>
    );
}

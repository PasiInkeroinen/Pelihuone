import type { ComponentProps, ReactNode } from "react";
import { Icon } from "./Icon";
import type { IconName } from "./iconNames";

type Variant = "primary" | "secondary" | "danger" | "ghost";

const variants: Record<Variant, string> = {
    primary: "bg-primary text-on-primary hover:bg-primary-container hover:text-on-primary-container",
    secondary: "border border-outline-variant bg-surface-lowest text-on-surface hover:bg-surface-low",
    danger: "bg-danger text-on-danger hover:opacity-90",
    ghost: "text-on-surface hover:bg-surface-low",
};

/** Painike; kosketusalue vähintään 44 px (Stitch-malli). */
export function Button({
    variant = "primary",
    icon,
    children,
    className = "",
    type = "button",
    ...rest
}: ComponentProps<"button"> & { variant?: Variant; icon?: IconName; children: ReactNode }) {
    return (
        <button
            type={type}
            className={`inline-flex min-h-[44px] items-center justify-center gap-gutter-sm rounded-base px-gutter-md py-gutter-sm font-label text-label-lg transition-colors duration-[120ms] ease-state disabled:cursor-not-allowed disabled:opacity-60 ${variants[variant]} ${className}`}
            {...rest}
        >
            {icon && <Icon name={icon} className="text-[18px]" />}
            {children}
        </button>
    );
}

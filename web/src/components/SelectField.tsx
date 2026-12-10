import { useId, type ReactNode, type SelectHTMLAttributes } from "react";
import { fieldControl } from "./fieldControl";
import { Labelled } from "./Labelled";

/** Valinta nimiön kanssa. */
export function SelectField({
    label,
    hint,
    children,
    ...rest
}: SelectHTMLAttributes<HTMLSelectElement> & { label: string; hint?: string; children: ReactNode }) {
    const id = useId();
    return (
        <Labelled id={id} label={label} hint={hint}>
            <select id={id} className={fieldControl} {...rest}>
                {children}
            </select>
        </Labelled>
    );
}

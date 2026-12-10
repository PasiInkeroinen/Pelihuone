import { useId, type InputHTMLAttributes } from "react";
import { fieldControl } from "./fieldControl";
import { Labelled } from "./Labelled";

/** Tekstikenttä nimiön kanssa. */
export function TextField({ label, hint, ...rest }: InputHTMLAttributes<HTMLInputElement> & { label: string; hint?: string }) {
    const id = useId();
    return (
        <Labelled id={id} label={label} hint={hint}>
            <input id={id} className={fieldControl} {...rest} />
        </Labelled>
    );
}

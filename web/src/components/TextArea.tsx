import { useId, type TextareaHTMLAttributes } from "react";
import { fieldControl } from "./fieldControl";
import { Labelled } from "./Labelled";

/** Pitkä teksti nimiön kanssa; rivinvaihdot säilyvät. */
export function TextArea({ label, hint, ...rest }: TextareaHTMLAttributes<HTMLTextAreaElement> & { label: string; hint?: string }) {
    const id = useId();
    return (
        <Labelled id={id} label={label} hint={hint}>
            <textarea id={id} rows={4} className={fieldControl} {...rest} />
        </Labelled>
    );
}

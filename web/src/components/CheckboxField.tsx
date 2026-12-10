import { useId, type InputHTMLAttributes } from "react";

/** Valintaruutu nimiön kanssa. */
export function CheckboxField({ label, ...rest }: InputHTMLAttributes<HTMLInputElement> & { label: string }) {
    const id = useId();
    return (
        <div className="flex min-h-[44px] items-center gap-gutter-sm">
            <input id={id} type="checkbox" className="h-5 w-5 accent-[var(--primary)]" {...rest} />
            <label htmlFor={id} className="font-body text-body-lg text-on-surface">
                {label}
            </label>
        </div>
    );
}

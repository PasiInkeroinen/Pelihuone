import type { IconName } from "./iconNames";

/** Material Symbols -ikoni (nimi fontin osajoukosta, iconNames.ts). Koriste: ruudunlukija ohittaa sen, joten merkitys kerrotaan aina myös tekstinä (kriteeri 46). */
export function Icon({ name, filled = false, className = "" }: { name: IconName; filled?: boolean; className?: string }) {
    return (
        <span aria-hidden="true" className={`icon text-[20px] ${filled ? "icon-filled" : ""} ${className}`}>
            {name}
        </span>
    );
}

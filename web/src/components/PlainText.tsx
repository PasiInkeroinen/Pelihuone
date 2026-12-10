/**
 * Käyttäjän tai adminin kirjoittama sisältö tekstinä: HTML ei tulkitu, rivinvaihdot säilyvät (kielto 15, spec 010 kriteeri 44).
 * React escapoi tekstin; tätä komponenttia ei saa korvata innerHTML:llä.
 */
export function PlainText({ text, className = "" }: { text: string; className?: string }) {
    return <p className={`whitespace-pre-line break-words font-body text-body-lg ${className}`}>{text}</p>;
}

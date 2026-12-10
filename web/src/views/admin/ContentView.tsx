import { useEffect, useState, type FormEvent } from "react";
import type { Schemas } from "../../api/client";
import { useApi } from "../../api/session";
import { useLoad } from "../../api/useLoad";
import { usePaged } from "../../api/usePaged";
import { useSubmit } from "../../api/useSubmit";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { CheckboxField } from "../../components/CheckboxField";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Notice } from "../../components/Notice";
import { Page } from "../../components/Page";
import { PlainText } from "../../components/PlainText";
import { SectionTitle } from "../../components/SectionTitle";
import { SelectField } from "../../components/SelectField";
import { TextArea } from "../../components/TextArea";
import { TextField } from "../../components/TextField";
import { useI18n } from "../../i18n";

type Tab = "saannot" | "pelit" | "tiedotteet" | "kuvat";
type Game = Schemas["GameDto"];
type Installation = Schemas["InstallationDto"];
type Removal = { text: string; path: string; done: string };

const tabs: Tab[] = ["saannot", "pelit", "tiedotteet", "kuvat"];
const platforms = ["pc", "ps5", "switch"] as const;

/**
 * Sisältö (spec 010 kriteeri 40): säännöistä uusi versio, pelit, tiedotteet sekä kuvat ja pohjapiirros.
 * Kaikki sisältö on tekstiä (kielto 15). 422 `virheellinen-kuva` näytetään.
 */
export function ContentView() {
    const { t } = useI18n();
    const api = useApi();
    const [tab, setTab] = useState<Tab>("saannot");
    const [notice, setNotice] = useState<string | null>(null);
    const [removal, setRemoval] = useState<(Removal & { reload(): void }) | null>(null);
    const removeSubmit = useSubmit();

    const confirmRemoval = async () => {
        if (!removal) return;
        const target = removal;
        setRemoval(null);
        const ok = await removeSubmit.run(async () => {
            await api.send("DELETE", target.path);
            return true;
        });
        if (ok) {
            setNotice(target.done);
            target.reload();
        }
    };

    const context = { notify: setNotice, remove: (target: Removal, reload: () => void) => setRemoval({ ...target, reload }) };

    return (
        <Page title={t("sisalto.otsikko")}>
            <div role="group" aria-label={t("sisalto.osiot")} className="flex flex-wrap gap-gutter-sm">
                {tabs.map((item) => (
                    <button
                        key={item}
                        type="button"
                        aria-pressed={tab === item}
                        onClick={() => {
                            setTab(item);
                            setNotice(null);
                            removeSubmit.clear();
                        }}
                        className={`min-h-11 rounded-full border px-gutter-md font-label text-label-lg ${tab === item ? "border-primary bg-secondary-container text-on-secondary-container" : "border-outline-variant text-on-surface hover:bg-surface-low"}`}
                    >
                        {t(`sisalto.${item}`)}
                    </button>
                ))}
            </div>
            {notice && <Notice>{notice}</Notice>}
            {removeSubmit.error !== null && <ErrorMessage error={removeSubmit.error} />}
            {tab === "saannot" && <GuidelinesSection notify={context.notify} />}
            {tab === "pelit" && <GamesSection {...context} />}
            {tab === "tiedotteet" && <NewsSection {...context} />}
            {tab === "kuvat" && <ImagesSection {...context} />}
            {removal && (
                <ConfirmDialog
                    text={removal.text}
                    confirmLabel={t("yleinen.poista")}
                    onConfirm={confirmRemoval}
                    onCancel={() => setRemoval(null)}
                />
            )}
        </Page>
    );
}

interface SectionProps {
    notify(text: string): void;
    remove(target: Removal, reload: () => void): void;
}

function GuidelinesSection({ notify }: { notify(text: string): void }) {
    const { t } = useI18n();
    const api = useApi();
    const guidelines = useLoad((client) => client.get<Schemas["GuidelinesDto"]>("/api/v1/saannot"), []);
    const [form, setForm] = useState({ teksti: "", sijainti: "", discord: "" });
    const submit = useSubmit();

    useEffect(() => {
        if (guidelines.data)
            setForm({
                teksti: guidelines.data.teksti ?? "",
                sijainti: guidelines.data.sijainti ?? "",
                discord: guidelines.data.discord ?? "",
            });
    }, [guidelines.data]);

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (form.teksti.trim() === "") return;
        const saved = await submit.run(() =>
            api.send<Schemas["GuidelinesDto"]>("PUT", "/api/v1/saannot", {
                versio: null,
                teksti: form.teksti,
                sijainti: form.sijainti.trim() || null,
                discord: form.discord.trim() || null,
            }),
        );
        if (saved) notify(t("sisalto.saannotJulkaistu", { versio: String(saved.versio ?? "") }));
    };

    const missing = guidelines.error?.syy === "ei-loydy";

    return (
        <Card>
            <SectionTitle>{t("sisalto.saannot")}</SectionTitle>
            <p className="rounded-base bg-secondary-container p-gutter-sm font-body text-body-md text-on-secondary-container">
                {t("sisalto.saannotHuomautus")}
            </p>
            {guidelines.error && !missing && <ErrorMessage error={guidelines.error} onRetry={guidelines.reload} />}
            {guidelines.loading && <Loading />}
            <form onSubmit={save} className="flex flex-col gap-gutter-md">
                <TextArea
                    label={t("sisalto.saantoteksti")}
                    rows={10}
                    value={form.teksti}
                    required
                    onChange={(event) => setForm({ ...form, teksti: event.target.value })}
                />
                <TextArea
                    label={t("sisalto.sijainti")}
                    rows={3}
                    value={form.sijainti}
                    onChange={(event) => setForm({ ...form, sijainti: event.target.value })}
                />
                <TextField
                    label={t("sisalto.discord")}
                    hint={t("sisalto.discordOhje")}
                    type="url"
                    value={form.discord}
                    onChange={(event) => setForm({ ...form, discord: event.target.value })}
                />
                {submit.error !== null && <ErrorMessage error={submit.error} />}
                <Button type="submit" icon="publish" disabled={submit.pending || form.teksti.trim() === ""} className="self-start">
                    {t("sisalto.julkaiseSaannot")}
                </Button>
            </form>
        </Card>
    );
}

function GamesSection({ notify, remove }: SectionProps) {
    const { t } = useI18n();
    const games = useLoad((client) => client.get<Game[]>("/api/v1/pelit"), []);
    const [editing, setEditing] = useState<Game | null>(null);

    return (
        <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
            <Card>
                <SectionTitle>{editing ? t("sisalto.muokkaaPelia", { nimi: editing.nimi ?? "" }) : t("sisalto.lisaaPeli")}</SectionTitle>
                <GameForm
                    key={editing?.id ?? "uusi"}
                    game={editing}
                    onSaved={(game) => {
                        notify(
                            editing
                                ? t("sisalto.peliTallennettu", { nimi: game.nimi ?? "" })
                                : t("sisalto.peliLisatty", { nimi: game.nimi ?? "" }),
                        );
                        setEditing(null);
                        games.reload();
                    }}
                    onCancel={() => setEditing(null)}
                />
            </Card>
            <Card>
                <SectionTitle>{t("sisalto.pelit")}</SectionTitle>
                {games.error && <ErrorMessage error={games.error} onRetry={games.reload} />}
                {games.loading && !games.data && <Loading />}
                {games.data?.length === 0 && <p className="text-on-surface-muted">{t("pelit.eiPeleja")}</p>}
                <ul className="flex flex-col divide-y divide-outline-variant">
                    {games.data?.map((game) => (
                        <li
                            key={game.id}
                            className="flex flex-col gap-gutter-sm py-gutter-sm sm:flex-row sm:items-center sm:justify-between"
                        >
                            <span className="font-title text-title-md text-on-surface">{game.nimi}</span>
                            <div className="flex flex-wrap gap-gutter-sm">
                                <Button
                                    variant="secondary"
                                    icon="edit"
                                    onClick={() => setEditing(game)}
                                    aria-label={t("sisalto.muokkaaNimi", { nimi: game.nimi ?? "" })}
                                >
                                    {t("yleinen.muokkaa")}
                                </Button>
                                <Button
                                    variant="danger"
                                    icon="delete"
                                    aria-label={t("sisalto.poistaNimi", { nimi: game.nimi ?? "" })}
                                    onClick={() =>
                                        remove(
                                            {
                                                text: t("sisalto.poistaPeliVahvistus", { nimi: game.nimi ?? "" }),
                                                path: `/api/v1/pelit/${game.id}`,
                                                done: t("sisalto.peliPoistettu", { nimi: game.nimi ?? "" }),
                                            },
                                            games.reload,
                                        )
                                    }
                                >
                                    {t("yleinen.poista")}
                                </Button>
                            </div>
                        </li>
                    ))}
                </ul>
            </Card>
        </div>
    );
}

function GameForm({ game, onSaved, onCancel }: { game: Game | null; onSaved(game: Game): void; onCancel(): void }) {
    const { t } = useI18n();
    const api = useApi();
    const [name, setName] = useState(game?.nimi ?? "");
    const [description, setDescription] = useState(game?.kuvaus ?? "");
    const [installations, setInstallations] = useState<Installation[]>(game?.asennukset ?? [{ alusta: "pc", palvelu: "", omaTili: false }]);
    const submit = useSubmit();

    const change = (index: number, patch: Partial<Installation>) =>
        setInstallations(installations.map((item, i) => (i === index ? { ...item, ...patch } : item)));
    // Rajapinta vaatii jokaiselle asennukselle palvelun (rajapinta.md, Peli); tyhjä pakollinen kenttä estää lähetyksen (kielto 14).
    const complete = name.trim() !== "" && installations.every((item) => (item.palvelu ?? "").trim() !== "");

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!complete) return;
        const body: Game = {
            id: null,
            nimi: name.trim(),
            kuvaus: description.trim(),
            asennukset: installations.map((item) => ({
                alusta: item.alusta,
                palvelu: (item.palvelu ?? "").trim(),
                omaTili: item.omaTili ?? false,
            })),
        };
        const saved = await submit.run(() =>
            game?.id ? api.send<Game>("PUT", `/api/v1/pelit/${game.id}`, body) : api.send<Game>("POST", "/api/v1/pelit", body),
        );
        if (saved) onSaved(saved);
    };

    return (
        <form onSubmit={save} className="flex flex-col gap-gutter-md">
            <TextField
                label={t("sisalto.pelinNimi")}
                value={name}
                required
                maxLength={100}
                onChange={(event) => setName(event.target.value)}
            />
            <TextArea label={t("sisalto.pelinKuvaus")} value={description} onChange={(event) => setDescription(event.target.value)} />
            <fieldset className="flex flex-col gap-gutter-sm">
                <legend className="font-label text-label-lg text-on-surface">{t("sisalto.asennukset")}</legend>
                {installations.map((installation, index) => (
                    <div
                        key={index}
                        className="grid grid-cols-1 items-end gap-gutter-sm rounded-base border border-outline-variant p-gutter-sm sm:grid-cols-2"
                    >
                        <SelectField
                            label={t("sisalto.asennuksenAlusta", { numero: index + 1 })}
                            value={installation.alusta ?? "pc"}
                            onChange={(event) => change(index, { alusta: event.target.value })}
                        >
                            {platforms.map((item) => (
                                <option key={item} value={item}>
                                    {t(`alusta.${item}`)}
                                </option>
                            ))}
                        </SelectField>
                        <TextField
                            label={t("sisalto.asennuksenPalvelu", { numero: index + 1 })}
                            value={installation.palvelu ?? ""}
                            required
                            onChange={(event) => change(index, { palvelu: event.target.value })}
                        />
                        <CheckboxField
                            label={t("sisalto.asennuksenOmaTili", { numero: index + 1 })}
                            checked={installation.omaTili ?? false}
                            onChange={(event) => change(index, { omaTili: event.target.checked })}
                        />
                        <Button variant="ghost" icon="remove" onClick={() => setInstallations(installations.filter((_, i) => i !== index))}>
                            {t("sisalto.poistaAsennus", { numero: index + 1 })}
                        </Button>
                    </div>
                ))}
                <Button
                    variant="secondary"
                    icon="add"
                    onClick={() => setInstallations([...installations, { alusta: "pc", palvelu: "", omaTili: false }])}
                    className="self-start"
                >
                    {t("sisalto.lisaaAsennus")}
                </Button>
            </fieldset>
            {submit.error !== null && <ErrorMessage error={submit.error} />}
            <div className="flex flex-wrap gap-gutter-sm">
                <Button type="submit" disabled={submit.pending || !complete}>
                    {game ? t("yleinen.tallenna") : t("sisalto.lisaaPeliPainike")}
                </Button>
                {game && (
                    <Button variant="ghost" onClick={onCancel}>
                        {t("yleinen.peruuta")}
                    </Button>
                )}
            </div>
        </form>
    );
}

function NewsSection({ notify, remove }: SectionProps) {
    const { t, date } = useI18n();
    const api = useApi();
    const news = usePaged<Schemas["NewsDto"]>("/api/v1/tiedotteet");
    const [form, setForm] = useState({ otsikko: "", teksti: "" });
    const submit = useSubmit();

    const publish = async (event: FormEvent) => {
        event.preventDefault();
        if (form.otsikko.trim() === "" || form.teksti.trim() === "") return;
        const created = await submit.run(() =>
            api.send<Schemas["NewsDto"]>("POST", "/api/v1/tiedotteet", {
                id: null,
                otsikko: form.otsikko.trim(),
                teksti: form.teksti,
                julkaistu: null,
            }),
        );
        if (created) {
            setForm({ otsikko: "", teksti: "" });
            notify(t("sisalto.tiedoteJulkaistu", { otsikko: created.otsikko ?? "" }));
            news.reload();
        }
    };

    return (
        <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
            <Card>
                <SectionTitle>{t("sisalto.uusiTiedote")}</SectionTitle>
                <form onSubmit={publish} className="flex flex-col gap-gutter-md">
                    <TextField
                        label={t("sisalto.tiedotteenOtsikko")}
                        value={form.otsikko}
                        required
                        maxLength={150}
                        onChange={(event) => setForm({ ...form, otsikko: event.target.value })}
                    />
                    <TextArea
                        label={t("sisalto.tiedotteenTeksti")}
                        rows={6}
                        value={form.teksti}
                        required
                        maxLength={5000}
                        onChange={(event) => setForm({ ...form, teksti: event.target.value })}
                    />
                    {submit.error !== null && <ErrorMessage error={submit.error} />}
                    <Button
                        type="submit"
                        icon="campaign"
                        disabled={submit.pending || form.otsikko.trim() === "" || form.teksti.trim() === ""}
                        className="self-start"
                    >
                        {t("sisalto.julkaiseTiedote")}
                    </Button>
                </form>
            </Card>
            <Card>
                <SectionTitle>{t("sisalto.tiedotteet")}</SectionTitle>
                {news.error && <ErrorMessage error={news.error} onRetry={news.reload} />}
                <ul className="flex flex-col divide-y divide-outline-variant">
                    {news.items.map((item) => (
                        <li key={item.id} className="flex flex-col gap-gutter-sm py-gutter-sm">
                            <div className="flex items-start justify-between gap-gutter-sm">
                                <div className="flex flex-col gap-gutter-xs">
                                    <span className="font-title text-title-md text-on-surface">{item.otsikko}</span>
                                    {item.julkaistu && (
                                        <span className="font-label text-label-sm text-on-surface-muted">{date(item.julkaistu)}</span>
                                    )}
                                </div>
                                <Button
                                    variant="danger"
                                    icon="delete"
                                    aria-label={t("sisalto.poistaNimi", { nimi: item.otsikko ?? "" })}
                                    onClick={() =>
                                        remove(
                                            {
                                                text: t("sisalto.poistaTiedoteVahvistus", { otsikko: item.otsikko ?? "" }),
                                                path: `/api/v1/tiedotteet/${item.id}`,
                                                done: t("sisalto.tiedotePoistettu", { otsikko: item.otsikko ?? "" }),
                                            },
                                            news.reload,
                                        )
                                    }
                                >
                                    {t("yleinen.poista")}
                                </Button>
                            </div>
                            <PlainText text={item.teksti ?? ""} className="line-clamp-3 text-on-surface-muted" />
                        </li>
                    ))}
                </ul>
                {news.loading && <Loading />}
                {news.hasMore && !news.loading && (
                    <Button variant="secondary" onClick={news.more} className="self-center">
                        {t("yleinen.naytaLisaa")}
                    </Button>
                )}
            </Card>
        </div>
    );
}

function ImagesSection({ notify, remove }: SectionProps) {
    const { t, tOr } = useI18n();
    const api = useApi();
    const images = useLoad((client) => client.get<Schemas["ImageResponse"][]>("/api/v1/kuvat"), []);
    const [file, setFile] = useState<File | null>(null);
    const [kind, setKind] = useState("tila");
    const [caption, setCaption] = useState("");
    const [round, setRound] = useState(0);
    const submit = useSubmit();

    const upload = async (event: FormEvent) => {
        event.preventDefault();
        if (!file) return;
        const form = new FormData();
        form.append("tiedosto", file);
        form.append("laji", kind);
        form.append("kuvateksti", caption.trim());
        const created = await submit.run(() => api.send<Schemas["ImageResponse"]>("POST", "/api/v1/kuvat", form));
        if (created) {
            setFile(null);
            setCaption("");
            // Tiedostokentän arvoa ei voi asettaa, joten kenttä luodaan uudelleen.
            setRound(round + 1);
            notify(t("sisalto.kuvaLadattu"));
            images.reload();
        }
    };

    return (
        <div className="grid grid-cols-1 gap-gutter-lg lg:grid-cols-2">
            <Card>
                <SectionTitle>{t("sisalto.lataaKuva")}</SectionTitle>
                <form onSubmit={upload} className="flex flex-col gap-gutter-md">
                    <TextField
                        key={round}
                        label={t("sisalto.kuvatiedosto")}
                        hint={t("sisalto.kuvatiedostoOhje")}
                        type="file"
                        accept="image/jpeg,image/png,image/webp"
                        onChange={(event) => setFile(event.target.files?.[0] ?? null)}
                    />
                    <SelectField label={t("sisalto.kuvanLaji")} value={kind} onChange={(event) => setKind(event.target.value)}>
                        <option value="tila">{t("kuvalaji.tila")}</option>
                        <option value="pohjapiirros">{t("kuvalaji.pohjapiirros")}</option>
                    </SelectField>
                    <TextField
                        label={t("sisalto.kuvateksti")}
                        value={caption}
                        maxLength={200}
                        onChange={(event) => setCaption(event.target.value)}
                    />
                    {submit.error !== null && <ErrorMessage error={submit.error} />}
                    <Button type="submit" icon="upload" disabled={submit.pending || !file} className="self-start">
                        {t("sisalto.lataa")}
                    </Button>
                </form>
            </Card>
            <Card>
                <SectionTitle>{t("sisalto.kuvat")}</SectionTitle>
                {images.error && <ErrorMessage error={images.error} onRetry={images.reload} />}
                {images.data?.length === 0 && <p className="text-on-surface-muted">{t("sisalto.eiKuvia")}</p>}
                <ul className="grid grid-cols-1 gap-gutter-md sm:grid-cols-2">
                    {images.data?.map((image) => (
                        <li key={image.id} className="flex flex-col gap-gutter-sm overflow-hidden rounded-md border border-outline-variant">
                            <img src={image.osoite} alt={image.kuvateksti} className="aspect-video w-full object-cover" loading="lazy" />
                            <div className="flex flex-col gap-gutter-xs px-gutter-sm">
                                <span className="font-label text-label-sm text-on-surface-muted">
                                    {tOr(`kuvalaji.${image.laji}`, image.laji)}
                                </span>
                                {image.kuvateksti && <span className="font-body text-body-md text-on-surface">{image.kuvateksti}</span>}
                            </div>
                            <Button
                                variant="ghost"
                                icon="delete"
                                className="m-gutter-sm self-start"
                                aria-label={t("sisalto.poistaNimi", {
                                    nimi: image.kuvateksti || tOr(`kuvalaji.${image.laji}`, image.laji),
                                })}
                                onClick={() =>
                                    remove(
                                        {
                                            text: t("sisalto.poistaKuvaVahvistus"),
                                            path: `/api/v1/kuvat/${image.id}`,
                                            done: t("sisalto.kuvaPoistettu"),
                                        },
                                        images.reload,
                                    )
                                }
                            >
                                {t("yleinen.poista")}
                            </Button>
                        </li>
                    ))}
                </ul>
            </Card>
        </div>
    );
}

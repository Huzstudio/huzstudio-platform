"use client";
import { useContent } from "./content-context";
import { useState } from "react";
import type { Lang } from "./copy";
export function CopyButton({ value }: { lang: Lang; value: string }) {
  const { pages: t } = useContent();
  const [label, set] = useState(t.copy);
  return (
    <button
      type="button"
      onClick={async () => {
        try {
          await navigator.clipboard.writeText(value);
          set(t.copied);
        } catch {
          set(t.failed);
        }
        setTimeout(() => set(t.copy), 2400);
      }}
      aria-live="polite"
    >
      <svg
        width="16"
        viewBox="0 0 20 20"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.5"
        aria-hidden="true"
      >
        <rect x="7" y="7" width="11" height="11" rx="2" />
        <path d="M4 13H2V2H13V4" />
      </svg>
      {label}
    </button>
  );
}
export function Install({
  lang,
  descriptions,
  more,
}: {
  lang: Lang;
  descriptions: string[];
  more: string;
}) {
  const {
    site: { commands, labels },
    links,
  } = useContent();
  const [i, choose] = useState(0);
  return (
    <div className="codeBox">
      <div className="switches">
        {[labels[0], labels[4]].map((name, j) => (
          <button key={name} onClick={() => choose(j)} aria-pressed={i === j}>
            {name}
          </button>
        ))}
      </div>
      <div key={i} className="terminal">
        <div>
          <b>{i ? " .NET CLI" : "npm"}</b>
          <CopyButton lang={lang} value={commands[i]} />
        </div>
        <code>{commands[i]}</code>
      </div>
      <p>{descriptions[i]}</p>
      <a href={i ? links.nuget : links.install}>{more} ↗</a>
    </div>
  );
}
export function Directory({
  filters,
  items,
}: {
  filters: string[];
  items: {
    title: string;
    href: string;
    image: string;
    group: number;
    name: string;
  }[];
}) {
  const [selected, set] = useState(0);
  return (
    <>
      <div className="switches">
        {filters.map((name, i) => (
          <button
            key={name}
            aria-pressed={selected === i}
            onClick={() => set(i)}
          >
            {name}
          </button>
        ))}
      </div>
      <div key={selected} className="directory">
        {items
          .filter((x) => !selected || x.group === selected)
          .map((x) => (
            <a key={x.href} href={x.href}>
              <img src={x.image} alt="" />
              <div>
                <small>
                  {filters[x.group]} · {x.name}
                </small>
                <h3>{x.title}</h3>
              </div>
              <span>{x.href.startsWith("/") ? "→" : "↗"}</span>
            </a>
          ))}
      </div>
    </>
  );
}
export function Letter({ lang }: { lang: Lang }) {
  const { pages: t, site, images } = useContent();
  const [status, setStatus] = useState<
    "sending" | "sent" | "sendFailed" | "limited" | "invalid" | null
  >(null);
  const busy = status === "sending";
  return (
    <form
      className="letter"
      aria-busy={busy}
      onChange={() => {
        if (!busy) setStatus(null);
      }}
      onSubmit={async (e) => {
        e.preventDefault();
        if (busy) return;
        const form = e.currentTarget;
        const data = new FormData(form);
        const body = String(data.get("body")).trim();
        if (!body) {
          setStatus("invalid");
          return;
        }
        setStatus("sending");
        try {
          const response = await fetch("/api/contact", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
              email: data.get("email"),
              language: lang,
              topic: Number(data.get("topic")),
              body,
            }),
          });
          if (response.status === 204) {
            form.reset();
            setStatus("sent");
          } else
            setStatus(
              response.status === 429
                ? "limited"
                : response.status === 400
                  ? "invalid"
                  : "sendFailed",
            );
        } catch {
          setStatus("sendFailed");
        }
      }}
    >
      <div>
        {t.to}
        <b>{site.email}</b>
        <img src={images["/huzstudio.png"]} alt="" />
      </div>
      <label>
        {t.replyEmail}
        <input
          name="email"
          type="email"
          autoComplete="email"
          maxLength={254}
          disabled={busy}
          required
        />
      </label>
      <label>
        {t.topic}
        <select name="topic" disabled={busy}>
          {t.topics.map((topic, i) => (
            <option key={i} value={i}>
              {topic}
            </option>
          ))}
        </select>
      </label>
      <label>
        {t.body}
        <textarea
          name="body"
          maxLength={1200}
          placeholder={t.placeholder}
          disabled={busy}
          required
        />
      </label>
      <button disabled={busy} className="action">
        {busy ? t.sending : t.send + " ↗"}
      </button>
      <p role="status">{status && !busy ? t[status] : null}</p>
    </form>
  );
}

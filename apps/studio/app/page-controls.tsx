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
export function Letter(_props: { lang: Lang }) {
  const { pages: t, site, images } = useContent();
  const [subject, set] = useState(t.topics[0]),
    [body, write] = useState("");
  return (
    <form
      className="letter"
      onSubmit={(e) => {
        e.preventDefault();
        location.href =
          "mailto:" +
          site.email +
          "?subject=" +
          encodeURIComponent(subject) +
          "&body=" +
          encodeURIComponent(body);
      }}
    >
      <div>
        {t.to}
        <b>{site.email}</b>
        <img src={images["/huzstudio.png"]} alt="" />
      </div>
      <label>
        {t.topic}
        <select value={subject} onChange={(e) => set(e.target.value)}>
          {t.topics.map((topic) => (
            <option key={topic}>{topic}</option>
          ))}
        </select>
      </label>
      <label>
        {t.body}
        <textarea
          maxLength={1200}
          placeholder={t.placeholder}
          value={body}
          onChange={(e) => write(e.target.value)}
          required
        />
      </label>
      <button className="action">{t.send} ↗</button>
    </form>
  );
}

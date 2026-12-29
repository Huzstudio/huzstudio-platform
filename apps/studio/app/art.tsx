"use client";
import { useContent } from "./content-context";
import { useEffect, useRef, useState } from "react";
import { products, logo } from "./products";

export function Launcher({
  lang,
  find,
  empty,
  labels,
}: {
  lang: string;
  find: string;
  empty: string;
  labels: string[];
}) {
  const { images, site } = useContent();
  const modal = useRef<HTMLDialogElement>(null);
  const input = useRef<HTMLInputElement>(null);
  const [query, setQuery] = useState("");
  const [cursor, setCursor] = useState(0);
  const results = products
    .map(([name], i) => ({ name, i }))
    .filter(({ name, i }) =>
      (site.names[name] + " " + labels[i])
        .toLowerCase()
        .includes(query.trim().toLowerCase()),
    );
  useEffect(() => {
    function focus(event: KeyboardEvent) {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === "k") {
        event.preventDefault();
        modal.current?.showModal();
        input.current?.focus();
        input.current?.select();
      }
    }
    window.addEventListener("keydown", focus);
    return () => window.removeEventListener("keydown", focus);
  }, []);
  return (
    <>
      <button
        className="search"
        aria-label={find}
        onClick={() => modal.current?.showModal()}
      >
        <svg
          width="19"
          viewBox="0 0 24 24"
          stroke="currentColor"
          strokeWidth="1.8"
          fill="none"
        >
          <circle cx="10" cy="10" r="7" />
          <path d="m15 15 6 6" />
        </svg>
      </button>
      <dialog
        ref={modal}
        aria-label={find}
        onClick={(e) => {
          if (e.target === modal.current) modal.current.close();
        }}
        onClose={() => {
          setCursor(0);
          setQuery("");
        }}
      >
        <div className="launcher">
          <label>
            <svg
              viewBox="0 0 24 24"
              width="19"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.8"
            >
              <circle cx="10" cy="10" r="7" />
              <path d="m15 15 6 6" />
            </svg>
            <input
              ref={input}
              type="search"
              aria-label={find}
              placeholder={find}
              value={query}
              onChange={(e) => {
                setQuery(e.target.value);
                setCursor(0);
              }}
              onKeyDown={(e) => {
                if (e.key === "Escape") {
                  setQuery("");
                  setCursor(0);
                  modal.current?.close();
                }
                if (!results.length) return;
                if (e.key === "ArrowDown" || e.key === "ArrowUp") {
                  e.preventDefault();
                  setCursor(
                    (cursor +
                      (e.key === "ArrowDown" ? 1 : -1) +
                      results.length) %
                      results.length,
                  );
                }
                if (e.key === "Enter") {
                  modal.current?.close();
                  window.location.assign(
                    "/" + lang + "/products/" + results[cursor].name,
                  );
                }
              }}
            />
            <kbd>⌘ K</kbd>
          </label>
          <div aria-live="polite">
            {results.map(({ name, i }, j) => (
              <a
                key={name}
                href={"/" + lang + "/products/" + name}
                data-active={j === cursor}
                onClick={() => modal.current?.close()}
                onMouseEnter={() => setCursor(j)}
                onFocus={() => setCursor(j)}
              >
                <img src={images[logo(name)]} alt="" />
                {site.names[name]}
                <small>{labels[i].split(" ·")[0]}</small>
                <span>{j === cursor ? "↵" : "↓"}</span>
              </a>
            ))}
            {!results.length && <p>{empty}</p>}
          </div>
        </div>
      </dialog>
    </>
  );
}

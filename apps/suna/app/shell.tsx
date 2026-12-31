"use client";
import { ThemeProvider, useTheme } from "@huzstudio/suna-themes/react";
import type { MouseEvent, ReactNode } from "react";
import Image from "next/image";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useLayoutEffect, useRef, useState, useSyncExternalStore } from "react";
import {
  LogoGithubIcon,
  SunnyIcon,
  MoonIcon,
  MenuIcon,
  CloseIcon,
  SearchIcon,
  ArrowRightIcon,
} from "@huzstudio/suna-icons";
import { blockGroups } from "./blocks/catalog";
import { changelog, index, sidebarGroups, sidebarComponentGroups } from "./navigation";
import { docsTheme } from "./theme";

function keepCurrentLinkVisible(rail: HTMLElement | null) {
  if (!rail?.clientHeight) return;
  const selected = rail.querySelector('.rail-links [aria-current]');
  if (!selected) return;

  const { top, bottom } = selected.getBoundingClientRect();
  const { top: railTop, bottom: railBottom } = rail.getBoundingClientRect();
  rail.scrollTop += Math.min(0, top - railTop) || Math.max(0, bottom - railBottom);
}

const sidebarAnchors = new Set(
  [...sidebarGroups, ...sidebarComponentGroups].flatMap(({ items }) =>
    items.map(({ href }) => href).filter((href) => href.includes("#")),
  ),
);

function subscribeToHash(onChange: () => void) {
  window.addEventListener("hashchange", onChange);
  return () => window.removeEventListener("hashchange", onChange);
}

function SideLinks({
  path,
  currentHref,
  close,
}: {
  path: string;
  currentHref: string;
  close?: () => void;
}) {
  const isBlocks = path === "/blocks" || path.startsWith("/blocks/");
  function renderItems(items: readonly { title: string; href: string }[]) {
    return (
      <ul>
        {items.map(({ title, href }) => {
          const ariaCurrent = currentHref === href ? (href.includes("#") ? "location" : "page") : undefined;
          const samePageHash = href.startsWith(path + "#") ? href.slice(path.length) : undefined;
          return (
            <li key={href}>
              {samePageHash ? (
                <a href={samePageHash} onClick={close} aria-current={ariaCurrent}>
                  {title}
                </a>
              ) : (
                <Link href={href} onClick={close} aria-current={ariaCurrent} prefetch={false}>
                  {title}
                </Link>
              )}
            </li>
          );
        })}
      </ul>
    );
  }

  return (
    <nav className="rail-links" aria-label="Documentation pages">
      {(isBlocks ? blockGroups : sidebarGroups).map(({ title, items }) => (
        <section className="rail-group" key={title}>
          <h2>{title}</h2>
          {renderItems(items)}
        </section>
      ))}
      {!isBlocks && (<section className="rail-group">
        <h2>Components</h2>
        {sidebarComponentGroups.map(({ title, items }) => (
          <section className="rail-category" key={title}>
            <h3>{title}</h3>
            {renderItems(items)}
          </section>
        ))}
      </section>)}
    </nav>
  );
}

function Search({ close }: { close: () => void }) {
  const [query, setQuery] = useState("");
  const [active, setActive] = useState(0);
  const router = useRouter();
  const terms = query.toLowerCase().split(/[\s-]+/).filter(Boolean);
  const results = index.filter((item) => terms.every((term) => item.searchText.includes(term)));
  useEffect(() => {
    document.getElementById("match-" + active)?.scrollIntoView({ block: "nearest", behavior: "instant" });
  }, [active, query]);
  return (
    <div className="finder">
      <div className="query">
        <SearchIcon size={20} />
        <input
          aria-label="Search documentation"
          role="combobox"
          aria-expanded="true"
          aria-autocomplete="list"
          aria-controls="matches"
          aria-activedescendant={results.length ? "match-" + active : undefined}
          placeholder="Search documentation…"
          value={query}
          onChange={(e) => {
            setQuery(e.target.value);
            setActive(0);
          }}
          onKeyDown={(e) => {
            if (e.nativeEvent.isComposing || !results.length) return;
            if (e.key === "ArrowDown" || e.key === "ArrowUp") {
              e.preventDefault();
              setActive(
                (active + (e.key === "ArrowDown" ? 1 : -1) + results.length) % results.length,
              );
            }
            if (e.key === "Enter") {
              e.preventDefault();
              router.push(results[active].href);
              close();
            }
          }}
        />
        <button onClick={close} aria-label="Close search">
          <CloseIcon size={20} />
        </button>
      </div>
      <div id="matches" role="listbox" aria-label="Results">
        {results.map((item, i) => (
          <Link
            prefetch={false}
            key={item.href}
            role="option"
            tabIndex={-1}
            id={"match-" + i}
            aria-selected={active === i}
            href={item.href}
            onClick={close}
          >
            <span>
              {item.title}
              <small>{item.section}</small>
            </span>
            <ArrowRightIcon size={16} />
          </Link>
        ))}
      </div>
      {!results.length && <p role="status">No matching pages. Try a component name.</p>}
    </div>
  );
}

export function DocsTheme({ children }: { children: ReactNode }) {
  return <ThemeProvider {...docsTheme}>{children}</ThemeProvider>;
}

const sunaPackages = ["suna-ui", "suna-themes", "suna-icons", "suna-tokens", "suna-charts"];

// The first Suna packages appeared on npm on 2026-12-24 (UTC).
const firstRelease = Date.UTC(2026, 11, 24);
const day = 86_400_000;

function downloadPeriods(now: number) {
  const today = Math.floor(now / day) * day;
  const date = (time: number) => new Date(time).toISOString().slice(0, 10);
  const periods: string[] = [];
  // Use disjoint annual windows through the last complete UTC day.
  for (let start = firstRelease; start < today; start += 365 * day) {
    const end = Math.min(start + 365 * day, today) - day;
    periods.push(`${date(start)}:${date(end)}`);
  }
  return periods;
}

async function getDownloads(name: string, period: string, signal: AbortSignal) {
  const response = await fetch(
    `https://api.npmjs.org/downloads/point/${period}/@huzstudio%2F${name}`,
    { signal },
  );
  if (response.status === 404 && name === "suna-charts") return 0;
  if (!response.ok) throw new Error("npm download count unavailable");
  const { downloads }: { downloads?: unknown } = await response.json();
  if (typeof downloads !== "number" || !Number.isSafeInteger(downloads) || downloads < 0) {
    throw new Error("Invalid npm download count");
  }
  return downloads;
}

const fullDownloads = new Intl.NumberFormat("en");

function GitHubLink() {
  const [downloads, setDownloads] = useState<number | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    async function loadDownloads() {
      try {
        const counts = await Promise.all(
          downloadPeriods(Date.now()).flatMap((period) =>
            sunaPackages.map((name) => getDownloads(name, period, controller.signal)),
          ),
        );
        setDownloads(counts.reduce((total, count) => total + count, 0));
      } catch {
        // Keep the GitHub link usable when the npm counter is unavailable.
      }
    }
    void loadDownloads();
    return () => controller.abort();
  }, []);

  const detail =
    downloads === null
      ? "npm download count unavailable"
      : `${fullDownloads.format(downloads)} all-time npm downloads across all versions of Suna UI, Themes, Icons, Tokens and Charts`;

  return (
    <a
      className="github-link"
      href="https://github.com/Huzstudio/suna"
      aria-label={`Suna on GitHub · ${detail}`}
      title={detail}
    >
      <LogoGithubIcon size={22} variant="filled" aria-hidden="true" />
      <span aria-hidden="true">
        {downloads === null ? "—" : fullDownloads.format(downloads)}
      </span>
    </a>
  );
}

function ThemeToggle() {
  const { resolvedTheme, setTheme } = useTheme();
  return (
    <button
      className="theme-toggle"
      aria-label="Toggle color theme"
      onClick={() => setTheme(resolvedTheme === "dark" ? "light" : "dark")}
    >
      <SunnyIcon size={21} className="sun" />
      <MoonIcon size={19} className="moon" />
    </button>
  );
}

export function Shell() {
  const path = usePathname().replace(/\/$/, "") || "/";
  const hash = useSyncExternalStore(subscribeToHash, () => window.location.hash, () => "");
  const currentHref = sidebarAnchors.has(path + hash) ? path + hash : path;
  const menu = useRef<HTMLDialogElement>(null);
  const menuScroll = useRef(0);
  const search = useRef<HTMLDialogElement>(null);
  const side = useRef<HTMLElement>(null);
  const [searchOpen, setSearchOpen] = useState(false);
  function openSearch(event: MouseEvent<HTMLButtonElement>) {
    event.currentTarget.focus({ preventScroll: true });
    setSearchOpen(true);
  }
  useLayoutEffect(() => {
    if (searchOpen) {
      menu.current?.close();
      search.current?.showModal();
    }
  }, [searchOpen]);
  useEffect(() => {
    function shortcut(e: KeyboardEvent) {
      if (!e.isComposing && (e.metaKey || e.ctrlKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        setSearchOpen(true);
      }
    }
    window.addEventListener("keydown", shortcut);
    return () => window.removeEventListener("keydown", shortcut);
  }, []);
  useLayoutEffect(() => {
    keepCurrentLinkVisible(side.current);
  }, [currentHref]);
  const nav = [
    ["Overview", "/"],
    ["Foundations", "/foundations"],
    ["Components", "/components"],
    [changelog.title, changelog.href],
    ["Blocks", "/blocks"],
  ];
  const current = nav.find(([, href]) => href !== "/" && path.startsWith(href))?.[0] ?? "Overview";
  return (
    <>
      <a className="skip" href="#content">
        Skip to content
      </a>
      <header className="mast">
        <Link href="/" className="brand">
          <Image src="/brand/suna-horizontal.svg" alt="Suna" width={161} height={32} unoptimized />
        </Link>
        <nav aria-label="Main">
          {nav.map(([title, href]) => (
            <Link
              href={href}
              key={title}
              aria-current={path === href ? "page" : current === title ? "location" : undefined}
            >
              {title}
            </Link>
          ))}
        </nav>
        <div className="tools">
          <button
            type="button"
            className="search"
            aria-label="Search"
            aria-haspopup="dialog"
            aria-keyshortcuts="Control+k Meta+k"
            onClick={openSearch}
          >
            <SearchIcon size={18} />
            <span>Search…</span>
            <kbd aria-hidden="true">⌘ K</kbd>
          </button>
          <GitHubLink />
          <ThemeToggle />
          <button
            className="compact"
            onClick={(event) => {
              event.currentTarget.focus({ preventScroll: true });
              const dialog = menu.current;
              if (!dialog) return;
              dialog.showModal();
              dialog.scrollTop = menuScroll.current;
              keepCurrentLinkVisible(dialog);
            }}
            aria-label="Open navigation"
            aria-haspopup="dialog"
          >
            <MenuIcon size={24} />
          </button>
        </div>
      </header>
      <aside className="rail" ref={side}>
        <SideLinks path={path} currentHref={currentHref} />
      </aside>
      <dialog
        ref={menu}
        className="mobile rail"
        aria-label="Navigation"
        onScroll={(event) => {
          if (event.currentTarget.open) menuScroll.current = event.currentTarget.scrollTop;
        }}
      >
        <div className="mobile-rail-controls">
          <button aria-label="Close navigation" onClick={() => menu.current?.close()}>
            <CloseIcon size={22} />
          </button>
        </div>
        <nav aria-label="Sections">
          {nav.map(([title, href]) => (
            <Link
              key={title}
              href={href}
              aria-current={path === href ? "page" : undefined}
              onClick={() => menu.current?.close()}
            >
              {title}
            </Link>
          ))}
        </nav>
        <SideLinks path={path} currentHref={currentHref} close={() => menu.current?.close()} />
      </dialog>
      <dialog
        className="palette"
        aria-label="Search documentation"
        ref={search}
        onClose={() => setSearchOpen(false)}
        onClick={(e) => {
          if (e.target === e.currentTarget) search.current?.close();
        }}
      >
        {searchOpen && <Search close={() => search.current?.close()} />}
      </dialog>
    </>
  );
}

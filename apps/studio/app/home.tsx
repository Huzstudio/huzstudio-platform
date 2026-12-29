"use client";
import { heroColumns } from "./hero-images";
import { useContent } from "./content-context";
import { useRef, useState, useEffect } from "react";
import { usePathname } from "next/navigation";
import { Launcher } from "./art";
import { products, logo } from "./products";

import type { Content } from "./copy";

export function Header({ c, lang }: { c: Content; lang: string }) {
  const { images, links, site, discovery } = useContent();
  const path = usePathname();
  const root = "/" + lang;
  const [banner, setBanner] = useState(true);
  const [open, setOpen] = useState("");
  const [mobile, setMobile] = useState(false);
  const ref = useRef<HTMLElement>(null);
  function close() {
    setOpen("");
    setMobile(false);
  }
  useEffect(() => {
    function outside(e: Event) {
      if (!ref.current?.contains(e.target as Node)) close();
    }
    function escape(e: KeyboardEvent) {
      if (e.key === "Escape") close();
    }
    document.addEventListener("pointerdown", outside);
    document.addEventListener("keydown", escape);
    return () => {
      document.removeEventListener("pointerdown", outside);
      document.removeEventListener("keydown", escape);
    };
  }, []);
  function dropdown(id: string, title: string, items: React.ReactNode) {
    const href =
      id === "languages"
        ? null
        : root + "/" + (id === "catalog" ? "products" : id);
    return (
      <div className={"drop " + id}>
        {href && (
          <a href={href} aria-current={path === href ? "page" : undefined}>
            {title}
          </a>
        )}
        <button
          aria-label={href ? title + " · " + c.menu : undefined}
          aria-expanded={open === id}
          onClick={() => setOpen(open === id ? "" : id)}
        >
          {!href && title}
          <svg
            width="13"
            viewBox="0 0 16 16"
            stroke="currentColor"
            fill="none"
            strokeWidth="1.5"
          >
            <path d="m3 6 5 5 5-5" />
          </svg>
        </button>
        {open === id && <div className="panel">{items}</div>}
      </div>
    );
  }
  return (
    <>
      {banner && (
        <div className="banner">
          <a href={links.suna}>
            {c.news} <u>{c.more} ↗</u>
          </a>
          <button aria-label={c.close} onClick={() => setBanner(false)}>
            ×
          </button>
        </div>
      )}
      <header
        ref={ref}
        onClick={(e) => {
          if ((e.target as HTMLElement).closest("a")) close();
        }}
      >
        <div className="wrap bar">
          <a className="brand" href={root}>
            <img src={images["/huzstudio.png"]} width="28" height="28" alt="" />
            {site.brand}
          </a>
          <nav data-open={mobile}>
            {dropdown(
              "catalog",
              c.nav[0],
              <>
                {products.map(([name], i) => (
                  <a key={name} href={root + "/products/" + name}>
                    <img src={images[logo(name)]} alt="" />
                    <div>
                      {site.names[name]}
                      <small>{c.labels[i]}</small>
                    </div>
                  </a>
                ))}
                <a href={root + "/products"}>{c.explore} →</a>
              </>,
            )}

            {dropdown(
              "developers",
              c.nav[1],
              <>
                <a href={root + "/developers"}>{discovery.resources}</a>
                <a href={links.github}>{site.labels[2]} ↗</a>
                <a href={links.suna}>
                  {site.labels[0]} {site.labels[9]} ↗
                </a>
                <a href={links.nuget}>
                  {site.labels[4]} · {site.labels[5]} ↗
                </a>
              </>,
            )}
            {dropdown(
              "resources",
              c.resources,
              <>
                <a href={root + "/blog/metric-tags"}>
                  {c.engineering} · {site.labels[4]}
                </a>
                <a href={root + "/blog/design-tokens"}>
                  {c.design} · {site.labels[0]}
                </a>
                <a href={root + "/blog/refunds"}>
                  {site.labels[1]} · {site.labels[6]}
                </a>
              </>,
            )}
            {dropdown(
              "company",
              c.nav[2],
              <>
                <a href={root + "/updates"}>{c.latest}</a>
                <a href={root + "/faq"}>{discovery.faq}</a>
                <a href={links.github}>{c.opensource} ↗</a>
                <a href={"mailto:" + site.email}>{site.email} ↗</a>
              </>,
            )}
            <a href={root + "/blog"}>{c.blog}</a>
          </nav>
          <aside>
            <Launcher
              lang={lang}
              find={c.find}
              empty={c.empty}
              labels={c.labels}
            />
            {dropdown(
              "languages",
              lang.toUpperCase(),
              ["English", "Türkçe", "Русский"].map((name, i) => (
                <a
                  key={name}
                  href={"/" + ["en", "tr", "ru"][i] + path.slice(root.length)}
                >
                  {name}
                </a>
              )),
            )}
            <a className="action" href={"/" + lang + "/contact"}>
              {c.nav[3]}
            </a>
            <button
              className="toggle"
              aria-label={c.menu}
              aria-expanded={mobile}
              onClick={() => {
                setMobile(!mobile);
                setOpen("");
              }}
            >
              {mobile ? (
                "×"
              ) : (
                <svg
                  width="22"
                  viewBox="0 0 22 22"
                  stroke="currentColor"
                  strokeWidth="1.6"
                >
                  <path d="M1 7h20M1 15h20" />
                </svg>
              )}
            </button>
          </aside>
        </div>
      </header>
    </>
  );
}

export function Hero({ c, lang }: { c: Content; lang: string }) {
  const { images, site } = useContent();
  const [paused, setPaused] = useState(false);
  return (
    <>
      <section className="hero" data-paused={paused}>
        <div className="gallery" aria-hidden="true">
          <div className="hero-strip">
            {heroColumns.map((names, i) => (
              <div className="track" key={i}>
                {names.map((name) => {
                  const path = "/hero/" + name + ".webp";
                  const src = images[path];
                  return (
                    <div className="frame" key={name}>
                      <img
                        src={src}
                        srcSet={
                          src === path
                            ? "/hero/" +
                              name +
                              "-720.webp 1x, /hero/" +
                              name +
                              "-720.webp 2x, " +
                              path +
                              " 3x"
                            : undefined
                        }
                        alt=""
                      />
                      {name === "suna" && src === path && (
                        <img
                          className="hero-mark"
                          src={images["/suna.svg"]}
                          alt=""
                        />
                      )}
                    </div>
                  );
                })}
              </div>
            ))}
          </div>
        </div>
        <div className="pitch">
          <h1>
            {c.title[0]}
            <br />
            {c.title[1]}
          </h1>
          <p>{c.intro}</p>
          <div className="actions">
            <a className="action accent" href={"/" + lang + "/products"}>
              {c.explore} <span>→</span>
            </a>
            <a className="action secondary" href={"/" + lang + "/contact"}>
              {c.talk}
            </a>
          </div>
        </div>
        <button
          className="pause"
          aria-label={paused ? c.resume : c.pause}
          onClick={() => setPaused(!paused)}
        >
          {paused ? "▶" : "Ⅱ"}
        </button>
      </section>
      <div className="logos">
        {products.map(([name]) => (
          <a href={"/" + lang + "/products/" + name} key={name}>
            <img src={images[logo(name)]} alt="" />
            {site.names[name]}
          </a>
        ))}
      </div>
    </>
  );
}

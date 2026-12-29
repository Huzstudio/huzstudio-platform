"use client";
import { useRef, useState, type CSSProperties, type ReactNode } from "react";

type Slide = {
  title: string;
  label: string;
  href: string;
  link: string;
  art: ReactNode;
};
export function Gallery({
  slides,
  heading,
  controls,
}: {
  slides: Slide[];
  heading: string;
  controls: string[];
}) {
  const [active, setActive] = useState(0);
  const start = useRef(0);
  const n = slides.length,
    current = slides[active];
  function move(by: number) {
    setActive((i) => (i + by + n) % n);
  }
  return (
    <section
      className="selection"
      id="technology"
      aria-label={heading}
      onKeyDown={(e) => {
        if (e.key === "ArrowLeft" || e.key === "ArrowRight") {
          e.preventDefault();
          move(e.key === "ArrowLeft" ? -1 : 1);
        }
      }}
    >
      <h2>{heading}</h2>
      <div
        className="fan"
        onTouchStart={(e) => (start.current = e.touches[0].clientX)}
        onTouchEnd={(e) => {
          const delta = e.changedTouches[0].clientX - start.current;
          if (Math.abs(delta) > 45) move(delta < 0 ? 1 : -1);
        }}
      >
        {slides.map(({ art, label, title, href }, i) => {
          const half = Math.floor(n / 2),
            d = ((i - active + n + half) % n) - half;
          const style = {
            "--offset": d,
            "--dist": Math.abs(d),
            zIndex: n - Math.abs(d),
            visibility: Math.abs(d) > 3 ? "hidden" : "visible",
          } as CSSProperties;
          const content = (
            <>
              {art}
              <span>{label}</span>
            </>
          );
          return (
            <div
              key={i}
              style={style}
              data-side={d > 0 ? "right" : "left"}
              className="fanCard"
            >
              {d === 0 ? (
                <a
                  href={href}
                  aria-label={label + " — " + title}
                  draggable={false}
                >
                  {content}
                </a>
              ) : (
                <button
                  tabIndex={-1}
                  aria-label={label + " — " + title}
                  onClick={() => setActive(i)}
                >
                  {content}
                </button>
              )}
            </div>
          );
        })}
      </div>
      <div className="caption">
        <button aria-label={controls[0]} onClick={() => move(-1)}>
          <svg
            aria-hidden="true"
            width="23"
            height="23"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.8"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <path d="M4 12h16m-7-7 7 7-7 7" />
          </svg>
        </button>
        <div aria-live="polite">
          <h3>{current.title}</h3>
          <a href={current.href}>{current.link} ↗</a>
        </div>
        <button aria-label={controls[1]} onClick={() => move(1)}>
          <svg
            aria-hidden="true"
            width="23"
            height="23"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.8"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <path d="M4 12h16m-7-7 7 7-7 7" />
          </svg>
        </button>
      </div>
    </section>
  );
}

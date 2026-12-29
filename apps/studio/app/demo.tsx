"use client";
import { useContent } from "./content-context";
import { useState } from "react";
import { Dine, Metrics } from "./previews";
import { logo, products } from "./products";

function Options({
  values,
  value,
  set,
}: {
  values: string[];
  value: number;
  set: (v: number) => void;
}) {
  return (
    <div className="opts">
      {values.map((text, i) => (
        <button key={text} aria-pressed={i === value} onClick={() => set(i)}>
          {text}
        </button>
      ))}
    </div>
  );
}
export function Demo({
  index,
  t,
  lang,
  color,
  template,
}: {
  index: number;
  t: string[];
  lang: string;
  color: string;
  template: string;
}) {
  const [value, set] = useState(0),
    [dark, setDark] = useState(false),
    [mail, setMail] = useState(true);
  const { images, site } = useContent();
  const name = products[index][0];
  const money = (n: number) =>
    new Intl.NumberFormat(lang, {
      style: "currency",
      currency: "TRY",
      minimumFractionDigits: 2,
    }).format(n);
  const colors = ["#415de3", "#027862", "#b34519", "#8743c8"];
  return (
    <div className={"stage " + name}>
      {index === 0 && (
        <div className="sample receipt">
          <div className="line">
            <b>
              <img src={images[logo(name)]} alt="" />
              {site.names.payhuz}
            </b>
            <small>{site.labels[6]}</small>
          </div>
          <p>{t[4]}</p>
          <strong aria-live="polite">{money(value ? 900 : 1250)}</strong>
          <Options values={t.slice(0, 2)} value={value} set={set} />
          <div className="line entry">
            <span>✓ &nbsp; {t[2]}</span>
            {money(1250)}
          </div>
          <div className="line entry">
            <span>↩ &nbsp; {t[3]}</span>
            {value ? "−" + money(350) : "—"}
          </div>
        </div>
      )}
      {index === 1 && <Metrics example={t[7]} period={t[6]} />}
      {index === 2 && (
        <div
          className="sample theme"
          data-dark={dark}
          style={{ "--tone": colors[value] } as React.CSSProperties}
        >
          <div className="line">
            <b>
              <img src={images[logo(name)]} alt="" />
              {site.labels[0]}
            </b>
            <small>{site.labels[7]}</small>
          </div>
          <div className="line tones">
            <span>{color}</span>
            <div>
              {colors.map((v, i) => (
                <button
                  key={v}
                  style={{ background: v }}
                  aria-label={color + " " + v}
                  aria-pressed={value === i}
                  onClick={() => set(i)}
                />
              ))}
            </div>
          </div>
          <label className="line entry">
            {t[10]}
            <input
              type="checkbox"
              role="switch"
              checked={dark}
              onChange={() => setDark(!dark)}
            />
          </label>
          <label className="line entry">
            {t[9]}
            <input
              type="checkbox"
              role="switch"
              checked={mail}
              onChange={() => setMail(!mail)}
            />
          </label>
        </div>
      )}
      {index === 3 && <Dine lang={lang} template={template} />}
    </div>
  );
}

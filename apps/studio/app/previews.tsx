"use client";
import { useContent } from "./content-context";
import { useId, useState } from "react";

const readings = [
  {
    label: "HTTP p95",
    unit: " ms",
    color: "#415ee9",
    data: [
      86, 82, 97, 101, 91, 89, 104, 98, 110, 124, 109, 98, 111, 99, 104, 140,
      205, 270, 254, 168, 151, 137, 145, 139, 130, 126, 113, 119, 124, 117, 120,
    ],
  },
  {
    label: "CPU",
    unit: "%",
    color: "#008978",
    data: [
      21, 24, 23, 29, 30, 32, 25, 27, 23, 28, 38, 30, 34, 33, 28, 34, 42, 57,
      61, 51, 40, 32, 38, 34, 36, 29, 25, 28, 34, 31, 32,
    ],
  },
  {
    label: "GC Heap",
    unit: " MB",
    color: "#bd5b20",
    data: [
      158, 182, 211, 228, 256, 291, 330, 171, 180, 212, 237, 261, 294, 310, 342,
      382, 408, 459, 472, 209, 230, 267, 292, 320, 338, 378, 402, 199, 220, 242,
      260,
    ],
  },
];

function time(pos: number) {
  return pos === 30 ? "15:00" : "14:" + String(pos * 2).padStart(2, "0");
}

export function Metrics({
  example,
  period,
}: {
  example: string;
  period: string;
}) {
  const [pos, setPos] = useState(18);
  const { images, site } = useContent();
  const id = useId();
  return (
    <div className="telemetry">
      <div className="tele-head">
        <b>
          <img alt="" width="26" src={images["/netmetric.png"]} />
          {site.labels[4]}
        </b>
        <small>{example}</small>
      </div>
      <div className="tele-body">
        {readings.map(({ label, unit, data, color }, i) => {
          const key = id + i;
          const peak = Math.max(...data);
          const y = (v: number) => 64 - (v / peak) * 56;
          const line = data
            .map((v, j) => (j ? "L" : "M") + j * 10 + " " + y(v))
            .join(" ");
          return (
            <div className="signal" key={label}>
              <div>
                <small>{label}</small>
                <strong>
                  {data[pos]}
                  <span>{unit}</span>
                </strong>
              </div>
              <div className="plot">
                <svg
                  viewBox="0 0 300 66"
                  preserveAspectRatio="none"
                  aria-hidden="true"
                >
                  <defs>
                    <linearGradient id={key} x2="0" y2="1">
                      <stop stopColor={color} stopOpacity=".25" />
                      <stop offset="1" stopColor={color} stopOpacity=".01" />
                    </linearGradient>
                  </defs>
                  <path d={line + " L300 66H0Z"} fill={"url(#" + key + ")"} />
                  <path
                    d={line}
                    fill="none"
                    stroke={color}
                    strokeLinejoin="round"
                    strokeWidth="2"
                    vectorEffect="non-scaling-stroke"
                  />
                </svg>
                <i
                  style={{
                    left: (pos / 30) * 100 + "%",
                    top: (y(data[pos]) / 66) * 100 + "%",
                    background: color,
                  }}
                />
              </div>
            </div>
          );
        })}
        <div className="timeline">
          <span style={{ left: (pos / 30) * 100 + "%" }}>
            <b>{time(pos)}</b>
          </span>
          <input
            type="range"
            min="0"
            max="30"
            step="1"
            aria-label={period}
            aria-valuetext={
              time(pos) +
              " " +
              readings
                .map((r) => r.label + " " + r.data[pos] + r.unit)
                .join(", ")
            }
            value={pos}
            onChange={(e) => setPos(e.currentTarget.valueAsNumber)}
            onPointerMove={(e) => {
              if (e.pointerType === "mouse" && !e.buttons) {
                const rect = e.currentTarget.getBoundingClientRect();
                setPos(
                  Math.round(
                    Math.min(
                      1,
                      Math.max(0, (e.clientX - rect.left) / rect.width),
                    ) * 30,
                  ),
                );
              }
            }}
          />
        </div>
      </div>
      <div className="tele-foot">
        <span>{period}</span>
        <div>
          <span>14:00</span>
          <span>14:30</span>
          <span>15:00</span>
        </div>
      </div>
    </div>
  );
}

const dishes = ["herb-butter-steak.png", "pasta.webp", "tiramisu-slice.png"];
export function Dine({ template }: { lang: string; template: string }) {
  const { images, site, menu: words } = useContent();
  const [dish, select] = useState(1);
  const [style, change] = useState(0);

  return (
    <div className="tasting" data-theme-index={style}>
      <div className="menu-page">
        <div className="restaurant">{site.restaurant}</div>
        <small>{words[0]}</small>
        <div className="courses">
          {dishes.map((src, i) => (
            <button
              key={src}
              onClick={() => select(i)}
              aria-pressed={dish === i}
            >
              <b>{words[1 + i * 2]}</b>
              <span>{words[2 + i * 2]}</span>
              <em>₺{[680, 420, 240][i]}</em>
            </button>
          ))}
        </div>
        <div className="inks">
          {["Bistro", "Garden", "Editorial"].map((label, i) => (
            <button
              key={label}
              aria-label={template + " · " + label}
              title={label}
              aria-pressed={style === i}
              onClick={() => change(i)}
            />
          ))}
        </div>
      </div>
      <div className="dish" data-dish={dish}>
        <img
          key={dish}
          className="food"
          src={images["/" + dishes[dish]]}
          alt={words[1 + dish * 2]}
        />
        {dish === 1 && (
          <img className="leaf" src={images["/basil-top.webp"]} alt="" />
        )}
        <div className="browse">
          <button aria-label={words[7]} onClick={() => select((dish + 2) % 3)}>
            ←
          </button>
          <span aria-live="polite">0{dish + 1} / 03</span>
          <button aria-label={words[8]} onClick={() => select((dish + 1) % 3)}>
            →
          </button>
        </div>
      </div>
    </div>
  );
}

import { heroColumns } from "./hero-images.ts";
import { technologyCards } from "./technology.ts";
import { copy, type Lang } from "./copy.ts";
import { discovery } from "./discovery-copy.ts";
import { notes } from "./notes.ts";
import { pageCopy } from "./page-copy.ts";
import { products } from "./products.ts";
import { menu } from "./menu.ts";

export function defaults(lang: Lang) {
  const images = Object.fromEntries(
    [
      ...heroColumns.flat().map((name) => "hero/" + name + ".webp"),
      "basil-top.webp",
      "developers.webp",
      "dine.svg",
      "gallery-background.webp",
      "herb-butter-steak.png",
      "huzstudio.png",
      "netmetric.png",
      "pasta.webp",
      "payhuz.svg",
      "payments.webp",
      "qr-table.webp",
      "reporting.webp",
      "sky.webp",
      "suna.svg",
      "tiramisu-slice.png",
      "partial-refunds.webp",
      "cohort-retention.webp",
    ].map((file) => ["/" + file, "/" + file]),
  );
  return {
    tech: technologyCards(lang),
    copy: copy[lang],
    discovery: discovery[lang],
    pages: pageCopy[lang],
    notes: notes[lang],
    menu: menu[lang],
    images,
    site: {
      brand: "huzstudio",
      title: "huzstudio — Product & Design Studio",
      email: "info@huzstudio.com",
      restaurant: "Mola",
      names: Object.fromEntries(products.map(([id]) => [id, id])),
      labels: [
        "Suna",
        "Payhuz",
        "GitHub",
        "Dine",
        "NetMetric",
        "NuGet",
        "Sandbox",
        "React",
        ".NET",
        "Design System",
      ],
      commands: [
        "npm install @huzstudio/suna-ui @huzstudio/suna-themes @huzstudio/suna-tokens",
        "dotnet add package NetMetric",
      ],
    },
    links: {
      ...Object.fromEntries(products),
      github: "https://github.com/huzstudio",
      nuget: "https://www.nuget.org/packages/NetMetric/",
      quick: "https://suna.huzstudio.com/quick-start",
      install: "https://suna.huzstudio.com/installation",
    },
  };
}
export type StudioContent = ReturnType<typeof defaults>;
export function fields(
  value: object,
  prefix = "",
  out: Record<string, string> = {},
) {
  for (const [key, item] of Object.entries(value)) {
    const path = prefix ? prefix + "." + key : key;
    if (typeof item === "string") out[path] = item;
    else fields(item, path, out);
  }
  return out;
}

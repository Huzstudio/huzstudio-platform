import { cache } from "react";
import { notFound } from "next/navigation";
import { defaults } from "./defaults";
import type { Lang } from "./copy";

type Values = Record<string, string>;
type Snapshot = { expires: number; data: Promise<Values> };

// Route bundles share the same three language snapshots in the server process.
const runtime = globalThis as typeof globalThis & {
  studioSnapshots?: Map<Lang, Snapshot>;
};
const snapshots = (runtime.studioSnapshots ??= new Map<Lang, Snapshot>());

async function readPublished(origin: string, lang: Lang) {
  const response = await fetch(
    new URL("/admin/v1/studio/published/" + lang, origin),
    {
      cache: "no-store",
      redirect: "error",
      signal: AbortSignal.timeout(4000),
    },
  );
  if (!response.ok) throw Error("Studio content unavailable");
  return (await response.json()) as Values;
}

function published(origin: string, lang: Lang) {
  if (process.env.NODE_ENV !== "production") return readPublished(origin, lang);
  const previous = snapshots.get(lang);
  if (previous && previous.expires > Date.now()) return previous.data;

  // Share concurrent refreshes and keep serving the last successful publication.
  const data = readPublished(origin, lang).catch<Values>(() => {
    console.warn("Studio content refresh failed", lang);
    return previous?.data ?? {};
  });
  snapshots.set(lang, { expires: Date.now() + 15000, data });
  return data;
}

export const content = cache(async (lang: Lang) => {
  if (!["tr", "en", "ru"].includes(lang)) notFound();
  const result = {
    ...structuredClone(defaults(lang)),
    posts: [] as { slug: string; title: string; body: string; image: string }[],
  };
  const origin = process.env.STUDIO_CONTENT_ORIGIN;
  if (!origin) return result;
  const values = await published(origin, lang);
  function apply(group: object, prefix = "") {
    for (const [key, original] of Object.entries(group)) {
      const path = prefix ? prefix + "." + key : key;
      if (typeof original !== "string") {
        apply(original, path);
        continue;
      }
      const value = values[path];
      if (typeof value !== "string" || !value.trim()) continue;
      if (
        (prefix === "images" ||
          prefix === "links" ||
          (prefix.startsWith("tech.") &&
            (key === "image" || key === "href"))) &&
        value !== original &&
        !/^https:\/\/[^/\\\s]/i.test(value)
      )
        continue;
      Object.assign(group, { [key]: value });
    }
  }
  apply(result);
  for (const key of Object.keys(values).sort().reverse()) {
    const match = /^extra\.(blog|faq)\.(\d{13})$/.exec(key);
    if (!match) continue;
    const [title, body, image] = JSON.parse(values[key]) as string[];
    if (match[1] === "faq") result.discovery.questions.push([title, body]);
    else
      result.posts.push({
        slug: "post-" + match[2],
        title,
        body,
        image: image || result.images["/gallery-background.webp"],
      });
  }
  return result;
});

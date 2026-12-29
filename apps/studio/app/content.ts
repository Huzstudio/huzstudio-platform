import { cache } from "react";
import { notFound } from "next/navigation";
import { defaults } from "./defaults";
import type { Lang } from "./copy";

export const content = cache(async (lang: Lang) => {
  if (!["tr", "en", "ru"].includes(lang)) notFound();
  const result = {
    ...structuredClone(defaults(lang)),
    posts: [] as { slug: string; title: string; body: string; image: string }[],
  };
  const origin = process.env.STUDIO_CONTENT_ORIGIN;
  if (!origin) return result;
  const response = await fetch(
    new URL("/admin/v1/studio/published/" + lang, origin),
    {
      cache: "no-store",
      redirect: "error",
      signal: AbortSignal.timeout(4000),
    },
  );
  if (!response.ok) throw Error("Studio content unavailable");
  const values: Record<string, string> = await response.json();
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

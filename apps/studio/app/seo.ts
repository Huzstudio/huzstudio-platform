import type { Lang } from "./copy";

export const origin = "https://huzstudio.com";
export const languages: Lang[] = ["en", "tr", "ru"];
export const sections = [
  "developers", "resources", "company", "contact", "updates", "faq",
];

export function alternates(lang: string, path = "", translated = true) {
  const canonical = origin + "/" + lang + path;
  // Extra articles are published independently per language.
  if (!translated) return { canonical };
  return {
    canonical,
    languages: {
      ...Object.fromEntries(languages.map((code) => [code, origin + "/" + code + path])),
      "x-default": origin + "/en" + path,
    },
  };
}

export function structuredData(name: string, logo: string, github: string) {
  const identity = { name, alternateName: ["Huz", "Huz Studio"], url: origin + "/" };
  const publisher = { "@id": origin + "/#organization" };
  return JSON.stringify({
    "@context": "https://schema.org",
    "@graph": [
      {
        "@type": "Organization",
        ...publisher,
        ...identity,
        logo: logo.startsWith("/") ? origin + logo : logo,
        sameAs: [github],
      },
      {
        "@type": "WebSite",
        "@id": origin + "/#website",
        ...identity,
        publisher,
        inLanguage: languages,
      },
    ],
  }).replace(/</g, "\\u003c");
}

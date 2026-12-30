import type { MetadataRoute } from "next";
import { content } from "./content";
import { slugs } from "./notes";
import { products } from "./products";
import { alternates, languages, sections } from "./seo";

export const dynamic = "force-dynamic";

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const paths = [
    "",
    ...sections.map((section) => "/" + section),
    "/products",
    ...products.map(([name]) => "/products/" + name),
    "/blog",
    ...slugs.map((slug) => "/blog/" + slug),
  ];
  const entries = await Promise.all(
    languages.map(async (lang) => {
      const { posts } = await content(lang);
      return [
        ...paths.map((path) => ({ url: alternates(lang, path).canonical })),
        ...posts.map(({ slug }) => ({
          url: alternates(lang, "/blog/" + slug, false).canonical,
        })),
      ];
    }),
  );
  return entries.flat();
}

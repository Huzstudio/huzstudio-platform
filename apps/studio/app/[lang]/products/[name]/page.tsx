import { alternates } from "../../../seo";
import { content } from "../../../content";
import { notFound } from "next/navigation";
import { type Lang } from "../../../copy";
import { products } from "../../../products";
import { Product } from "../../../sections";
import { slugs } from "../../../notes";
export function generateStaticParams() {
  return products.map(([name]) => ({ name }));
}
export async function generateMetadata({
  params,
}: PageProps<"/[lang]/products/[name]">) {
  const { lang, name } = await params,
    i = products.findIndex((p) => p[0] === name);
  if (i < 0) notFound();
  return {
    alternates: alternates(lang, "/products/" + name),
    title:
      (await content(lang as Lang)).site.names[name] +
      " — " +
      (await content(lang as Lang)).site.brand,
    description: (await content(lang as Lang)).copy.stories[i]?.[1],
  };
}
export default async function Page({
  params,
}: PageProps<"/[lang]/products/[name]">) {
  const p = await params,
    lang = p.lang as Lang,
    { copy: c, notes } = await content(lang),
    i = products.findIndex(([name]) => name === p.name);
  if (i < 0 || !c) notFound();
  const s = c.stories[i];
  return (
    <main className="wrap detail">
      <a href={"/" + lang + "/products#" + p.name}>← {c.heading}</a>
      <Product lang={lang} i={i} full />
      <div className="capabilities">
        {[2, 4, 6].map((j) => (
          <div key={j}>
            <h3>{s[j]}</h3>
            <p>{s[j + 1]}</p>
          </div>
        ))}
      </div>
      {slugs[i] && (
        <a className="related" href={"/" + lang + "/blog/" + slugs[i]}>
          Blog · {notes[i][0]} →
        </a>
      )}
    </main>
  );
}

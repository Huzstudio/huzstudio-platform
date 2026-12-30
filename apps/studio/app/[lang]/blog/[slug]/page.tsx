import { alternates } from "../../../seo";
import { content } from "../../../content";
import { notFound } from "next/navigation";
import { slugs } from "../../../notes";
import { type Lang } from "../../../copy";
import { products } from "../../../products";
export function generateStaticParams() {
  return slugs.map((slug) => ({ slug }));
}
export async function generateMetadata({
  params,
}: PageProps<"/[lang]/blog/[slug]">) {
  const { lang, slug } = await params,
    { notes, site, posts } = await content(lang as Lang),
    n = notes[slugs.indexOf(slug)];
  const post = posts.find((x) => x.slug === slug);
  if (post)
    return {
      alternates: alternates(lang, "/blog/" + slug, false),
      title: post.title + " — " + site.brand,
      description: post.body.slice(0, 160),
    };
  if (!n) notFound();
  return {
    alternates: alternates(lang, "/blog/" + slug),
    title: n[0] + " — " + site.brand,
    description: n[1],
  };
}
export default async function Page({
  params,
}: PageProps<"/[lang]/blog/[slug]">) {
  const p = await params,
    lang = p.lang as Lang,
    i = slugs.indexOf(p.slug);
  const { notes, posts, copy: c1, site } = await content(lang);
  const post = posts.find((x) => x.slug === p.slug);
  if (post)
    return (
      <main className="wrap reading">
        <a href={"/" + lang + "/blog"}>← {c1.all}</a>
        <article>
          <h1>{post.title}</h1>
          <img
            style={{ width: "100%", borderRadius: 20, marginBlock: 24 }}
            src={post.image}
            alt=""
          />
          <p style={{ whiteSpace: "pre-line" }}>{post.body}</p>
        </article>
      </main>
    );
  if (i < 0) notFound();
  const [title, intro, a, b, c, d] = notes[i],
    name = products[i][0];
  return (
    <main className="wrap reading">
      <a href={"/" + lang + "/blog"}>← {c1.all}</a>
      <article>
        <h1>{title}</h1>
        <p>{intro}</p>
        <div className={"noteArt note" + i} aria-hidden="true">
          {i === 0 ? (
            <>
              {["₺1.250", "− ₺350", "₺900"].map((value, j) => (
                <div key={value}>
                  <small>{c1.sample[[2, 3, 4][j]]}</small>
                  <strong>{value}</strong>
                </div>
              ))}
            </>
          ) : i === 1 ? (
            <>
              <code>/orders/143</code>
              <code>/orders/284</code>
              <code>/orders/{"{id}"}</code>
            </>
          ) : (
            ["#1164FF", "#4386FF", "#7FABFF", "#BBD4FF", "#E8F1FF"].map(
              (color) => (
                <div key={color} style={{ background: color }}>
                  {color}
                </div>
              ),
            )
          )}
        </div>
        <h2>{a}</h2>
        <p>{b}</p>
        <h2>{c}</h2>
        <p>{d}</p>
      </article>
      <a className="action" href={"/" + lang + "/products/" + name}>
        {site.names[name]} →
      </a>
    </main>
  );
}

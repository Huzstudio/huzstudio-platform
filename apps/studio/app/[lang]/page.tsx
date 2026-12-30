import { alternates, structuredData } from "../seo";
import { content } from "../content";
import { notFound } from "next/navigation";
import { Hero } from "../home";
import { type Lang } from "../copy";
import { slugs } from "../notes";
import { Gallery } from "../discover";

export async function generateMetadata({ params }: PageProps<"/[lang]">) {
  return { alternates: alternates((await params).lang) };
}

export default async function Page({ params }: PageProps<"/[lang]">) {
  const lang = (await params).lang as Lang,
    {
      copy: c,
      notes,
      posts,
      tech,
      discovery: t,
      images,
      site,
      links,
    } = await content(lang);
  if (!c) notFound();
  const root = "/" + lang;
  const updates = [
    {
      tag: c.update,
      title: c.dineUpdate,
      href: root + "/products/dine",
      image: site.names.dine,
    },
    ...[1, 0].map((i) => ({
      tag: c.engineering,
      title: notes[i][0],
      href: root + "/blog/" + slugs[i],
      image: [site.names.payhuz, site.names.netmetric][i],
    })),
  ];
  const docs = links.suna,
    github = links.github;
  const guides = [links.quick, links.nuget, github];
  const slides = Object.values(tech).map(({ image, label, title, href }) => ({
    art: <img alt="" draggable={false} src={image} />,
    label,
    title,
    href,
    link: c.more,
  }));
  return (
    <main>
      <Hero c={c} lang={lang} />
      <Gallery slides={slides} heading={t.title} controls={t.controls} />
      <div className="paper">
        <section className="wrap journal" id="updates">
          <div className="sectionTitle">
            <h2>{c.latest}</h2>
            <a href={root + "/blog"}>{c.all} →</a>
          </div>
          <div className="posts">
            {posts.slice(0, 3).map(({ title, slug, image }) => (
              <a key={slug} href={root + "/blog/" + slug}>
                <div className="photo">
                  <img loading="lazy" alt="" src={image} />
                </div>
                <small>
                  {c.blog} · {site.brand}
                </small>
                <h3>{title}</h3>
                <span>{c.read} →</span>
              </a>
            ))}
            {updates
              .slice(0, Math.max(0, 3 - posts.length))
              .map(({ tag, title, href, image }, i) => (
                <a key={href} href={href}>
                  <div className="photo">
                    <img
                      loading="lazy"
                      alt=""
                      src={
                        images[
                          [
                            "/qr-table.webp",
                            "/cohort-retention.webp",
                            "/partial-refunds.webp",
                          ][i]
                        ]
                      }
                    />
                  </div>
                  <small>
                    {tag} · {image}
                  </small>
                  <h3>{title}</h3>
                  <span>{i === 0 ? c.preview : c.read} →</span>
                </a>
              ))}
          </div>
        </section>
        <section className="wrap tools" id="developers">
          <h2>{t.resources}</h2>
          <div>
            {guides.map((href, i) => (
              <a key={href} href={href}>
                <div className="toolArt" aria-hidden="true">
                  {i === 0 ? (
                    <>
                      <img alt="" src={images["/suna.svg"]} />
                      <code>&lt;Button /&gt;</code>
                    </>
                  ) : i === 1 ? (
                    <>
                      <img alt="" src={images["/netmetric.png"]} />
                      <div>
                        {[
                          9, 16, 12, 28, 17, 32, 48, 30, 37, 51, 62, 48, 66,
                        ].map((height, k) => (
                          <i key={k} style={{ height }} />
                        ))}
                      </div>
                    </>
                  ) : (
                    <>
                      <code>main</code>
                      <svg
                        width="90"
                        height="68"
                        viewBox="0 0 90 68"
                        fill="white"
                        stroke="currentColor"
                        strokeWidth="2"
                      >
                        <path
                          d="M0 34H90M18 34C40 34 28 9 48 9H80M39 34C61 34 49 59 69 59H90"
                          fill="none"
                        />
                        <circle cx="18" cy="34" r="5" />
                        <circle cx="75" cy="9" r="5" />
                        <circle cx="76" cy="59" r="5" />
                      </svg>
                    </>
                  )}
                </div>
                <h3>{t.guides[i]}</h3>
                <p>{t.descriptions[i]}</p>
                <b>{[site.labels[0], site.labels[5], site.labels[2]][i]} ↗</b>
              </a>
            ))}
          </div>
        </section>
      </div>
      <section className="wrap questions" id="faq">
        <h2>{t.faq}</h2>
        <div>
          {t.questions.map(([q, a], i) => (
            <details name="faq" key={i}>
              <summary>{q}</summary>
              <p>
                {a} {i === 2 && <a href={docs}>{c.more} ↗</a>}
                {i === 3 && <a href={github}>{site.labels[2]} ↗</a>}
              </p>
            </details>
          ))}
        </div>
      </section>
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{
          __html: structuredData(site.brand, images["/huzstudio.png"], links.github),
        }}
      />
    </main>
  );
}

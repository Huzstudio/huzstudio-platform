import { alternates, sections } from "../../seo";
import { content } from "../../content";
import { notFound } from "next/navigation";
import { copy, type Lang } from "../../copy";
import { slugs } from "../../notes";
import { products } from "../../products";
import { CopyButton, Directory, Install, Letter } from "../../page-controls";

export function generateStaticParams() {
  return sections.map((section) => ({ section }));
}
export const dynamicParams = false;
async function title(lang: Lang, section: string) {
  const { copy: c, discovery } = await content(lang);
  return [c.nav[1], c.resources, c.nav[2], c.nav[3], c.latest, discovery.faq][
    sections.indexOf(section)
  ];
}
type Props = PageProps<"/[lang]/[section]">;
export async function generateMetadata({ params }: Props) {
  const { lang, section } = await params;
  if (!Object.hasOwn(copy, lang) || !sections.includes(section)) notFound();
  const { pages, copy: c, discovery, site } = await content(lang as Lang);
  const descriptions: Record<string, string> = {
    developers: [pages.dev, c.opensource, c.source].join(" · "),
    resources: pages.library,
    company: pages.company + " — " + pages.work,
    contact: pages.topics.join(" · "),
    updates: c.latest + " — " + c.dineUpdate,
    faq: discovery.faq + " — " + pages.faqGroups.join(", "),
  };
  return {
    alternates: alternates(lang, "/" + section),
    description: descriptions[section],
    title:
      (await title(lang as Lang, section)) +
      " — " +
      site.brand,
  };
}
export default async function Page({ params }: Props) {
  const route = await params,
    lang = route.lang as Lang,
    section = route.section,
    root = "/" + lang;
  if (!Object.hasOwn(copy, lang) || !sections.includes(section)) notFound();
  const {
    copy: c,
    pages: t,
    discovery: d,
    site,
    images,
    links,
    notes,
    posts,
  } = await content(lang);
  const heading = await title(lang, section);
  const docs = links.suna,
    git = links.github;
  const articles = notes.map(([title], i) => ({
    title,
    href: root + "/blog/" + slugs[i],
    name: site.names[products[i][0]],
    image:
      images[
        [
          "/partial-refunds.webp",
          "/cohort-retention.webp",
          "/gallery-background.webp",
        ][i]
      ],
    group: i === 2 ? 1 : 2,
  }));
  const custom = posts.map(({ title, image, slug }) => ({
    title,
    image,
    href: root + "/blog/" + slug,
    name: site.brand,
    group: 2,
  }));
  const menu = {
    title: c.dineUpdate,
    href: root + "/products/dine",
    name: site.labels[3],
    group: 1,
    image: images["/qr-table.webp"],
  };
  switch (section) {
    case "developers":
      return (
        <main className="sub wrap">
          <div className="devIntro">
            <div>
              <small>{heading}</small>
              <h1>{t.dev}</h1>
              <p>{c.stories[2][1]}</p>
              <p>{c.stories[1][1]}</p>
            </div>
            <Install lang={lang} descriptions={d.descriptions} more={c.more} />
          </div>
          <div className="devLinks flow">
            {[links.quick, links.netmetric, git].map((href, i) => (
              <a href={href} key={href}>
                <small>
                  0{i + 1} /{" "}
                  {[site.labels[7], site.labels[8], site.labels[2]][i]}
                </small>
                <h3>{[d.guides[0], c.stories[1][2], d.guides[2]][i]} ↗</h3>
              </a>
            ))}
          </div>
        </main>
      );
    case "resources":
      return (
        <main className="sub wrap library">
          <h1>{heading}</h1>
          <p>{t.library}</p>
          <Directory
            filters={[t.all, c.design, c.engineering, t.guides]}
            items={[
              ...custom,
              articles[2],
              articles[1],
              menu,
              articles[0],
              {
                title: d.guides[0],
                href: links.quick,
                group: 3,
                name: site.labels[0],
                image: images["/developers.webp"],
              },
              {
                title: d.guides[1],
                href: links.nuget,
                group: 3,
                name: site.labels[4],
                image: images["/reporting.webp"],
              },
            ]}
          />
        </main>
      );
    case "company":
      return (
        <main className="sub wrap companyPage">
          <small>
            {site.brand} / {heading}
          </small>
          <div className="statement">
            <h1>{t.company}</h1>
            <p>{c.intro}</p>
          </div>
          <div className="workPhoto">
            <img src={images["/developers.webp"]} alt="" />
            <img src={images["/payments.webp"]} alt="" />
          </div>
          <h2>{t.work}</h2>
          <div className="flow process">
            {t.steps.map(([name, text], i) => (
              <div key={name}>
                <small>0{i + 1}</small>
                <h3>{name}</h3>
                <p>{text}</p>
              </div>
            ))}
          </div>
        </main>
      );
    case "contact":
      return (
        <main className="sub wrap writeUs">
          <div>
            <small>{heading}</small>
            <h1>{d.contact}</h1>
            <p>{d.message}</p>
            <a href={"mailto:" + site.email}>{site.email}</a>
            <CopyButton lang={lang} value={site.email} />
          </div>
          <Letter lang={lang} />
        </main>
      );
    case "updates":
      return (
        <main className="sub wrap feed">
          <h1>{heading}</h1>
          <div className="flow">
            {[...custom, menu, articles[1], articles[0], articles[2]].map(
              (x) => (
                <a key={x.href} href={x.href}>
                  <small>
                    {x.name} /{" "}
                    {x === menu
                      ? c.update
                      : x === articles[2]
                        ? c.design
                        : c.engineering}
                  </small>
                  <h2>{x.title}</h2>
                  <img
                    className={x === menu ? "menuUpdate" : undefined}
                    src={x.image}
                    alt=""
                  />
                  <b>{x === menu ? c.preview : c.read} →</b>
                </a>
              ),
            )}
          </div>
        </main>
      );
    case "faq":
      return (
        <main className="sub wrap help">
          <h1>{heading}</h1>
          {t.faqGroups.map((group, i) => (
            <section key={group} className="questions">
              <h3>{group}</h3>
              <div>
                {d.questions
                  .slice(i ? 2 : 0, i ? undefined : 2)
                  .map(([q, a], j) => (
                    <details name="faq" key={j}>
                      <summary>{q}</summary>
                      <p>
                        {a}{" "}
                        {(!i || j < 3) && (
                          <a
                            href={
                              i
                                ? [docs, git, root + "/products/payhuz"][j]
                                : root + "/contact"
                            }
                          >
                            {i ? c.more : c.talk} ↗
                          </a>
                        )}
                      </p>
                    </details>
                  ))}
              </div>
            </section>
          ))}
        </main>
      );
  }
}

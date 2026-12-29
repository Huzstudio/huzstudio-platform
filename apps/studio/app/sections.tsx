import { content } from "./content";
import { Orbit } from "./motion";
import { type Lang } from "./copy";
import { Demo } from "./demo";
import { products, logo } from "./products";
import { slugs } from "./notes";

export async function Product({
  lang,
  i,
  full = false,
}: {
  lang: Lang;
  i: number;
  full?: boolean;
}) {
  const { copy: c, site, images, links } = await content(lang);
  const s = c.stories[i],
    [name] = products[i],
    url = links[name as keyof typeof links];
  const Title = full ? "h1" : "h2";
  return (
    <section id={name} className="product">
      <div className="description">
        <div className="word">
          <img width="36" src={images[logo(name)]} alt="" />
          {site.names[name]}
        </div>
        <Title>{s[0]}</Title>
        <p>{s[1]}</p>
        {!full && (
          <ul>
            {[2, 4, 6].map((j) => (
              <li key={j}>{s[j]}</li>
            ))}
          </ul>
        )}
        <a
          className="action"
          href={full ? url : "/" + lang + "/products/" + name}
        >
          {full ? (i === 1 ? c.source : c.visit) + " ↗" : c.learn + " →"}
        </a>
      </div>
      <Demo
        index={i}
        lang={lang}
        t={c.sample}
        color={c.color}
        template={c.template}
      />
    </section>
  );
}

export async function Journal({
  lang,
  full = false,
}: {
  lang: Lang;
  full?: boolean;
}) {
  const { copy: c, site, images, posts, notes } = await content(lang);
  const Title = full ? "h1" : "h2";
  return (
    <section className="wrap journal">
      <div className="sectionTitle">
        <Title>{c.blog}</Title>
        {!full && <a href={"/" + lang + "/blog"}>{c.all} →</a>}
      </div>
      <div className="posts">
        {posts.map(({ title, body, slug, image }) => (
          <a key={slug} href={"/" + lang + "/blog/" + slug}>
            <div className="photo">
              <img loading="lazy" src={image} alt="" />
            </div>
            <small>{site.brand}</small>
            <h3>{title}</h3>
            <p>{body.length > 145 ? body.slice(0, 145) + "…" : body}</p>
            <span>{c.read} →</span>
          </a>
        ))}
        {notes.map(([title, text], i) => (
          <a key={slugs[i]} href={"/" + lang + "/blog/" + slugs[i]}>
            <div
              className={"cover cover" + i}
              style={
                i === 2
                  ? {
                      backgroundImage:
                        "url(" +
                        JSON.stringify(images["/gallery-background.webp"]) +
                        ")",
                    }
                  : undefined
              }
            >
              <img src={images[logo(products[i][0])]} alt="" />
            </div>
            <small>{site.names[products[i][0]]}</small>
            <h3>{title}</h3>
            {full && <p>{text}</p>}
            <span>{c.read} →</span>
          </a>
        ))}
      </div>
    </section>
  );
}

export async function Footer({ lang }: { lang: Lang }) {
  const { copy: c, site, images, links } = await content(lang);
  const root = "/" + lang;
  return (
    <>
      <Contact lang={lang} />
      <footer className="wrap">
        <div>
          <a className="brand" href={root}>
            <img src={images["/huzstudio.png"]} width="28" alt="" />
            {site.brand}
          </a>
          <a href={"mailto:" + site.email}>{site.email} ↗</a>
          <small>
            © {new Date().getFullYear()} {site.brand}
          </small>
        </div>
        <div>
          <b>
            <a href={root + "/products"}>{c.heading}</a>
          </b>
          {products.map(([name]) => (
            <a key={name} href={root + "/products/" + name}>
              {site.names[name]}
            </a>
          ))}
        </div>
        <div>
          <b>
            <a href={root + "/company"}>{c.nav[2]}</a>
          </b>
          <a href={root + "/updates"}>{c.latest}</a>
          <a href={links.github}>{c.opensource} ↗</a>
          <a href={root + "/contact"}>{c.nav[3]}</a>
        </div>
        <div>
          <b>
            <a href={root + "/resources"}>{c.resources}</a>
          </b>
          <a href={root + "/blog"}>{c.blog}</a>
          <a href={root + "/blog/metric-tags"}>{c.engineering}</a>
          <a href={root + "/blog/design-tokens"}>{c.design}</a>
        </div>
        <div>
          <b>
            <a href={root + "/developers"}>{c.nav[1]}</a>
          </b>
          <a href={links.github}>{site.labels[2]} ↗</a>
          <a href={links.suna}>{site.labels[0]} ↗</a>
          <a href={links.nuget}>{site.labels[5]} ↗</a>
        </div>
      </footer>
    </>
  );
}

async function Contact({ lang }: { lang: Lang }) {
  const { discovery: t, site } = await content(lang);
  return (
    <section id="contact" className="reach">
      <div className="wrap">
        <Orbit />
        <div>
          <h2>{t.contact}</h2>
          <p>{t.message}</p>
          <a className="action" href={"mailto:" + site.email}>
            {site.email} ↗
          </a>
        </div>
      </div>
    </section>
  );
}

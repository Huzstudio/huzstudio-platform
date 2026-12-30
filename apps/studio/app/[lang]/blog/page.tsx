import { alternates } from "../../seo";
import { content } from "../../content";
import { Journal } from "../../sections";
import { copy, type Lang } from "../../copy";
export async function generateMetadata({ params }: PageProps<"/[lang]/blog">) {
  const lang = (await params).lang as Lang;
  const { copy, site, notes, posts } = await content(lang);
  return {
    title: copy.blog + " — " + site.brand,
    description: [...posts.map((post) => post.title), ...notes.map(([title]) => title)]
      .join(" · ").slice(0, 160),
    alternates: alternates(lang, "/blog"),
  };
}
export default async function Page({ params }: PageProps<"/[lang]/blog">) {
  const lang = (await params).lang as Lang;
  return copy[lang] ? (
    <main>
      <Journal lang={lang} full />
    </main>
  ) : null;
}

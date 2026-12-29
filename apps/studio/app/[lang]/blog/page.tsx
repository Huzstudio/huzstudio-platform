import { content } from "../../content";
import { Journal } from "../../sections";
import { copy, type Lang } from "../../copy";
export async function generateMetadata({ params }: PageProps<"/[lang]/blog">) {
  const { copy, site } = await content((await params).lang as Lang);
  return { title: copy.blog + " — " + site.brand };
}
export default async function Page({ params }: PageProps<"/[lang]/blog">) {
  const lang = (await params).lang as Lang;
  return copy[lang] ? (
    <main>
      <Journal lang={lang} full />
    </main>
  ) : null;
}

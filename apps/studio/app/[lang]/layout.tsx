import { languages } from "../seo";
import { Motion } from "../motion";
import { notFound } from "next/navigation";
import "../style.css";
import "../site.css";
import "../discover.css";
import "../previews.css";
import "../pages.css";
import { Header } from "../home";
import { Footer } from "../sections";
import { content } from "../content";
import { ContentProvider } from "../content-context";
import { type Lang } from "../copy";

export async function generateMetadata({ params }: LayoutProps<"/[lang]">) {
  const { site, images, copy } = await content((await params).lang as Lang);
  return {
    title: site.title,
    description: copy.intro,
    icons: { icon: images["/huzstudio.png"] },
  };
}
export const dynamic = "force-dynamic";
export function generateStaticParams() {
  return languages.map((lang) => ({ lang }));
}
export default async function Layout({
  children,
  params,
}: LayoutProps<"/[lang]">) {
  const { lang } = await params;
  if (!languages.includes(lang as Lang)) notFound();
  const { copy, site, images, links, pages, discovery, menu } = await content(
    lang as Lang,
  );
  return (
    <html lang={lang} data-theme="light">
      <body id="top">
        <ContentProvider
          value={{ site, images, links, pages, discovery, menu }}
        >
          <Motion />
          <Header lang={lang} c={copy} />
          {children}
          <Footer lang={lang as Lang} />
        </ContentProvider>
      </body>
    </html>
  );
}

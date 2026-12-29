import { content } from "../../content";
import { copy, type Lang } from "../../copy";
import { products } from "../../products";
import { Product } from "../../sections";
import { notFound } from "next/navigation";

export async function generateMetadata({
  params,
}: PageProps<"/[lang]/products">) {
  const lang = (await params).lang as Lang;
  return { title: (await content(lang)).copy.collection };
}
export default async function Products({
  params,
}: PageProps<"/[lang]/products">) {
  const lang = (await params).lang as Lang;
  if (!copy[lang]) notFound();
  return (
    <main className="wrap portfolio">
      <h1>{(await content(lang)).copy.heading}</h1>
      {products.map(([name], i) => (
        <Product key={name} lang={lang} i={i} />
      ))}
    </main>
  );
}

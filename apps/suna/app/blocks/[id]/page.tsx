import { readFile } from "node:fs/promises";
import { notFound } from "next/navigation";
import "@huzstudio/suna-charts/styles.css";
import { Article } from "../../article";
import Link from "next/link";
import { Snippet } from "../../snippet";
import { blocks } from "../catalog";
import { Preview, SourceTabs } from "../preview";
import { blockSetup } from "../../../.suna-source/packages/suna-blocks/gallery/setup";

type Props = { params: Promise<{ id: string }> };
export function generateStaticParams() {
  return blocks.map(({ id }) => ({ id }));
}
export async function generateMetadata({ params }: Props) {
  const { id } = await params;
  return { title: blocks.find((block) => block.id === id)?.title };
}
export default async function BlockPage({ params }: Props) {
  const { id } = await params;
  const index = blocks.findIndex((block) => block.id === id);
  if (index < 0) notFound();
  const block = blocks[index];
  const directory = ".suna-source/packages/suna-blocks/blocks/";
  const [{ default: Block }, source, css] = await Promise.all([
    import(`../../../.suna-source/packages/suna-blocks/blocks/${id}.tsx`),
    readFile(directory + id + ".tsx", "utf8"),
    readFile(directory + "blocks.css", "utf8"),
  ]);
  const { install, styles } = blockSetup(source);
  return (
    <Article
      fullWidth
      group="Blocks"
      parentHref="/blocks"
      title={block.title}
      summary={block.summary}
      sections={[
        [
          "Preview",
          <Preview key={id}>
            <Block />
          </Preview>,
        ],
        [
          "Code",
          <SourceTabs
            key={id}
            react={<Snippet code={source} />}
            css={<Snippet code={css} language="css" />}
            setup={
              <>
                <p>With the <Link href="/installation/#suna-cli">Suna CLI</Link> installed, add this block to your project.</p>
                <Snippet code={`npx --no-install suna add block:${id}`} language="shellscript" />
                <p>
                  For manual setup, install these packages in a React 19.3.1 or later project.
                </p>
                <Snippet code={install} language="shellscript" />
                <p>Import the global styles in your application entry file.</p>
                <Snippet code={styles} />
                <p>
                  Save the React and CSS tabs as <code>{id}.tsx</code> and{" "}
                  <code>blocks.css</code> in the same folder. Import the default
                  component from <code>./{id}</code>.
                </p>
              </>
            }
          />,
        ],
      ]}
      next={blocks[index + 1]}
    />
  );
}

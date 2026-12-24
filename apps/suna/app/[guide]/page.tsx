import { notFound } from "next/navigation";
import { Article } from "../article";
import { guides } from "../navigation";
import { Snippet } from "../snippet";
import { Button, Field, Input } from "@huzstudio/suna-ui";
import Link from "next/link";

export function generateStaticParams() {
  return guides.slice(1).map((g) => ({ guide: g.href.slice(1) }));
}
type Props = { params: Promise<{ guide: string }> };
export async function generateMetadata({ params }: Props) {
  const { guide } = await params;
  return { title: guides.find((g) => g.href === "/" + guide)?.title };
}
export default async function Guide({ params }: Props) {
  const { guide } = await params;
  if (guide === "installation")
    return (
      <Article
        group="Getting Started"
        title="Installation"
        summary="Install the Suna workspace and run the documentation locally."
        sections={[
          [
            "Workspace",
            <>
              <p>
                Use Node.js 24.24.0 and pnpm 10.34.10 in the Suna repository. Python 3.12 or newer
                is used to generate icons.
              </p>
              <Snippet language="shellscript" code="pnpm install --frozen-lockfile" />
            </>,
          ],
          [
            "Build packages",
            <>
              <p>Build the Suna workspace packages before using their exports locally.</p>
              <Snippet language="shellscript" code="pnpm build" />
            </>,
          ],
          [
            "Global styles",
            <>
              <p>
                Import styles once in the root layout. Load token values first, then the theme,
                followed by component styles.
              </p>
              <Snippet
                code={
                  'import "@huzstudio/suna-tokens/tokens.css";\nimport "@huzstudio/suna-themes/theme.css";\nimport "@huzstudio/suna-ui/styles.css";'
                }
              />
            </>,
          ],
          [
            "Fonts and theme provider",
            <>
              <p>To use the optional self-hosted fonts, load them from your global CSS.</p>
              <Snippet language="css" code={'@import "@huzstudio/suna-themes/css/fonts";'} />
              <p>
                Wrap the application in a theme provider so overlays such as Combobox can inherit
                the active theme when rendered in a portal.
              </p>
              <Snippet
                code={
                  '"use client";\nimport type { ReactNode } from "react";\nimport { ThemeProvider } from "@huzstudio/suna-themes/react";\n\nexport function Providers({ children }: { children: ReactNode }) {\n  return <ThemeProvider defaultTheme="dark">{children}</ThemeProvider>;\n}'
                }
              />
            </>,
          ],
        ]}
        next={guides[2]}
      />
    );
  if (guide === "quick-start")
    return (
      <Article
        group="Getting Started"
        title="Quick Start"
        summary="Compose a labeled field and an action using the shared component styles."
        sections={[
          [
            "Preview",
            <div className="preview">
              <form action="#preview">
                <Field label="Name">
                  <Input required placeholder="Alex" />
                </Field>
                <Button type="submit">Continue</Button>
              </form>
            </div>,
          ],
          [
            "Usage",
            <Snippet
              code={
                'import { Button, Field, Input } from "@huzstudio/suna-ui";\n\nexport function NameForm() {\n  return (\n    <form action="#preview">\n      <Field label="Name">\n        <Input required placeholder="Alex" />\n      </Field>\n      <Button type="submit">Continue</Button>\n    </form>\n  );\n}'
              }
            />,
          ],
          [
            "Keyboard access",
            <p>
              Press Tab to focus the input. Leave it empty and submit to try native validation. This
              demo stays on the page and sends no form values.
            </p>,
          ],
        ]}
        next={guides[3]}
      />
    );
  if (guide !== "architecture") notFound();
  return (
    <Article
      group="Getting Started"
      title="Architecture"
      summary="Four workspace packages connect shared design decisions to product interfaces."
      sections={[
        [
          "Tokens and themes",
          <p>
            <code>@huzstudio/suna-tokens</code> defines the scales.{" "}
            <code>@huzstudio/suna-themes</code> maps them to roles such as text, surface, and
            border. Set <code>data-theme="dark"</code> or <code>data-theme="light"</code> on the
            document root.
          </p>,
        ],
        [
          "Icons and components",
          <p>
            <code>@huzstudio/suna-icons</code> supplies React icons. <code>@huzstudio/suna-ui</code>{" "}
            exposes the <Link href="/components">component catalog</Link> and TypeScript types. Keep
            interactive handlers inside a client component.
          </p>,
        ],
        [
          "Granular imports",
          <>
            <p>
              For a single component, import its module and matching CSS in place of the aggregate
              UI styles. Retain the shared token and theme imports.
            </p>
            <Snippet
              code={
                'import { Dialog } from "@huzstudio/suna-ui/dialog";\nimport "@huzstudio/suna-ui/dialog.css";'
              }
            />
          </>,
        ],
      ]}
      next={{ title: "Foundations", href: "/foundations" }}
    />
  );
}

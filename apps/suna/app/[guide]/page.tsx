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
  if (guide === "localization")
    return (
      <Article group="Getting Started" title="Localization"
        summary="Choose English or Turkish interface text for a page or a single section."
        sections={[
          ["Set the language", <>
            <p>Set the HTML language for assistive technology. Wrap your controls in <code>SunaLocaleProvider</code> to translate built-in messages. Without a provider the default is English.</p>
            <Snippet code={`import { SunaLocaleProvider, PasswordInput, PaymentStatus, DatePicker } from "@huzstudio/suna-ui";

export function PaymentForm() {
  return (
    <SunaLocaleProvider locale="tr-TR">
      <section lang="tr">
        <PasswordInput aria-label="Şifre" />
        <DatePicker locale="tr-TR" />
        <PaymentStatus status="Captured" />
      </section>
    </SunaLocaleProvider>
  );
}`} />
          </>],
          ["Labels and announcements", <p>Explicit labels override the nearest provider. Calendar navigation, date pickers, password visibility, command search, combobox results, table controls, dialog and drawer close buttons, copy feedback, code samples and financial status labels use the provider. Supply your own field labels, pagination labels and application text. Native file and time controls follow browser settings.</p>],
          ["Numbers and dates", <p>Pass a formatting locale directly to dates and amounts. For <Link href="/components/input#currencyinput">CurrencyInput</Link>, choose the parsing locale explicitly. Turkish uses a decimal comma. Pass ungrouped text to avoid ambiguous separators.</p>],
          ["Search and sorting", <p>Combobox and table filters respect dotted and dotless Turkish I. DataTable uses the provider language for comparisons unless you pass its own locale. Server filtering and sorting use your application’s rules.</p>],
        ]}
      />
    );
  if (guide === "installation")
    return (
      <Article
        group="Getting Started"
        title="Installation"
        summary="Install Suna from npm and set up the shared styles in your React application."
        sections={[
          [
            "Install packages",
            <>
              <p>
                Suna UI requires <code>react</code> and <code>react-dom</code> at version{" "}
                <code>^19.3.1</code>. From your application directory, install the component,
                theme, and token packages.
              </p>
              <Snippet
                language="shellscript"
                code="npm install @huzstudio/suna-ui @huzstudio/suna-themes @huzstudio/suna-tokens"
              />
              <p>
                For pnpm projects, use the same packages with <code>pnpm add</code>.
              </p>
              <Snippet
                language="shellscript"
                code="pnpm add @huzstudio/suna-ui @huzstudio/suna-themes @huzstudio/suna-tokens"
              />
            </>,
          ],
          [
            "Optional icons",
            <>
              <p>
                Install <a href="https://www.npmjs.com/package/@huzstudio/suna-icons">Suna Icons</a>{" "}
                if your application or a component example imports icons.
              </p>
              <Snippet language="shellscript" code="npm install @huzstudio/suna-icons" />
              <p>To install all five Suna packages, including icons and charts, in one command:</p>
              <Snippet
                language="shellscript"
                code="npm install @huzstudio/suna-ui @huzstudio/suna-themes @huzstudio/suna-tokens @huzstudio/suna-icons @huzstudio/suna-charts"
              />
            </>,
          ],
          [
            "Suna CLI",
            <>
              <p>
                Use Node.js 22.13+ and React 19.3.1 or later in the React 19 series. Run the following commands from your app directory. The dry run shows which files and dependencies will change.
              </p>
              <Snippet language="shellscript" code={"npm install -D @huzstudio/suna\nnpx --no-install suna init --theme system --color purple --dry-run\nnpx --no-install suna init --theme system --color purple\nnpx --no-install suna add button login dashboard"} />
              <p>Run <code>npx --no-install suna list</code> to explore the catalog. The CLI adds global imports for you. For manual installation, follow the steps below.</p>
            </>,
          ],
          [
            "Global styles",
            <>
              <p>
                Import styles once in your application entry point or root layout. Load token
                values first, then the theme, followed by component styles.
              </p>
              <Snippet
                code={
                  'import "@huzstudio/suna-tokens/tokens.css";\nimport "@huzstudio/suna-themes/theme.css";\nimport "@huzstudio/suna-ui/styles.css";\nimport "@huzstudio/suna-charts/styles.css";'
                }
              />
              <p>
                Set <code>data-theme="light"</code> or <code>data-theme="dark"</code> on{" "}
                <code>&lt;html&gt;</code> to select a fixed theme.
              </p>
            </>,
          ],
          [
            "Fonts and theme provider",
            <>
              <p>To use the optional self-hosted fonts, load them from your global CSS.</p>
              <Snippet language="css" code={'@import "@huzstudio/suna-themes/css/fonts";'} />
              <p>
                Render the provider around your application content to support theme preferences
                and carry scoped themes into overlays rendered in a portal.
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
            <>
              <p>
                Follow the <Link href="/installation">installation guide</Link> to install Suna and
                load its styles, then add this form to your application.
              </p>
              <Snippet
                code={
                  'import { Button, Field, Input } from "@huzstudio/suna-ui";\n\nexport function NameForm() {\n  return (\n    <form action="#preview">\n      <Field label="Name">\n        <Input required placeholder="Alex" />\n      </Field>\n      <Button type="submit">Continue</Button>\n    </form>\n  );\n}'
                }
              />
            </>,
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
      summary="Five npm packages connect shared design decisions to product interfaces."
      sections={[
        [
          "Tokens and themes",
          <p>
            <a href="https://www.npmjs.com/package/@huzstudio/suna-tokens">
              <code>@huzstudio/suna-tokens</code>
            </a>{" "}
            defines the scales.{" "}
            <a href="https://www.npmjs.com/package/@huzstudio/suna-themes">
              <code>@huzstudio/suna-themes</code>
            </a>{" "}
            maps them to roles such as text, surface, and border.
          </p>,
        ],
        [
          "Icons and components",
          <p>
            <a href="https://www.npmjs.com/package/@huzstudio/suna-icons">
              <code>@huzstudio/suna-icons</code>
            </a>{" "}
            supplies React icons.{" "}
            <a href="https://www.npmjs.com/package/@huzstudio/suna-ui">
              <code>@huzstudio/suna-ui</code>
            </a>{" "}
            exposes the <Link href="/components">component catalog</Link> and TypeScript types. In
            apps using React Server Components, define interactive handlers in client components.
          </p>,
        ],
        [
          "Charts",
          <p>Use <Link href="/charts">Suna Charts</Link> for SVG data visualization. Load its stylesheet after the token and theme styles. Charts can run independently of the UI and icon packages.</p>,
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

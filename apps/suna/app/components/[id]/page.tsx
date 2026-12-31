import { readFileSync } from "node:fs";
import { join } from "node:path";
import { notFound, redirect } from "next/navigation";
import type { ReactNode } from "react";
import { Article } from "../../article";
import Link from "next/link";
import { Snippet } from "../../snippet";
import catalog from "../../catalog.json";
import { componentsByPage, componentSectionLinks } from "../../navigation";
import {
  exampleCategories,
  isExampleCategory,
  type ExampleCategory,
} from "../../_examples/categories";
import { ExamplePreview } from "../../_examples/preview";

export const dynamicParams = false;
export function generateStaticParams() {
  return catalog.map(({ id }) => ({ id }));
}
type Props = { params: Promise<{ id: string }> };
export async function generateMetadata({ params }: Props) {
  const { id } = await params;
  const c = catalog.find((item) => item.id === id);
  return { title: c?.name, description: c?.summary };
}

// Read only the checked-in, type-checked examples while pre-rendering static pages.
function example(name: string, category: ExampleCategory, source: string) {
  const key = name + "Example";
  const fn = source.split("export function " + key + "()")[1]?.split("\n}")[0];
  if (!fn) return null;
  const imports = [...source.matchAll(/^import \{([^}]+)\} from "([^"]+)";/gm)]
    .map(([, specifiers, pkg]) => {
      const names = specifiers
        .split(",")
        .map((n) => n.trim())
        .filter((n) => n && new RegExp("\\b" + n + "\\b").test(fn));
      return names.length ? "import { " + names.join(", ") + ' } from "' + pkg + '";' : "";
    })
    .filter(Boolean);
  const defaultImports = [...source.matchAll(/^import (\w+) from "([^"]+)";/gm)]
    .filter(([, name]) => new RegExp("\\b" + name + "\\b").test(fn))
    .map(([statement]) => statement);
  const code = ['"use client";', ...defaultImports, ...imports, "", "export function " + key + "()" + fn + "\n}"].join(
    "\n",
  );
  return (
    <div className="sample">
      <div className="preview">
        <ExamplePreview category={category} name={name} />
      </div>
      <Snippet code={code} />
    </div>
  );
}
type ComponentDoc = (typeof catalog)[number];

function componentExample(component: ComponentDoc, name = component.name) {
  const { category } = component;
  if (!isExampleCategory(category)) return null;
  const source = readFileSync(
    join(process.cwd(), "app/_examples", exampleCategories[category] + ".tsx"),
    "utf8",
  );
  return example(name, category, source);
}

function propList(component: ComponentDoc) {
  if (!component.properties.length) return null;
  return (
    <ul className="prop-list" role="list">
      {component.properties.map((prop) => (
        <li key={prop.name}>
          <div className="prop-signature">
            <code className="prop-name">{prop.name}</code>
            <code className="prop-type">{prop.type}</code>
            {prop.required && <span className="prop-required">Required</span>}
          </div>
          {prop.description && <p className="prop-description">{prop.description}</p>}
        </li>
      ))}
    </ul>
  );
}

function importSnippet(component: ComponentDoc) {
  const { name, entry, css } = component;
  const styles = css ? `\nimport "@huzstudio/suna-ui/${css.replace(/^\.\//, "")}";` : "";
  return <Snippet code={`import { ${name} } from "@huzstudio/suna-ui/${entry.replace(/^\.\//, "")}";${styles}`} />;
}

export default async function ComponentPage({ params }: Props) {
  const { id } = await params;
  const sectionHref = componentSectionLinks.get(id);
  if (sectionHref) redirect(sectionHref);

  const i = catalog.findIndex((item) => item.id === id);
  if (i < 0) notFound();
  const c = catalog[i];
  const next = catalog.slice(i + 1).find((item) => !componentSectionLinks.has(item.id));
  const sections: [string, ReactNode][] = [];
  const preview = componentExample(c);
  const previewTitle =
    id === "button" || id === "badge" ? "Variants" : id === "checkbox" ? "With a label" : "Example";
  if (preview) sections.push([previewTitle, preview]);
  if (id === "button") {
    sections.push(
      ["Sizes", componentExample(c, "ButtonSizes")],
      ["States", componentExample(c, "ButtonStates")],
      ["Icons", componentExample(c, "ButtonIcons")],
    );
  }
  if (id === "checkbox") {
    sections.push(
      ["States", componentExample(c, "CheckboxStates")],
      ["Emphasized", componentExample(c, "CheckboxEmphasized")],
    );
  }
  if (id === "breadcrumb") {
    sections.push(
      ["Custom separator", componentExample(c, "BreadcrumbSeparator")],
      ["Collapsed", componentExample(c, "BreadcrumbCollapsed")],
      ["Dropdown", componentExample(c, "BreadcrumbDropdown")],
      ["Link component", componentExample(c, "BreadcrumbLink")],
    );
  }
  if (id === "pagination") {
    sections.push(
      ["Simple", componentExample(c, "PaginationNumbers")],
      ["Previous and next", componentExample(c, "PaginationControls")],
    );
  }
  if (id === "accordion") {
    sections.push(
      ["Multiple", componentExample(c, "AccordionMultiple")],
      ["Disabled", componentExample(c, "AccordionDisabled")],
      ["Borders", componentExample(c, "AccordionBorders")],
      ["Card", componentExample(c, "AccordionCard")],
    );
  }
  if (id === "tooltip") {
    sections.push(["Placement", componentExample(c, "TooltipPlacement")]);
  }
  if (id === "card") {
    sections.push(
      ["Compact", componentExample(c, "CardCompact")],
      ["Spacing", <><p>Set <code>--suna-card-spacing</code> to adjust the card inset.</p>{componentExample(c, "CardSpacing")}</>],
      ["Scrollable content", componentExample(c, "CardScrollable")],
      ["Image", componentExample(c, "CardImage")],
    );
  }
  if (id === "skeleton") {
    sections.push(
      ["Avatar", componentExample(c, "SkeletonAvatar")],
      ["Card", componentExample(c, "SkeletonCard")],
      ["Text", componentExample(c, "SkeletonText")],
      ["Form", componentExample(c, "SkeletonForm")],
      ["Table", componentExample(c, "SkeletonTable")],
    );
  }
  if (id === "spacer") {
    sections.push(["Vertical spacing", componentExample(c, "SpacerVertical")]);
  }
  if (id === "badge") {
    sections.push(
      ["Icons", componentExample(c, "BadgeIcons")],
      ["Loading", componentExample(c, "BadgeLoading")],
      ["Link", componentExample(c, "BadgeLink")],
      ["Status colors", componentExample(c, "BadgeColors")],
    );
  }
  if (id === "avatar") {
    sections.push(
      ["Badge and icon", componentExample(c, "AvatarBadge")],
      ["Group overflow", componentExample(c, "AvatarOverflow")],
    );
  }
  if (id === "table") {
    sections.push(["Actions", componentExample(c, "TableActions")]);
  }
  if (id === "tabs") {
    sections.push(["Controlled", componentExample(c, "TabsControlled")]);
  }
  if (id === "data-table") {
    sections.push(
      ["Filters and columns", <>
        <p>Type a city, hide a column or sort by status. Each active filter must match. Use <code>filter.matches</code> for custom matching. Hiding a column preserves its filter.</p>
        {componentExample(c, "DataTableFilters")}
      </>],
      ["Server data", <p>Set <code>filteringMode</code> and <code>sortingMode</code> to <code>"server"</code>. Fetch the next page from <code>onFiltersChange</code> and <code>onSortChange</code>. Supply the resulting rows and committed sort together. Use <code>hiddenColumnIds</code> and <code>onHiddenColumnIdsChange</code> to save column preferences.</p>],
    );
  }
  if (id === "select") {
    sections.push(["MultiSelect", <>
      <p>Use an array of values with unique options. Read all selections with <code>formData.getAll("cities")</code>. Set <code>visibleRows</code> to adjust the height. The standalone entry is <code>@huzstudio/suna-ui/select</code>.</p>
      {componentExample(c, "MultiSelect")}
    </>]);
  }
  if (id === "input") {
    sections.push(
      ["PhoneInput", <><p>The native phone field preserves prefixes and spaces. Validate the number in your application.</p>{componentExample(c, "PhoneInput")}</>],
      ["TimePicker", <><p>Use local wall time and specify the step in seconds. Both TimePicker and PhoneInput share the input module.</p>{componentExample(c, "TimePicker")}</>],
      ["FileDropzone", <><p>Use the file-input module for native file selection and drag and drop where supported. Your application handles validation and uploads.</p>{componentExample(c, "FileDropzone")}</>],
      ["Slots", <>
        <p>Use <code>leadingIcon</code> or <code>trailingIcon</code> to place a decorative icon at either end of the field.</p>
        {componentExample(c, "InputSlots")}
      </>],
      ["Disabled", <>
        <p>A disabled field cannot be focused or edited.</p>
        {componentExample(c, "InputDisabled")}
      </>],
    );
  }
  if (c.usage) sections.push(["Usage", <p>{c.usage}</p>]);
  if (c.properties.length) sections.push(["Props", propList(c)]);
  sections.push(["Imports", <>
    <p>With the shared theme loaded, use these entries for a standalone {c.name}.</p>
    {importSnippet(c)}
    <p>With the <Link href="/installation/#suna-cli">Suna CLI</Link> installed, run this command in your app.</p>
    <Snippet language="shellscript" code={`npx --no-install suna add ui:${c.id}`} />
  </>]);
  for (const component of componentsByPage.get(id) ?? []) {
    sections.push([component.name, <>
      <p>{component.summary}</p>
      {component.id === "currency-input" && <p>The optional <code>onMinorValueChange</code> callback reports exact minor units as a string. Empty, incomplete or invalid entries return <code>null</code>. Use ungrouped ASCII digits and a locale-specific decimal separator. The native field keeps the original text. Supported currencies are TRY, EUR, USD, JPY and KWD.</p>}
      {componentExample(component)}
      {component.usage && <p>{component.usage}</p>}
      {component.properties.length > 0 && <h3>Props</h3>}
      {propList(component)}
      <h3>Imports</h3>
      {importSnippet(component)}
      <p>With the <Link href="/installation/#suna-cli">Suna CLI</Link> installed, run this command in your app.</p>
      <Snippet language="shellscript" code={`npx --no-install suna add ui:${component.id}`} />
    </>]);
  }
  return (
    <Article
      title={c.name}
      group={c.category}
      summary={c.summary}
      sections={sections}
      next={
        next
          ? { title: next.name, href: "/components/" + next.id }
          : { title: "All components", href: "/components" }
      }
    />
  );
}

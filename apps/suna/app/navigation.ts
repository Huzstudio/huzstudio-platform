import { blocks, introduction } from "./blocks/catalog";
import catalog from "./catalog.json";

export const componentCount = catalog.length;
export const guides = [
  { title: "Introduction", href: "/" },
  { title: "Installation", href: "/installation" },
  { title: "Quick Start", href: "/quick-start" },
  { title: "Localization", href: "/localization" },
  { title: "Architecture", href: "/architecture" },
];
export const changelog = { title: "Changelog", href: "/changelog" };
export const topics = ["Colors", "Typography", "Spacing", "Radius", "Icons"];
export const foundations = topics.map((title) => ({
  title,
  href: "/foundations#" + title.toLowerCase(),
}));
export const componentsByPage = new Map([
  ["button", catalog.filter(({ id }) => id === "icon-button")],
  ["input", catalog.filter(({ id }) => id.endsWith("-input") || id === "input-group")],
]);
export const componentSectionLinks = new Map(
  [...componentsByPage].flatMap(([page, components]) =>
    components.map(({ id, name }) => [id, "/components/" + page + "#" + slug(name)] as const),
  ),
);

export const categories = [...new Set(catalog.map((c) => c.category))];
const componentGroups = categories.map((category) => ({
  title: category,
  items: catalog
    .filter((component) => component.category === category)
    .map(({ id, name, summary }) => ({
      title: name,
      href: componentSectionLinks.get(id) ?? "/components/" + id,
      summary,
    })),
}));
export const groups = componentGroups.map(({ title, items }) => ({
  title,
  items: items.filter(({ href }) => !href.includes("#")),
}));
export const chartNames = ["LineChart", "AreaChart", "BarChart", "DonutChart", "Sparkline", "Heatmap", "Candlestick", "RadarChart", "ChartLegend"] as const;
const charts = { title: "Charts", href: "/charts" };
export const sidebarGroups = [
  { title: "Getting Started", items: [...guides, charts] },
  { title: "Foundations", items: foundations },
];
export const sidebarComponentGroups = componentGroups;
export const index = [
  ...[introduction, ...blocks].map(item => ({ ...item, section: "Blocks" })),
  ...chartNames.map((title) => ({title, href: "/charts#" + slug(title), section: "Charts"})),
  ...[...guides, charts, changelog].map((item) => ({ ...item, section: "Getting Started" })),
  ...foundations.map((item) => ({ ...item, section: "Foundations" })),
  ...[
    ["PhoneInput", "input"], ["TimePicker", "input"], ["MultiSelect", "select"], ["FileDropzone", "input"],
  ].map(([title, page]) => ({ title, section: "Form Controls", href: "/components/" + page + "#" + slug(title) })),
  ...catalog.map((c) => ({
    title: c.name,
    href: componentSectionLinks.get(c.id) ?? "/components/" + c.id,
    summary: c.summary,
    section: c.category,
  })),
].map((item) => {
  const words = item.title
    .replace(/([a-z0-9])([A-Z])/g, "$1 $2")
    .replace(/([A-Z])([A-Z][a-z])/g, "$1 $2");
  const searchText = [item.title, words, item.section, "summary" in item ? item.summary : ""]
    .join(" ")
    .toLowerCase();
  return { ...item, searchText };
});
export function slug(title: string) {
  return title
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/-$/, "");
}

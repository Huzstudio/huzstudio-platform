import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { exampleCategories } from "../app/_examples/categories.ts";

const read = (file) => readFileSync(new URL(file, import.meta.url), "utf8");
const catalog = JSON.parse(read("../app/catalog.json"));
const { components } = JSON.parse(read("../.suna-source/packages/suna-ui/registry/components.json"));
const select = ({ id, entry, name, category }) => ({ id, entry, name, category });

test("the export contains a page for every accepted Suna component", () => {
  assert.deepEqual(catalog.map(select), components.filter((c) => c.acceptance === "accepted").map(select));
  for (const { id, name, summary } of catalog) {
    assert.ok(summary.trim(), name);
    assert.match(read(`../out/components/${id}/index.html`), /Design System/);
  }
});

test("the public Button API and the live example are exported together", () => {
  const button = catalog.find(({ id }) => id === "button");
  const variant = button.properties.find(({ name }) => name === "variant");
  assert.match(variant.type, /"primary"/);
  assert.ok(button.properties.some(({ name }) => name === "fullWidth"));
  const html = read("../out/components/button/index.html");
  assert.match(html, /<ul class="prop-list" role="list">/);
  assert.match(html, /<code class="prop-name">fullWidth<\/code>/);
  assert.match(html, /<code class="prop-type">[^<]*primary/);

  const link = read("../out/components/link/index.html");
  assert.match(link, /<span class="prop-required">Required<\/span>/);
  assert.match(link, /<p class="prop-description">The native navigation destination\.<\/p>/);
  assert.match(html, /<button[^>]*data-suna-component="button"/);
});

test("the Button page includes both icon slots and the IconButton reference", () => {
  const html = read("../out/components/button/index.html");
  assert.match(html, /id="icons"><h2>Icons<\/h2>/);
  assert.match(html, /data-slot="leading-icon"/);
  assert.match(html, /data-slot="trailing-icon"/);
  assert.match(html, /id="iconbutton"><h2>IconButton<\/h2>/);
  assert.match(html, /<button[^>]*data-suna-component="icon-button"/);
  assert.ok(read("../out/components/icon-button/index.html").includes("/components/button#iconbutton"));
});

test("the Input page collects the Input family and preserves old links", () => {
  const html = read("../out/components/input/index.html");
  assert.match(html, /id="slots"[^>]*><h2>Slots<\/h2>/);
  assert.match(html, /id="disabled"[^>]*><h2>Disabled<\/h2>/);
  for (const { id, name } of catalog.filter(({ id }) => id.endsWith("-input") || id === "input-group")) {
    const anchor = name.toLowerCase();
    assert.ok(html.includes(`id="${anchor}"><h2>${name}</h2>`), name);
    const legacy = read(`../out/components/${id}/index.html`);
    assert.ok(legacy.includes(`/components/input#${anchor}`), id);
  }
});

test("authored examples render their public components", () => {
  for (const category of Object.values(exampleCategories)) {
    const source = read(`../app/_examples/${category}.tsx`);
    for (const [, name, body] of source.matchAll(/^export function (\w+)Example\(\) \{([\s\S]*?)^\}/gm)) {
      if (catalog.some((item) => item.name === name)) {
        assert.match(body, new RegExp(`<${name}\\b`));
      }
    }
  }
});

test("0.2.0 examples and language guidance are exported", () => {
  const input = read("../out/components/input/index.html");
  for (const name of ["PhoneInput", "TimePicker", "FileDropzone"]) {
    assert.ok(input.includes('id="' + name.toLowerCase() + '"'), name);
  }
  assert.match(input, /onMinorValueChange/);
  assert.match(read("../out/components/select/index.html"), /id="multiselect"/);
  assert.match(read("../out/components/data-table/index.html"), /id="filters-and-columns"/);
  assert.match(read("../out/localization/index.html"), /SunaLocaleProvider/);
});

test("Charts includes all examples and the install guide", () => {
  const html = read("../out/charts/index.html");
  for(const name of ["LineChart","AreaChart","BarChart","Sparkline","Heatmap","DonutChart","Candlestick","RadarChart","ChartLegend"]) {
    assert.ok(html.includes('id="'+name.toLowerCase()+'"'), name);
  }
  assert.equal(html.match(/role="slider"/g)?.length,8);
  assert.ok(read("../out/installation/index.html").includes("@huzstudio/suna-charts"));
});

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { blocks } from "../app/blocks/catalog.ts";

const read = (path) => readFileSync(new URL(path, import.meta.url), "utf8");
const catalog = JSON.parse(read("../app/catalog.json"));

test("the installation guide previews CLI changes before writing files", () => {
  const html = read("../out/installation/index.html");
  assert.ok(html.includes("npm install -D @huzstudio/suna"));
  assert.ok(html.includes('id="suna-cli"'));
  assert.ok(html.includes("npx --no-install suna init --theme system --color purple --dry-run"));
});

test("each component and block has an unambiguous CLI command", () => {
  for (const [directory, prefix, items] of [
    ["components", "ui", catalog],
    ["blocks", "block", blocks],
  ]) {
    for (const { id } of items) {
      const page = read(`../out/${directory}/${id}/index.html`);
      // Some components share a page and redirect to a section on it.
      const target = page.includes("NEXT_REDIRECT") && page.match(/(\/components\/[a-z-]+)#/);
      const html = target ? read(`../out${target[1]}/index.html`) : page;
      const command = `npx --no-install suna add ${prefix}:${id}`;
      assert.ok(html.includes(command), command);
    }
  }
});

import assert from "node:assert/strict";
import { readFileSync, readdirSync } from "node:fs";
import { test } from "node:test";
import { blocks } from "../app/blocks/catalog.ts";

const read = (path) => readFileSync(new URL(path, import.meta.url), "utf8");
const directory = new URL(
  "../.suna-source/packages/suna-blocks/blocks/",
  import.meta.url,
);

test("Blocks has one page per source file and its own navigation", () => {
  const files = readdirSync(directory)
    .filter((file) => file.endsWith(".tsx"))
    .sort();
  assert.equal(files.length, 24);
  assert.deepEqual(blocks.map(({ id }) => id + ".tsx").sort(), files);
  const introduction = read("../out/blocks/index.html");
  assert.ok(!introduction.includes('aria-label="On this page"'));
  for (const { href } of blocks)
    assert.ok(introduction.includes('href="' + href + '/"'), href);
});

test("each block exports preview controls, code tabs and the required styles", () => {
  for (const { id } of blocks) {
    const html = read("../out/blocks/" + id + "/index.html");
    const source = read(new URL(id + ".tsx", directory));
    assert.ok(
      html.includes("Mobile preview") && html.includes("Full screen"),
      id,
    );
    assert.equal(html.match(/role="tab"/g)?.length, 3, id);
    assert.ok(html.includes("Block source and setup"), id);
    for (const pkg of ["ui", "charts"]) {
      assert.equal(
        html.includes("@huzstudio/suna-" + pkg + "/styles.css"),
        source.includes("@huzstudio/suna-" + pkg),
        id + " " + pkg,
      );
    }
  }
  assert.ok(
    read("../out/installation/index.html").includes(
      "@huzstudio/suna-charts/styles.css",
    ),
  );
});

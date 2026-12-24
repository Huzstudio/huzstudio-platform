import assert from "node:assert/strict";
import { readFileSync, writeFileSync } from "node:fs";
import { resolve, sep } from "node:path";
import ts from "typescript-docgen";

const ui = resolve(".suna-source/packages/suna-ui");
const dist = resolve(ui, "dist");
const registry = JSON.parse(readFileSync(resolve(ui, "registry/components.json"), "utf8"));
const accepted = registry.components.filter(({ acceptance }) => acceptance === "accepted");
assert.ok(accepted.length, "The Suna component registry is empty");

const declarations = accepted.map(({ entry }) => resolve(dist, entry + ".d.ts"));
const program = ts.createProgram(declarations, {
  target: ts.ScriptTarget.ESNext,
  module: ts.ModuleKind.ESNext,
  moduleResolution: ts.ModuleResolutionKind.Bundler,
  skipLibCheck: true,
  strict: true,
});
const checker = program.getTypeChecker();
const comment = (symbol) => ts.displayPartsToString(symbol?.getDocumentationComment(checker) ?? []);
const localDeclaration = (declaration) => declaration.getSourceFile().fileName.startsWith(dist + sep);
const printType = (type, source) =>
  checker.typeToString(type, source, ts.TypeFormatFlags.NoTruncation);

function propertyType(property, source) {
  const type = checker.getTypeOfSymbolAtLocation(property, property.valueDeclaration ?? source);
  if (type.isUnion()) {
    const members = type.types.filter((item) => !(item.flags & ts.TypeFlags.Undefined));
    if (members.length && members.every((item) => item.isLiteral())) {
      return members.map((item) => printType(item, source)).join(" | ");
    }
  }
  return printType(type, source);
}

const catalog = accepted.map((component, index) => {
  const source = program.getSourceFile(declarations[index]);
  assert.ok(source, "Build suna-ui before generating docs: " + component.id);
  const entryModule = checker.getSymbolAtLocation(source);
  const exports = checker.getExportsOfModule(entryModule);
  let symbol = exports.find(({ name }) => name === component.name);
  assert.ok(symbol, `Missing ${component.name} export from ${component.entry}`);
  if (symbol.flags & ts.SymbolFlags.Alias) symbol = checker.getAliasedSymbol(symbol);

  const propsSymbol = exports.find(({ name }) => name === component.name + "Props");
  const signature = checker.getTypeOfSymbolAtLocation(symbol, source).getCallSignatures()[0];
  const parameter = signature?.getParameters()[0];
  const props = propsSymbol
    ? checker.getDeclaredTypeOfSymbol(propsSymbol)
    : parameter && checker.getTypeOfSymbolAtLocation(parameter, source);
  const properties = (props?.getProperties() ?? [])
    .filter((property) => (property.getDeclarations() ?? []).some(localDeclaration))
    .map((property) => ({
      name: property.name,
      type: propertyType(property, source),
      required: !(property.flags & ts.SymbolFlags.Optional),
      description: comment(property),
    }));

  return {
    id: component.id,
    name: component.name,
    category: component.category,
    entry: component.entry,
    css: component.css,
    summary: comment(symbol) || component.documentation?.summary || component.name + " React component.",
    usage: ts.displayPartsToString(
      symbol.getJsDocTags(checker).find(({ name }) => name === "usage")?.text ?? [],
    ) || component.documentation?.usage || "",
    properties,
  };
});
writeFileSync("app/catalog.json", JSON.stringify(catalog, null, 2) + "\n");
console.log(`Generated documentation for ${catalog.length} Suna components.`);

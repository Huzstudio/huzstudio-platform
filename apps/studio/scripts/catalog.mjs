import { defaults, fields } from "../app/defaults.ts";
import { writeFileSync } from "node:fs";
const catalog = Object.fromEntries(
  ["tr", "en", "ru"].map((lang) => [lang, fields(defaults(lang))]),
);
for (const values of Object.values(catalog)) {
  if (
    Object.keys(values).sort().join() !== Object.keys(catalog.tr).sort().join()
  )
    throw Error("Language mismatch");
  for (const [key, value] of Object.entries(values))
    if (key.length > 54 || !value || value.length > 2000) throw Error(key);
}
writeFileSync(
  new URL(
    "../../../backend/src/Huzstudio.Platform.Identity.AdminApi/src/Studio/catalog.json",
    import.meta.url,
  ),
  JSON.stringify(catalog, null, 2) + "\n",
);

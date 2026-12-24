import { Fragment, type CSSProperties } from "react";
import { createHighlighterCore } from "shiki/core";
import { createJavaScriptRegexEngine } from "shiki/engine/javascript";
import css from "shiki/langs/css.mjs";
import shellscript from "shiki/langs/shellscript.mjs";
import tsx from "shiki/langs/tsx.mjs";
import dark from "shiki/themes/github-dark-default.mjs";
import light from "shiki/themes/github-light-default.mjs";
import { CopySnippetButton } from "./controls";

const highlighter = createHighlighterCore({
  themes: [dark, light],
  langs: [css, shellscript, tsx],
  engine: createJavaScriptRegexEngine(),
});

type SnippetLanguage = "tsx" | "css" | "shellscript";
type TokenColors = CSSProperties & { "--snippet-dark"?: string; "--snippet-light"?: string };

export async function Snippet({
  code,
  language = "tsx",
}: {
  code: string;
  language?: SnippetLanguage;
}) {
  const lines = (await highlighter).codeToTokensWithThemes(code, {
    lang: language,
    themes: { dark: dark.name, light: light.name },
  });

  return (
    <div className="snippet">
      <CopySnippetButton code={code} />
      <pre tabIndex={0} aria-label="Code example">
        <code>
          {lines.map((line, index) => (
            <Fragment key={index}>
              <span className="snippet-line-number" aria-hidden="true" data-line={index + 1} />
              {line.map(({ content, offset, variants }) => {
                const colors: TokenColors = {
                  "--snippet-dark": variants.dark.color,
                  "--snippet-light": variants.light.color,
                };
                return (
                  <span className="snippet-token" key={offset} style={colors}>
                    {content}
                  </span>
                );
              })}
              {index < lines.length - 1 ? "\n" : null}
            </Fragment>
          ))}
        </code>
      </pre>
    </div>
  );
}

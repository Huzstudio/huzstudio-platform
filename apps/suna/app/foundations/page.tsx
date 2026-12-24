import {
  ArrowRightIcon,
  CheckmarkIcon,
  CopyIcon,
  MailIcon,
  SearchIcon,
  SettingsIcon,
  StarIcon,
  SunnyIcon,
} from "@huzstudio/suna-icons";
import { Article } from "../article";
import { Snippet } from "../snippet";
export const metadata = { title: "Foundations" };
const colors = [
  "brand-primary",
  "brand-hover",
  "surface-default",
  "surface-hover",
  "border-default",
  "border-focus",
];
const icons = {
  SearchIcon,
  ArrowRightIcon,
  MailIcon,
  StarIcon,
  SettingsIcon,
  SunnyIcon,
  CopyIcon,
  CheckmarkIcon,
};
export default function Foundations() {
  return (
    <Article
      title="Foundations"
      group="Design System"
      summary="Explore the tokens, typefaces, and icons behind Suna components. Switch themes to compare both palettes."
      sections={[
        [
          "Colors",
          <>
            <p>Use semantic colors to stay in sync with the surrounding theme.</p>
            <div className="swatches">
              {colors.map((name) => (
                <div key={name}>
                  <div style={{ background: `var(--suna-color-${name})` }} />
                  <code>--suna-color-{name}</code>
                </div>
              ))}
            </div>
          </>,
        ],
        [
          "Typography",
          <>
            <p>
              Google Sans Flex sets interface text. Google Sans Code keeps code and identifiers
              aligned.
            </p>
            <div className="type-row">Aa 0123 · Google Sans Flex</div>
            <div className="type-row mono">Aa 0123 · Google Sans Code</div>
          </>,
        ],
        [
          "Spacing",
          <>
            <p>Apply spacing to the parent layout to keep repeated items aligned.</p>
            {[1, 2, 3, 4, 6, 8, 12, 16].map((n) => (
              <div className="scale" key={n}>
                <span style={{ width: `var(--suna-primitive-spacing-spacing-${n}-px)` }} />
                <code>{n * 4}px</code>
              </div>
            ))}
          </>,
        ],
        [
          "Radius",
          <div className="icons">
            {["none", "xs", "sm", "md", "lg", "xl", "2xl", "3xl"].map((n) => (
              <div key={n} style={{ borderRadius: `var(--suna-primitive-radius-radius-${n}-px)` }}>
                {n}
              </div>
            ))}
          </div>,
        ],
        [
          "Icons",
          <>
            <p>
              Icons inherit the surrounding text color. Give icon-only controls an accessible name.
            </p>
            <div className="icons">
              {Object.entries(icons).map(([name, Icon]) => (
                <div key={name}>
                  <Icon size={24} />
                  {name.slice(0, -4)}
                </div>
              ))}
            </div>
            <Snippet
              code={'import { SearchIcon } from "@huzstudio/suna-icons";\n\n<SearchIcon size={20} />'}
            />
          </>,
        ],
      ]}
      next={{ title: "Components", href: "/components" }}
    />
  );
}

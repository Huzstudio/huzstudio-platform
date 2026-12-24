import Link from "next/link";
import { Article } from "./article";
import { FirstButton } from "./controls";
import { componentCount, guides } from "./navigation";

export default function Page() {
  return (
    <Article
      group="Getting Started"
      title="Introduction"
      summary="A unified design system for building consistent, accessible, and scalable digital experiences."
      sections={[
        [
          "What is Suna?",
          <>
            <p>
              Suna is an independent React design system with design tokens, themes, icons, and
              reusable UI components.
            </p>
            <p>
              Start with a familiar control, try it with your keyboard, and copy the example into
              your project. The same components power the previews and the interfaces you build.
            </p>
          </>,
        ],
        [
          "Explore the ecosystem",
          <>
            <p>
              Explore the <Link href="/foundations">foundations</Link> to see how colors,
              typography, and spacing work together. Browse{" "}
              <Link href="/components">all {componentCount} components</Link> or start with a{" "}
              <Link href="/components/button">Button</Link>.
            </p>
            <FirstButton />
          </>,
        ],
        [
          "Getting Started",
          <p>
            Follow the <Link href="/installation">installation guide</Link> to prepare the
            workspace. Then use <Link href="/quick-start">Quick Start</Link> to build a form with a
            labeled field and a submit button.
          </p>,
        ],
      ]}
      next={guides[1]}
    />
  );
}

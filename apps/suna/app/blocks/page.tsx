import Link from "next/link";
import { Article } from "../article";
import { blocks } from "./catalog";

export const metadata = { title: "Blocks" };

export default function BlocksPage() {
  return (
    <Article
      fullWidth
      group="Getting Started"
      parentHref="/blocks"
      title="Introduction"
      summary="Explore ready-to-use React layouts built with Suna components, themes, icons and charts."
      sections={[
        [
          "What are Suna Blocks?",
          <>
            <p>
              Suna Blocks brings together {blocks.length} interactive examples,
              from a single sign-in form to a dashboard with charts and date
              filters.
            </p>
            <p>
              Open a block, try its controls and switch themes to see how it
              fits your application. The examples use sample data and keep
              changes in memory.
            </p>
          </>,
        ],
        [
          "Explore the blocks",
          <p>
            Start with the <Link href="/blocks/dashboard">dashboard</Link>, try
            the <Link href="/blocks/login">login form</Link> or follow the steps
            in <Link href="/blocks/onboarding">onboarding</Link>. Use the
            sidebar to browse all examples. Select Mobile preview or Full screen
            to check a layout at different sizes.
          </p>,
        ],
        [
          "Getting Started",
          <p>
            Open the Setup tab for the packages and imports each block needs.
            Follow the <Link href="/installation">installation guide</Link>,
            then copy the block’s React source and save its stylesheet as{" "}
            <code>blocks.css</code> in the same folder. Connect your own data
            and actions before using it in production.
          </p>,
        ],
      ]}
      next={blocks[0]}
    />
  );
}

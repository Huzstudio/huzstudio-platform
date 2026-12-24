import Link from "next/link";
import { ChevronForwardIcon } from "@huzstudio/suna-icons";
import { Article } from "../article";
import { groups } from "../navigation";
import catalog from "../catalog.json";
export const metadata = { title: "Components" };
export default function Components() {
  return (
    <Article
      group="Design System"
      title="Components"
      summary={`Explore ${catalog.length} React components. Choose a component to try it, copy the code, and learn when to use it.`}
      sections={groups.map(({ title, items }) => [
        title,
        <div className="directory" key={title}>
          {items.map((item) => (
            <Link prefetch={false} key={item.href} href={item.href}>
              <span>
                <strong>{item.title}</strong>
                {item.summary}
              </span>
              <ChevronForwardIcon size={17} />
            </Link>
          ))}
        </div>,
      ])}
    />
  );
}

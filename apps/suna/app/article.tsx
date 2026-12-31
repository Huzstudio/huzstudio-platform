import Link from "next/link";
import type { ReactNode } from "react";
import { ChevronForwardIcon, ArrowRightIcon } from "@huzstudio/suna-icons";
import { Contents } from "./controls";
import { slug } from "./navigation";

export function Article({
  fullWidth = false,
  parentHref,
  group,
  title,
  summary,
  sections,
  next,
}: {
  fullWidth?: boolean;
  parentHref?: string;
  group: string;
  title: string;
  summary: string;
  sections: [string, ReactNode][];
  next?: { title: string; href: string };
}) {
  const parent =
    group === "Getting Started" ? "/" : group === "Design System" ? "/" : "/components";
  return (
    <main id="content" className={fullWidth ? "full-width" : undefined} tabIndex={-1}>
      <article>
        <div className="crumb">
          <Link href={parentHref ?? parent}>{group}</Link>
          <ChevronForwardIcon size={14} />
          <span>{title}</span>
        </div>
        <h1>{title}</h1>
        <p className="lead">{summary}</p>
        {sections.map(([name, body]) => (
          <section className="part" key={name} id={slug(name)}>
            <h2>{name}</h2>
            {body}
          </section>
        ))}
        {next && (
          <Link className="next" href={next.href}>
            Next <strong>{next.title}</strong>
            <ArrowRightIcon size={18} />
          </Link>
        )}
      </article>
      {!fullWidth && <Contents titles={sections.map(([s]) => s)} />}
    </main>
  );
}

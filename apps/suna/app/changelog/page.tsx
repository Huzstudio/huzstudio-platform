import changelog from "../../.suna-source/docs/changelog.json";
import { Article } from "../article";

export const metadata = { title: "Changelog" };

function Changes({ items }: { items: string[] }) {
  return (
    <ul>
      {items.map((item) => (
        <li key={item}>{item}</li>
      ))}
    </ul>
  );
}

export default function ChangelogPage() {
  return (
    <Article
      group="Getting Started"
      title="Changelog"
      summary="User-facing changes to Suna and its documentation."
      sections={[
        [
          "Unreleased",
          changelog.unreleased.length
            ? <Changes items={changelog.unreleased} />
            : <p>No changes are listed for the next release yet.</p>,
        ],
        ...changelog.releases.map<[string, React.ReactNode]>(({ version, date, changes }) => [
          `v${version}`,
          <>
            <p>
              <time dateTime={date}>{date}</time>
            </p>
            <Changes items={changes} />
          </>,
        ]),
      ]}
    />
  );
}

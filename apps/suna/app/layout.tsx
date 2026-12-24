import type { Metadata } from "next";
import type { ReactNode } from "react";
import { getThemeBootstrapScript } from "@huzstudio/suna-themes/server";
import "@huzstudio/suna-tokens/tokens.css";
import "@huzstudio/suna-themes/theme.css";
import "@huzstudio/suna-ui/styles.css";
import "./docs.css";
import { DocsTheme, Shell } from "./shell";
import { componentCount } from "./navigation";
import { docsTheme } from "./theme";

export const metadata: Metadata = {
  title: { default: "Suna Design System", template: "%s · Suna Design System" },
  icons: { icon: { url: "/brand/suna-symbol.svg", type: "image/svg+xml", sizes: "32x32" } },
  description: `Explore Suna design foundations and ${componentCount} React components with live examples.`,
};

export default function Layout({ children }: { children: ReactNode }) {
  return (
    <html lang="en" data-scroll-behavior="smooth" data-theme={docsTheme.defaultTheme} suppressHydrationWarning>
      <head>
        <script dangerouslySetInnerHTML={{ __html: getThemeBootstrapScript(docsTheme) }} />
      </head>
      <body>
        <DocsTheme>
          <Shell />
          {children}
        </DocsTheme>
      </body>
    </html>
  );
}

"use client";

import dynamic from "next/dynamic";
import type { ComponentType } from "react";
import type { ExampleCategory } from "./categories";

type PreviewProps = { name: string };

function createPreview(examples: Record<string, ComponentType>) {
  return function CategoryPreview({ name }: PreviewProps) {
    const Example = examples[name + "Example"];
    if (!Example) throw new Error("Missing example for " + name);
    return <Example />;
  };
}

const previews = {
  Actions: dynamic(() => import("./actions").then(createPreview)),
  "Form Controls": dynamic(() => import("./form-controls").then(createPreview)),
  "Form Utilities": dynamic(() => import("./form-utilities").then(createPreview)),
  "Data Display": dynamic(() => import("./data-display").then(createPreview)),
  Feedback: dynamic(() => import("./feedback").then(createPreview)),
  Overlays: dynamic(() => import("./overlays").then(createPreview)),
  Navigation: dynamic(() => import("./navigation").then(createPreview)),
  Layout: dynamic(() => import("./layout").then(createPreview)),
  Typography: dynamic(() => import("./typography").then(createPreview)),
  Advanced: dynamic(() => import("./advanced").then(createPreview)),
  Financial: dynamic(() => import("./financial").then(createPreview)),
} satisfies Record<ExampleCategory, ComponentType<PreviewProps>>;

export function ExamplePreview({ category, name }: PreviewProps & { category: ExampleCategory }) {
  const Preview = previews[category];
  return <Preview name={name} />;
}

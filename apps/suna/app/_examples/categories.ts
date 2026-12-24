export const exampleCategories = {
  Actions: "actions",
  "Form Controls": "form-controls",
  "Form Utilities": "form-utilities",
  "Data Display": "data-display",
  Feedback: "feedback",
  Overlays: "overlays",
  Navigation: "navigation",
  Layout: "layout",
  Typography: "typography",
  Advanced: "advanced",
  Financial: "financial",
} as const;

export type ExampleCategory = keyof typeof exampleCategories;

export function isExampleCategory(category: string): category is ExampleCategory {
  return Object.hasOwn(exampleCategories, category);
}

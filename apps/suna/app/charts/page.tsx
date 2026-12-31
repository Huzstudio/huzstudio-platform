import { createElement, type ComponentType, type ReactNode } from "react";
import {
  AreaChart,
  BarChart,
  Candlestick,
  ChartLegend,
  DonutChart,
  Heatmap,
  LineChart,
  RadarChart,
  Sparkline,
} from "@huzstudio/suna-charts";
import "@huzstudio/suna-charts/styles.css";
import { Article } from "../article";
import { Snippet } from "../snippet";
import { chartNames } from "../navigation";
import styles from "./charts.module.css";

export const metadata = { title: "Charts" };

function example<P extends object>(
  name: (typeof chartNames)[number],
  Graph: ComponentType<P>,
  props: NoInfer<P>,
  note: string,
): [string, ReactNode] {
  const attributes = Object.entries(props)
    .map(([key, value]) =>
      value === true ? key : key + "={" + JSON.stringify(value) + "}",
    )
    .join("\n      ");
  const code = `import { ${name} } from "@huzstudio/suna-charts";

export function Example() {
  return (
    <${name}
      ${attributes}
    />
  );
}`;
  return [
    name,
    <>
      <p>{note}</p>
      <div className={styles.plot}>{createElement(Graph, props)}</div>
      <details className={styles.source}>
        <summary>View code</summary>
        <Snippet code={code} />
      </details>
    </>,
  ];
}

const labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];
const series = [
  { label: "Web", values: [36, 58, 44, 65, 80, 94] },
  { label: "Mobile", values: [22, 27, 31, 52, 49, 62] },
];

export default function ChartsPage() {
  return (
    <Article
      group="Getting Started"
      title="Charts"
      summary="Eight responsive SVG charts for React. Focus a chart and use the arrow keys to compare values, or open its data table."
      sections={[
        [
          "Installation",
          <>
            <Snippet
              language="shellscript"
              code="npm install @huzstudio/suna-charts @huzstudio/suna-tokens @huzstudio/suna-themes"
            />
            <p>
              Import the shared styles once. If your app already uses Suna, add
              only the chart stylesheet.
            </p>
            <Snippet
              code={
                'import "@huzstudio/suna-tokens/tokens.css";\nimport "@huzstudio/suna-themes/css";\nimport "@huzstudio/suna-charts/styles.css";'
              }
            />
          </>,
        ],
        example(
          "LineChart",
          LineChart,
          {
            title: "Visits by channel",
            labels,
            series: [series[0], { ...series[1], dashed: true }],
            showPoints: true,
            showTable: true,
          },
          "Compare series on a shared axis. Use null for a missing measurement to break the line.",
        ),
        example(
          "AreaChart",
          AreaChart,
          {
            title: "Registrations by channel",
            labels,
            series,
            stacked: true,
            showTable: true,
          },
          "Stack areas to show contributions over time. Hover over a date to see the original values.",
        ),
        example(
          "BarChart",
          BarChart,
          {
            title: "Orders and refunds",
            labels,
            series: [
              series[0],
              { label: "Refunds", values: [-8, -12, -6, -9, -14, -10] },
            ],
            stacked: true,
            showTable: true,
          },
          "Positive and negative values stack separately. Remove stacked for grouped bars.",
        ),
        example(
          "DonutChart",
          DonutChart,
          {
            title: "Payment methods",
            data: [
              { label: "Card", value: 53 },
              { label: "Transfer", value: 28 },
              { label: "Wallet", value: 19 },
            ],
            height: 208,
            showTable: true,
          },
          "Each positive value contributes to the total. Select a slice to read its value.",
        ),
        example(
          "Sparkline",
          Sparkline,
          {
            title: "Weekly activity",
            data: [13, 18, 16, 25, 19, 23, 31].map((value, i) => ({
              label: "Day " + (i + 1),
              value,
            })),
            height: 70,
            showTable: true,
          },
          "Use a compact trend inside a summary card. Give the chart a title that describes its units.",
        ),
        example(
          "Heatmap",
          Heatmap,
          {
            title: "Visits by weekday and hour",
            columns: ["08", "10", "12", "14", "16", "18"],
            data: [
              { label: "Mon", values: [9, 18, 34, 24, 12, 7] },
              { label: "Tue", values: [6, 12, 22, 33, 27, 16] },
              { label: "Wed", values: [3, 14, 19, 32, 41, 22] },
            ],
            height: 148,
            showTable: true,
          },
          "Color intensity follows the range of available values. Use null for missing cells.",
        ),
        example(
          "Candlestick",
          Candlestick,
          {
            title: "Daily price in USD",
            data: [
              { label: "Mon", open: 31, high: 38, low: 30, close: 36 },
              { label: "Tue", open: 36, high: 37, low: 29, close: 32 },
              { label: "Wed", open: 32, high: 42, low: 30, close: 39 },
              { label: "Thu", open: 39, high: 40, low: 33, close: 35 },
              { label: "Fri", open: 35, high: 44, low: 34, close: 41 },
            ],
            showTable: true,
          },
          "Hollow bodies indicate a rising or unchanged price. Solid bodies indicate a falling price.",
        ),
        example(
          "RadarChart",
          RadarChart,
          {
            title: "Service scores out of 100",
            max: 100,
            data: [
              { label: "Speed", value: 82 },
              { label: "Quality", value: 68 },
              { label: "Uptime", value: 92 },
              { label: "Support", value: 72 },
              { label: "Cost", value: 66 },
            ],
            showTable: true,
          },
          "Compare at least three non-negative measures on a common scale.",
        ),
        example(
          "ChartLegend",
          ChartLegend,
          {
            items: [
              {
                label: "Web",
                color: "var(--suna-color-chart-01)",
                value: "94",
              },
              {
                label: "Mobile",
                color: "var(--suna-color-chart-02)",
                value: "62",
              },
            ],
          },
          "Use the same colors as the chart and set showLegend to false when placing a separate legend.",
        ),
        [
          "Customization",
          <>
            <p>
              Use <code>height</code>, <code>showAxes</code>,{" "}
              <code>showGrid</code> and <code>strokeWidth</code> to adjust the
              layout of line and area charts. Set <code>color</code> on each
              series or use the theme palette. Set <code>animate</code> to false
              to disable the entrance transition.
            </p>
            <p>
              Use <code>locale</code> for number formatting and English or
              Turkish labels. Define <code>formatValue</code> and{" "}
              <code>formatTick</code> inside a client component when working
              with React Server Components.
            </p>
            <p>
              Home and End jump to the first and last values. Escape hides the
              tooltip. Use <code>showTable</code> for a text alternative.
            </p>
          </>,
        ],
      ]}
    />
  );
}

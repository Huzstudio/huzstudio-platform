"use client";
import { useState, useSyncExternalStore } from "react";
import RouteLink from "next/link";
import {
  Breadcrumb,
  DropdownMenu,
  Inline,
  NavigationMenu,
  Pagination,
  SegmentedControl,
  Select,
  Sidebar,
  Stack,
  Stepper,
  Tabs,
  Text,
} from "@huzstudio/suna-ui";
import { ChevronDownIcon, SettingsIcon, StarIcon } from "@huzstudio/suna-icons";

export function TabsExample() {
  return (
    <Tabs
      label="Workspace"
      size="sm"
      defaultValue="overview"
      style={{ inlineSize: "min(100%, 32rem)" }}
      tabs={[
        {
          value: "overview",
          label: "Overview",
          panel: "A summary of recent revenue and customers.",
        },
        {
          value: "activity",
          label: "Activity",
          panel: "See the latest activity in your workspace.",
        },
        {
          value: "settings",
          label: "Settings",
          panel: "Manage your workspace preferences.",
        },
      ]}
    />
  );
}

export function TabsControlledExample() {
  const [value, setValue] = useState<"monthly" | "yearly">("monthly");

  return (
    <Stack gap="md" style={{ inlineSize: "min(100%, 32rem)" }}>
      <Tabs
        label="Billing frequency"
        size="sm"
        value={value}
        onValueChange={setValue}
        tabs={[
          { value: "monthly", label: "Monthly", panel: "Billed every month." },
          { value: "yearly", label: "Yearly", panel: "Billed once a year." },
        ]}
      />
      <Text size="sm" color="secondary">
        Selected value: {value}
      </Text>
    </Stack>
  );
}

export function BreadcrumbExample() {
  return (
    <Breadcrumb
      label="Location"
      items={[
        { label: "Home", href: "/" },
        { label: "Components", href: "/components" },
        { label: "Breadcrumb" },
      ]}
    />
  );
}

export function BreadcrumbSeparatorExample() {
  return (
    <Breadcrumb
      label="Location"
      separator="·"
      items={[
        { label: "Home", href: "/" },
        { label: "Components", href: "/components" },
        { label: "Breadcrumb" },
      ]}
    />
  );
}

export function BreadcrumbCollapsedExample() {
  return (
    <Breadcrumb
      label="Location"
      items={[
        { label: "Home", href: "/" },
        { label: "Intermediate pages omitted", collapsed: true },
        { label: "Components", href: "/components" },
        { label: "Breadcrumb" },
      ]}
    />
  );
}

export function BreadcrumbDropdownExample() {
  return (
    <Breadcrumb
      label="Location"
      separator="·"
      items={[
        { label: "Home", href: "/" },
        {
          label: "Components",
          href: "/components",
          render: ({ children, "data-slot": slot }) => (
            <span data-slot={slot}>
              <DropdownMenu
                label={children}
                trigger={
                  <>
                    {children}
                    <ChevronDownIcon size={14} />
                  </>
                }
                items={[
                  { id: "/components", label: "Components" },
                  { id: "/quick-start", label: "Quick Start" },
                  { id: "/foundations", label: "Foundations" },
                ]}
                onSelect={(href) => window.location.assign(href)}
              />
            </span>
          ),
        },
        { label: "Breadcrumb" },
      ]}
    />
  );
}

export function BreadcrumbLinkExample() {
  return (
    <Breadcrumb
      label="Location"
      items={[
        { label: "Home", href: "/" },
        {
          label: "Components",
          href: "/components",
          render: (props) => <RouteLink {...props} />,
        },
        { label: "Breadcrumb" },
      ]}
    />
  );
}

export function PaginationExample() {
  const page = useSyncExternalStore(
    (notify) => {
      window.addEventListener("popstate", notify);
      return () => window.removeEventListener("popstate", notify);
    },
    () => {
      const n = Number(new URLSearchParams(window.location.search).get("page"));
      return Number.isInteger(n) && n >= 1 && n <= 10 ? n : 2;
    },
    () => 2,
  );
  return (
    <Pagination
      label="Pages"
      currentPage={page}
      pageCount={10}
      getPageHref={(n) => "?page=" + n + "#example"}
      getPageLabel={(n) => "Page " + n}
      previousLabel="Previous"
      nextLabel="Next"
    />
  );
}

export function PaginationNumbersExample() {
  const page = useSyncExternalStore(
    (notify) => {
      window.addEventListener("popstate", notify);
      return () => window.removeEventListener("popstate", notify);
    },
    () => {
      const n = Number(
        new URLSearchParams(window.location.search).get("simplePage"),
      );
      return Number.isInteger(n) && n >= 1 && n <= 5 ? n : 2;
    },
    () => 2,
  );
  return (
    <Pagination
      label="Numbered pages"
      variant="numbers"
      currentPage={page}
      pageCount={5}
      getPageHref={(n) => "?simplePage=" + n + "#simple"}
      getPageLabel={(n) => "Page " + n}
      previousLabel="Previous"
      nextLabel="Next"
    />
  );
}

export function PaginationControlsExample() {
  const query = useSyncExternalStore(
    (notify) => {
      window.addEventListener("popstate", notify);
      return () => window.removeEventListener("popstate", notify);
    },
    () => window.location.search,
    () => "",
  );
  const params = new URLSearchParams(query);
  const requestedRows = params.get("rows");
  const [selectedRows, setSelectedRows] = useState<"10" | "25" | "50" | null>(
    null,
  );
  const rows =
    selectedRows ??
    (requestedRows === "10" || requestedRows === "50" ? requestedRows : "25");
  const pageCount = Math.ceil(100 / Number(rows));
  const requestedPage = Number(params.get("tablePage"));
  const page = selectedRows
    ? 1
    : Number.isInteger(requestedPage) &&
        requestedPage >= 1 &&
        requestedPage <= pageCount
      ? requestedPage
      : 2;

  return (
    <Inline gap="md" align="center" justify="center">
      <Inline gap="xs" align="center">
        <label htmlFor="pagination-rows">Rows per page</label>
        <Select
          id="pagination-rows"
          value={rows}
          style={{
            inlineSize: "5rem",
            minBlockSize:
              "var(--suna-component-sizing-pagination-item-size-md-value)",
          }}
          options={[
            { value: "10", label: "10" },
            { value: "25", label: "25" },
            { value: "50", label: "50" },
          ]}
          onValueChange={setSelectedRows}
        />
      </Inline>
      <Pagination
        label="Table pages"
        variant="controls"
        currentPage={page}
        pageCount={pageCount}
        getPageHref={(n) =>
          "?rows=" + rows + "&tablePage=" + n + "#previous-and-next"
        }
        getPageLabel={(n) => "Page " + n}
        previousLabel="Previous"
        nextLabel="Next"
      />
    </Inline>
  );
}

export function SidebarExample() {
  return (
    <Sidebar
      label="Workspace navigation"
      groups={[
        {
          id: "workspace",
          title: "Workspace",
          items: [
            {
              id: "overview",
              label: "Overview",
              href: "/",
              icon: <StarIcon />,
            },
            {
              id: "library",
              label: "Component library",
              href: "/components/",
              icon: <SettingsIcon />,
              current: true,
            },
          ],
        },
        {
          id: "resources",
          title: "Resources",
          items: [
            {
              id: "foundations",
              label: "Foundations",
              href: "/foundations/",
              icon: <StarIcon />,
            },
            {
              id: "setup",
              label: "Installation",
              href: "/installation/",
              icon: <SettingsIcon />,
            },
          ],
        },
      ]}
    />
  );
}

export function NavigationMenuExample() {
  return (
    <NavigationMenu
      label="Documentation"
      items={[
        {
          id: "start",
          label: "Getting started",
          links: [
            {
              id: "overview",
              label: "Overview",
              href: "/",
              description: "Get to know the Suna design system.",
            },
            {
              id: "foundation",
              label: "Foundations",
              href: "/foundations/",
              description: "Explore the tokens behind the components.",
            },
          ],
        },
        {
          id: "kit",
          label: "Components",
          links: [
            {
              id: "dialog",
              label: "Dialog",
              href: "/components/dialog/",
              description: "Open a focused task above the current view.",
            },
            {
              id: "hover-card",
              label: "HoverCard",
              href: "/components/hover-card/",
              description: "Preview more context before following a link.",
            },
            {
              id: "progress",
              label: "Progress",
              href: "/components/progress/",
              description: "Show how far a task has progressed.",
            },
            {
              id: "scroll-area",
              label: "ScrollArea",
              href: "/components/scroll-area/",
              description: "Constrain overflowing content.",
            },
            {
              id: "tabs",
              label: "Tabs",
              href: "/components/tabs/",
              description: "Switch between related views.",
            },
            {
              id: "tooltip",
              label: "Tooltip",
              href: "/components/tooltip/",
              description: "Explain a control in a few words.",
            },
          ],
        },
        {
          id: "icons",
          label: "With Icon",
          links: [
            {
              id: "actions",
              label: "Actions",
              href: "/components/button/",
              icon: <StarIcon />,
            },
            {
              id: "settings",
              label: "Settings",
              href: "/components/switch/",
              icon: <SettingsIcon />,
            },
          ],
        },
        { id: "docs", label: "Docs", href: "/quick-start/" },
      ]}
    />
  );
}

export function StepperExample() {
  return (
    <Stepper
      aria-label="Workspace setup"
      orientation="vertical"
      style={{ inlineSize: "min(100%, 15rem)" }}
      steps={[
        { id: "a", title: "Workspace details", completed: true },
        { id: "b", title: "Invite teammates" },
        { id: "c", title: "Review and finish" },
      ]}
      currentStepId="b"
      statusLabels={{
        completed: "Completed",
        current: "Current",
        upcoming: "Upcoming",
      }}
    />
  );
}

export function SegmentedControlExample() {
  return (
    <SegmentedControl
      name="period"
      legend="Period"
      defaultValue="week"
      options={[
        { value: "week", label: "Week" },
        { value: "month", label: "Month" },
        { value: "year", label: "Year" },
      ]}
    />
  );
}

"use client";
import { useState } from "react";
import {
  Accordion,
  AccordionItem,
  Button,
  Badge,
  CopyButton,
  DropdownMenu,
  Input,
  Inline,
  type DataTableColumn,
  type DataTableSort,
  Calendar,
  Card,
  Combobox,
  Command,
  DataTable,
  DatePicker,
  DateRangePicker,
  Select,
  Stack,
  Text,
} from "@huzstudio/suna-ui";

export function AccordionExample() {
  return (
    <Accordion defaultValue="shipping" style={{ inlineSize: "min(100%, 24rem)" }}>
      <AccordionItem value="shipping" label="What are your shipping options?">
        Standard delivery takes 5–7 days. Express delivery takes 2–3 days.
      </AccordionItem>
      <AccordionItem value="returns" label="What is your return policy?">
        Start a return from your order history to get shipping instructions.
      </AccordionItem>
      <AccordionItem value="support" label="How can I contact support?">
        Open the help center from your account to send us a message.
      </AccordionItem>
    </Accordion>
  );
}

export function AccordionMultipleExample() {
  return (
    <Accordion
      multiple
      defaultValue={["notifications", "privacy", "billing"]}
      style={{ inlineSize: "min(100%, 24rem)" }}
    >
      <AccordionItem value="notifications" label="Notifications">
        Choose which updates arrive by email and which appear in the app.
      </AccordionItem>
      <AccordionItem value="privacy" label="Privacy and security">
        Review active sessions, manage connected devices, and set up two-factor authentication.
      </AccordionItem>
      <AccordionItem value="billing" label="Billing and subscription">
        Check your plan, download invoices, or update your payment method.
      </AccordionItem>
    </Accordion>
  );
}

export function AccordionDisabledExample() {
  return (
    <Accordion defaultValue="email" style={{ inlineSize: "min(100%, 24rem)" }}>
      <AccordionItem value="history" label="Where is my account history?">
        Find past activity in your account settings.
      </AccordionItem>
      <AccordionItem value="premium" label="Premium feature information" disabled>
        This section is unavailable on your current plan.
      </AccordionItem>
      <AccordionItem value="email" label="How do I update my email address?">
        Change your email in account settings, then confirm it using the verification link.
      </AccordionItem>
    </Accordion>
  );
}

export function AccordionBordersExample() {
  return (
    <Accordion bordered defaultValue="billing" style={{ inlineSize: "min(100%, 24rem)" }}>
      <AccordionItem value="billing" label="How does billing work?">
        Your subscription renews at the beginning of each billing cycle.
      </AccordionItem>
      <AccordionItem value="invoices" label="Where can I find my invoices?">
        Download past invoices from your billing settings.
      </AccordionItem>
      <AccordionItem value="payments" label="How do I update my payment method?">
        Add or replace a payment method in your billing settings.
      </AccordionItem>
    </Accordion>
  );
}

export function AccordionCardExample() {
  return (
    <Card
      style={{ inlineSize: "min(100%, 24rem)" }}
      header={
        <Stack gap="2xs">
          <Text size="lg" weight="medium">Subscription and billing</Text>
          <Text color="secondary">Manage plans, payments, and cancellations.</Text>
        </Stack>
      }
    >
      <Accordion defaultValue="plans">
        <AccordionItem value="plans" label="Which plans are available?">
          Choose a plan based on your team size and the features you need.
        </AccordionItem>
        <AccordionItem value="billing" label="How do I view my billing history?">
          Your billing settings list previous payments and downloadable invoices.
        </AccordionItem>
        <AccordionItem value="cancel" label="How do I cancel my subscription?">
          Open your subscription settings to review your cancellation options.
        </AccordionItem>
      </Accordion>
    </Card>
  );
}

export function ComboboxExample() {
  return (
    <Combobox
      aria-label="City"
      placeholder="Find a city"
      options={[
        { value: "ist", label: "Istanbul" },
        { value: "lon", label: "London" },
        { value: "lis", label: "Lisbon" },
      ]}
    />
  );
}

export function CommandExample() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button onClick={() => setOpen(true)}>Open commands</Button>
      <Command
        open={open}
        onOpenChange={setOpen}
        title="Commands"
        searchLabel="Search commands"
        items={[
          { label: "View components", value: "/components" },
          { label: "View foundations", value: "/foundations" },
        ]}
        onValueChange={(value) => window.location.assign(value)}
      />
    </>
  );
}

export function CalendarExample() {
  return <Calendar locale="en-GB" defaultMonth="2026-12" defaultValue="2026-12-24" />;
}

export function DatePickerExample() {
  return (
    <DatePicker
      locale="en-GB"
      label="Due date"
      openLabel="Choose date"
      invalidLabel="Invalid date"
      defaultValue="2026-12-24"
    />
  );
}

export function DateRangePickerExample() {
  return (
    <DateRangePicker
      locale="en-GB"
      startLabel="Start"
      endLabel="End"
      openLabel="Choose dates"
      incompleteLabel="Select both dates"
      invalidLabel="Invalid range"
    />
  );
}

export function DataTableExample() {
  const records = [
    {
      id: "PAY-1041",
      status: "Succeeded",
      email: "mira@example.com",
      amount: 316,
    },
    {
      id: "PAY-1042",
      status: "Succeeded",
      email: "noah@example.com",
      amount: 242,
    },
    {
      id: "PAY-1043",
      status: "Pending",
      email: "lie@example.com",
      amount: 837,
    },
    {
      id: "PAY-1044",
      status: "Failed",
      email: "evan@example.com",
      amount: 721,
    },
    {
      id: "PAY-1045",
      status: "Succeeded",
      email: "jules@example.com",
      amount: 874,
    },
    { id: "PAY-1046", status: "Pending", email: "sam@example.com", amount: 96 },
    {
      id: "PAY-1047",
      status: "Succeeded",
      email: "ada@example.com",
      amount: 410,
    },
  ];
  const [query, setQuery] = useState("");
  const [page, setPage] = useState(0);
  const [sort, setSort] = useState<DataTableSort | null>(null);
  const [selected, setSelected] = useState<readonly string[]>([]);
  const [hidden, setHidden] = useState<string[]>([]);
  const currency = new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: "USD",
  });
  const matching = records.filter(({ email }) =>
    email.includes(query.trim().toLowerCase()),
  );
  const ordered =
    sort?.columnId === "email"
      ? matching.toSorted(
          (a, b) =>
            a.email.localeCompare(b.email) *
            (sort.direction === "ascending" ? 1 : -1),
        )
      : matching;
  const pageSize = 5;
  const lastPage = Math.max(0, Math.ceil(ordered.length / pageSize) - 1);
  const current = Math.min(page, lastPage);
  const rows = ordered.slice(current * pageSize, (current + 1) * pageSize);
  const selectedCount = matching.filter(({ id }) =>
    selected.includes(id),
  ).length;
  const columns: DataTableColumn<(typeof records)[number]>[] = [
    {
      id: "status",
      header: "Status",
      cell: (row) => (
        <Badge
          size="sm"
          intent={
            row.status === "Pending"
              ? "info"
              : row.status === "Failed"
                ? "error"
                : "success"
          }
        >
          {row.status}
        </Badge>
      ),
    },
    {
      id: "email",
      header: "Email",
      cell: (row) => row.email,
      sort: { value: (row) => row.email },
    },
    {
      id: "amount",
      header: "Amount",
      align: "end",
      tabularNums: true,
      cell: (row) => currency.format(row.amount),
    },
    {
      id: "actions",
      header: "Actions",
      align: "end",
      cell: (row) => (
        <CopyButton value={row.id} label={`Copy payment ID for ${row.email}`} />
      ),
    },
  ];
  return (
    <Stack gap="sm" style={{ inlineSize: "min(100%, 40rem)" }}>
      <Inline align="center" justify="space-between" gap="xs" wrap>
        <Input
          aria-label="Filter payments by email"
          placeholder="Filter emails…"
          value={query}
          onChange={(event) => {
            setQuery(event.currentTarget.value);
            setPage(0);
          }}
          style={{ inlineSize: "min(100%, 17.5rem)" }}
        />
        <DropdownMenu
          label="Columns"
          trigger={<span>Columns <span aria-hidden="true">▾</span></span>}
          items={columns
            .filter(({ id }) => id === "status" || id === "amount")
            .map(({ id, header }) => ({
              id,
              label: String(header),
              type: "checkbox",
              checked: !hidden.includes(id),
            }))}
          onSelect={(id) =>
            setHidden((value) =>
              value.includes(id)
                ? value.filter((key) => key !== id)
                : [...value, id],
            )
          }
        />
      </Inline>
      <DataTable
        caption="Recent payments"
        scrollLabel="Payments"
        data={rows}
        getRowId={(row) => row.id}
        columns={columns.filter(({ id }) => !hidden.includes(id))}
        selectable
        selectedRowIds={selected}
        onSelectedRowIdsChange={setSelected}
        getRowSelectionLabel={(row) => `Select payment for ${row.email}`}
        sort={sort}
        onSortChange={(next) => {
          setSort(next ?? null);
          setPage(0);
        }}
        emptyMessage="No matching payments."
        pagination={
          <Inline justify="space-between" align="center" gap="xs" wrap>
            <Text color="secondary" size="sm">
              {selectedCount} of {matching.length} selected
            </Text>
            <Inline gap="xs">
              <Button
                size="sm"
                variant="secondary"
                disabled={current === 0}
                onClick={() => setPage(current - 1)}
              >
                Previous
              </Button>
              <Button
                size="sm"
                variant="secondary"
                disabled={current === lastPage}
                onClick={() => setPage(current + 1)}
              >
                Next
              </Button>
            </Inline>
          </Inline>
        }
      />
    </Stack>
  );
}

export function DataTableFiltersExample() {
  return (
    <DataTable
      caption="Orders by city"
      scrollLabel="Orders"
      locale="tr-TR"
      columnChooser
      pinFirstColumn
      getRowId={(row) => row.id}
      data={[
        { id: "A1", city: "İstanbul", status: "Paid" },
        { id: "A2", city: "Isparta", status: "Pending" },
        { id: "A3", city: "Ankara", status: "Paid" },
      ]}
      columns={[
        { id: "id", header: "Order", cell: (row) => row.id, hideable: false },
        { id: "city", header: "City", cell: (row) => row.city, filter: { value: (row) => row.city } },
        { id: "status", header: "Status", cell: (row) => row.status, sort: { value: (row) => row.status } },
      ]}
    />
  );
}

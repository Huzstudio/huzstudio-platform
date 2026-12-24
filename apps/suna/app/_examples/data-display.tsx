"use client";
import { useState, type CSSProperties } from "react";
import Image from "next/image";
import {
  Avatar,
  Link,
  DropdownMenu,
  Inline,
  Stack,
  Spinner,
  AvatarGroup,
  Badge,
  Card,
  Button,
  Field,
  Input,
  PasswordInput,
  ScrollArea,
  SegmentedControl,
  Text,
  CodeBlock,
  CopyButton,
  DescriptionList,
  DescriptionListItem,
  List,
  ListItem,
  Statistic,
  Table,
  Tag,
  Timeline,
} from "@huzstudio/suna-ui";
import { CheckmarkCircleIcon, StarIcon } from "@huzstudio/suna-icons";

export function CardExample() {
  const [submitted, setSubmitted] = useState(false);

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        setSubmitted(true);
      }}
      style={{ inlineSize: "min(100%, 24rem)" }}
    >
      <Card
        dividedFooter
        header={
          <Stack gap="2xs">
            <Text as="h3" weight="semibold">
              Sign in to your workspace
            </Text>
            <Text color="secondary">Use your work email to continue.</Text>
          </Stack>
        }
        footer={
          <Stack gap="xs">
            <Button type="submit" fullWidth>
              Continue
            </Button>
            {submitted && (
              <Text role="status" color="secondary">
                The example form was submitted.
              </Text>
            )}
          </Stack>
        }
      >
        <Stack gap="sm">
          <Field label="Work email">
            <Input
              type="email"
              required
              placeholder="you@example.com"
              autoComplete="username"
            />
          </Field>
          <Field label="Password">
            <PasswordInput required autoComplete="current-password" />
          </Field>
        </Stack>
      </Card>
    </form>
  );
}

export function CardCompactExample() {
  return (
    <Card
      density="compact"
      dividedFooter
      style={{ inlineSize: "min(100%, 21rem)" }}
      header={
        <Stack gap="2xs">
          <Inline align="center" justify="space-between" gap="xs" wrap>
            <Text as="h3" weight="semibold">
              Scheduled reports
            </Text>
            <Badge intent="success">Active</Badge>
          </Inline>
          <Text color="secondary">Weekly snapshots of your workspace.</Text>
        </Stack>
      }
      footer={
        <Link href="/components/data-table/">Explore reporting tables</Link>
      }
    >
      <List>
        <ListItem>Run every Monday at 9:00 AM</ListItem>
        <ListItem>Send to workspace administrators</ListItem>
        <ListItem>Include activity and export totals</ListItem>
      </List>
    </Card>
  );
}

export function CardSpacingExample() {
  const [spacing, setSpacing] = useState<"16" | "20" | "24" | "32">("16");
  return (
    <Stack gap="sm" style={{ inlineSize: "min(100%, 24rem)" }}>
      <SegmentedControl
        name="card-spacing"
        legend="Card spacing"
        value={spacing}
        onValueChange={setSpacing}
        options={[
          { value: "16", label: "16 px" },
          { value: "20", label: "20 px" },
          { value: "24", label: "24 px" },
          { value: "32", label: "32 px" },
        ]}
      />
      <Card
        header={
          <Text as="h3" weight="semibold">
            Workspace activity
          </Text>
        }
        dividedFooter
        style={{ "--suna-card-spacing": spacing + "px" } as CSSProperties}
        footer={
          <Link href="/components/scroll-area/">Explore activity layouts</Link>
        }
      >
        <Text color="secondary">
          Weekly activity and recent changes appear here.
        </Text>
      </Card>
    </Stack>
  );
}

export function CardScrollableExample() {
  const [decision, setDecision] = useState<string>();
  return (
    <Card
      dividedFooter
      style={
        {
          inlineSize: "min(100%, 24rem)",
          "--suna-card-spacing": "1rem",
        } as CSSProperties
      }
      header={
        <Stack gap="2xs">
          <Text as="h3" weight="semibold">
            Workspace guidelines
          </Text>
          <Text color="secondary">Review the guidelines before joining.</Text>
        </Stack>
      }
      footer={
        <Inline justify="end" gap="xs" wrap>
          <Button
            size="sm"
            variant="secondary"
            onClick={() => setDecision("Declined")}
          >
            Decline
          </Button>
          <Button size="sm" onClick={() => setDecision("Accepted")}>
            Accept
          </Button>
        </Inline>
      }
    >
      <ScrollArea
        aria-label="Workspace guidelines"
        style={{
          maxBlockSize: "8rem",
          marginInline: "calc(-1 * var(--suna-card-spacing))",
          padding: "var(--suna-card-spacing)",
          borderBlockStart: "1px solid var(--suna-color-border-subtle)",
        }}
      >
        <Stack gap="sm">
          <Text>
            Keep project files in the appropriate workspace and share access
            with the teammates who need it.
          </Text>
          <Text>
            Check which projects are public before adding drafts, screenshots,
            or customer information.
          </Text>
          <Text>
            Use the project history to review changes and restore earlier
            versions when needed.
          </Text>
        </Stack>
      </ScrollArea>
      {decision && <Text role="status">{decision}</Text>}
    </Card>
  );
}

export function CardImageExample() {
  return (
    <Card
      dividedFooter
      style={{ inlineSize: "min(100%, 24rem)" }}
      media={
        <Image
          src="/examples/design-workshop.webp"
          unoptimized
          alt="A team meeting around a conference table"
          width={760}
          height={428}
        />
      }
      header={
        <Inline wrap align="center" justify="space-between" gap="xs">
          <Text as="h3" weight="semibold">
            Design systems workshop
          </Text>
          <Badge intent="info">Featured</Badge>
        </Inline>
      }
      footer={<Link href="/foundations/">Explore design foundations</Link>}
    >
      <Text color="secondary">
        Explore component APIs, accessibility, and patterns for building shared
        interfaces.
      </Text>
    </Card>
  );
}

export function BadgeExample() {
  return (
    <Inline gap="xs" wrap justify="center">
      <Badge variant="solid">Default</Badge>
      <Badge>Secondary</Badge>
      <Badge intent="error">Destructive</Badge>
      <Badge variant="outline">Outline</Badge>
      <Badge variant="ghost">Ghost</Badge>
    </Inline>
  );
}

export function BadgeIconsExample() {
  return (
    <Inline gap="xs" wrap justify="center">
      <Badge marker={<CheckmarkCircleIcon />}>Verified</Badge>
      <Badge variant="outline" trailingIcon={<StarIcon />}>
        Bookmarked
      </Badge>
    </Inline>
  );
}

export function BadgeLoadingExample() {
  return (
    <Inline gap="xs" wrap justify="center">
      <Badge intent="error" marker={<Spinner size="2xs" decorative />}>
        Deleting
      </Badge>
      <Badge trailingIcon={<Spinner size="2xs" decorative />}>Generating</Badge>
    </Inline>
  );
}

export function BadgeLinkExample() {
  return (
    <Link href="/components/link/">
      <Badge variant="solid">Open link ↗</Badge>
    </Link>
  );
}

export function BadgeColorsExample() {
  return (
    <Inline gap="xs" wrap justify="center">
      <Badge intent="info">Info</Badge>
      <Badge intent="success">Success</Badge>
      <Badge intent="warning">Warning</Badge>
      <Badge intent="error">Error</Badge>
    </Inline>
  );
}

export function AvatarExample() {
  const profile = {
    alt: "Demo profile",
    src: "/examples/avatar-portrait.webp",
    initials: "DP",
  };
  return (
    <Stack gap="md" align="center">
      <Inline gap="sm" align="center" wrap>
        <Avatar {...profile} size="sm" />
        <Avatar {...profile} status={{ label: "Online", tone: "success" }} />
        <Avatar alt="Alex Morgan" initials="AM" size="lg" />
      </Inline>
      <AvatarGroup
        aria-label="Workspace members"
        maxVisible={3}
        items={[
          { id: "demo-profile", ...profile },
          { id: "alex", alt: "Alex Morgan", initials: "AM" },
          { id: "jo", alt: "Jo Park", initials: "JP" },
          { id: "sam", alt: "Sam Rivera", initials: "SR" },
          { id: "ada", alt: "Ada Lee", initials: "AL" },
          { id: "jules", alt: "Jules Roy", initials: "JR" },
        ]}
      />
      <DropdownMenu
        label="Account menu"
        trigger={<Avatar {...profile} />}
        onSelect={(id) => {
          const destinations: Record<string, string> = {
            profile: "/components/avatar/",
            billing: "/components/payment-method/",
            settings: "/components/switch/",
          };
          window.location.assign(destinations[id]);
        }}
        items={[
          { id: "profile", label: "Profile" },
          { id: "billing", label: "Billing" },
          { id: "settings", label: "Settings" },
        ]}
      />
    </Stack>
  );
}

export function AvatarBadgeExample() {
  return (
    <Inline gap="sm" align="center">
      <Avatar
        alt="Alex Morgan"
        initials="AM"
        status={{ label: "Online", tone: "success" }}
      />
      <Avatar
        alt="Jo Park"
        initials="JP"
        status={{ label: "Verified", icon: <CheckmarkCircleIcon /> }}
      />
    </Inline>
  );
}

export function AvatarOverflowExample() {
  const members = [
    { id: "alex", alt: "Alex Morgan", initials: "AM" },
    { id: "jo", alt: "Jo Park", initials: "JP" },
    { id: "sam", alt: "Sam Rivera", initials: "SR" },
    { id: "ada", alt: "Ada Lee", initials: "AL" },
    { id: "jules", alt: "Jules Roy", initials: "JR" },
    { id: "kim", alt: "Kim Tran", initials: "KT" },
  ];
  return (
    <Inline gap="md" align="center">
      <AvatarGroup aria-label="Design team" items={members} maxVisible={3} />
      <AvatarGroup
        aria-label="Project team"
        items={members}
        maxVisible={3}
        overflowContent={() => "+"}
      />
    </Inline>
  );
}

export function TableExample() {
  const invoices = [
    ["INV001", "Paid", "Credit card", "$250.00"],
    ["INV002", "Pending", "PayPal", "$150.00"],
    ["INV003", "Unpaid", "Bank transfer", "$350.00"],
  ];
  return (
    <div style={{ inlineSize: "min(100%, 40rem)" }}>
      <Table scrollLabel="Recent invoices">
        <caption>A list of your recent invoices.</caption>
        <thead>
          <tr>
            <th scope="col">Invoice</th>
            <th scope="col">Status</th>
            <th scope="col">Method</th>
            <th scope="col" data-align="end">
              Amount
            </th>
          </tr>
        </thead>
        <tbody>
          {invoices.map(([invoice, status, method, amount]) => (
            <tr key={invoice}>
              <th scope="row">{invoice}</th>
              <td>{status}</td>
              <td>{method}</td>
              <td data-align="end" data-tabular-nums="">
                {amount}
              </td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr>
            <th scope="row" colSpan={3}>
              Total
            </th>
            <td data-align="end" data-tabular-nums="">
              $750.00
            </td>
          </tr>
        </tfoot>
      </Table>
    </div>
  );
}

export function TableActionsExample() {
  const [products, setProducts] = useState([
    { id: 1, name: "Wireless mouse", price: "$29.99" },
    { id: 2, name: "Mechanical keyboard", price: "$129.99" },
    { id: 3, name: "USB-C hub", price: "$49.99" },
  ]);

  return (
    <div style={{ inlineSize: "min(100%, 40rem)" }}>
      <Table scrollLabel="Products">
        <thead>
          <tr>
            <th scope="col">Product</th>
            <th scope="col" data-align="end">
              Price
            </th>
            <th scope="col" data-align="end">
              Actions
            </th>
          </tr>
        </thead>
        <tbody>
          {products.map((product) => (
            <tr key={product.id}>
              <th scope="row">{product.name}</th>
              <td data-align="end" data-tabular-nums="">
                {product.price}
              </td>
              <td data-align="end">
                <DropdownMenu
                  label={`Actions for ${product.name}`}
                  trigger={<span aria-hidden="true">•••</span>}
                  items={[
                    { id: "duplicate", label: "Duplicate" },
                    { id: "divider", type: "separator" },
                    { id: "remove", label: "Remove" },
                  ]}
                  onSelect={(id) =>
                    setProducts((current) =>
                      id === "remove"
                        ? current.filter((item) => item.id !== product.id)
                        : [
                            ...current,
                            {
                              ...product,
                              id:
                                Math.max(...current.map((item) => item.id)) + 1,
                              name: `${product.name} (copy)`,
                            },
                          ],
                    )
                  }
                />
              </td>
            </tr>
          ))}
        </tbody>
      </Table>
    </div>
  );
}

export function StatisticExample() {
  return (
    <Statistic label="New customers" value="248" description="Last 30 days" />
  );
}

export function AvatarGroupExample() {
  return (
    <AvatarGroup
      label="Members"
      items={[
        { id: "ada", alt: "Ada Lee", initials: "AL" },
        { id: "jo", alt: "Jo Park", initials: "JP" },
      ]}
    />
  );
}

export function DescriptionListExample() {
  return (
    <DescriptionList>
      <DescriptionListItem term="Plan">Team</DescriptionListItem>
      <DescriptionListItem term="Seats">5</DescriptionListItem>
    </DescriptionList>
  );
}

export function ListExample() {
  return (
    <List>
      <ListItem>Overview</ListItem>
      <ListItem>Activity</ListItem>
    </List>
  );
}

export function TagExample() {
  return (
    <>
      <Tag>Design</Tag>
      <Tag>Engineering</Tag>
    </>
  );
}

export function TimelineExample() {
  return (
    <Timeline
      label="History"
      items={[
        { id: "a", title: "Draft created", status: "success" },
        { id: "b", title: "Review requested", status: "current" },
      ]}
    />
  );
}

export function CodeBlockExample() {
  const code = [
    'import { Button } from "@huzstudio/suna-ui";',
    "",
    "export function SaveAction() {",
    '  return <Button type="submit">Save changes</Button>;',
    "}",
  ].join("\n");
  return (
    <CodeBlock
      code={code}
      filename="save-action.tsx"
      language="TSX"
      actions={<CopyButton value={code} label="Copy source" />}
      style={{ inlineSize: "min(100%, 34rem)" }}
    />
  );
}

export function CopyButtonExample() {
  return (
    <CopyButton
      value="Suna"
      label="Copy name"
      copiedMessage="Name copied"
      failureMessage="Copy failed"
      showStatus
    />
  );
}

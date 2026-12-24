"use client";
import Image from "next/image";
import {
  AspectRatio,
  Badge,
  Box,
  Card,
  Container,
  Grid,
  Inline,
  Link,
  ScrollArea,
  Separator,
  Spacer,
  Stack,
  Tag,
  Text,
} from "@huzstudio/suna-ui";

export function BoxExample() {
  return (
    <Box padding="md" surface="default">
      Content surface
    </Box>
  );
}

export function ContainerExample() {
  return (
    <Container>
      <Card>Page content</Card>
    </Container>
  );
}

export function StackExample() {
  return (
    <Card style={{ inlineSize: "min(100%, 21rem)" }}>
      <Stack gap="md" align="start">
        <Stack gap="2xs" align="start">
          <Badge>Draft</Badge>
          <Text weight="semibold">Monthly workspace report</Text>
          <Text color="secondary">
            A summary of activity, members, and exports.
          </Text>
        </Stack>
        <Link href="/components/card/">View report card</Link>
      </Stack>
    </Card>
  );
}

export function InlineExample() {
  return (
    <Inline gap="sm" wrap>
      <Tag>Design</Tag>
      <Tag>Product</Tag>
    </Inline>
  );
}

export function GridExample() {
  return (
    <Grid columns={2} gap="sm">
      <Card>First</Card>
      <Card>Second</Card>
    </Grid>
  );
}

export function SeparatorExample() {
  return (
    <Stack gap="sm">
      <Text>Account</Text>
      <Separator />
      <Text>Preferences</Text>
    </Stack>
  );
}

export function ScrollAreaExample() {
  return (
    <Card
      header={<Text weight="semibold">Recent activity</Text>}
      style={{ inlineSize: "min(100%, 24rem)" }}
    >
      <ScrollArea
        aria-label="Recent activity"
        style={{ maxBlockSize: "11rem" }}
      >
        <Stack gap="none" style={{ paddingInlineEnd: 12 }}>
          {[
            "Report published",
            "Workspace settings updated",
            "New teammate invited",
            "Monthly export completed",
            "Billing contact updated",
            "Project archived",
          ].map((event) => (
            <div
              key={event}
              style={{
                paddingBlock: 10,
                borderBlockEnd: "1px solid var(--suna-color-border-subtle)",
              }}
            >
              <Text>{event}</Text>
            </div>
          ))}
        </Stack>
      </ScrollArea>
    </Card>
  );
}

export function AspectRatioExample() {
  return (
    <AspectRatio
      ratio={16 / 9}
      style={{
        inlineSize: "min(100%, 26rem)",
        position: "relative",
        borderRadius: 12,
        overflow: "hidden",
      }}
    >
      <Image
        src="/examples/design-workshop.webp"
          unoptimized
        alt="A team meeting around a conference table"
        fill
        sizes="416px"
        style={{ objectFit: "cover" }}
      />
      <span
        style={{ position: "absolute", insetBlockEnd: 12, insetInlineEnd: 12 }}
      >
        <Badge variant="solid">16 × 9</Badge>
      </span>
    </AspectRatio>
  );
}

export function SpacerExample() {
  return (
    <Card style={{ inlineSize: "min(100%, 22rem)" }}>
      <Inline align="center" wrap={false}>
        <Text weight="semibold">Team workspace</Text>
        <Spacer axis="inline" minSize="0.75rem" />
        <Badge intent="success">Active</Badge>
      </Inline>
    </Card>
  );
}

export function SpacerVerticalExample() {
  return (
    <Card style={{ inlineSize: "min(100%, 20rem)" }}>
      <Stack gap="none" align="start" style={{ minBlockSize: 150 }}>
        <Text weight="semibold">Storage overview</Text>
        <Text color="secondary">8 GB of 20 GB used</Text>
        <Spacer axis="block" minSize="1rem" />
        <Link href="/components/progress/">View storage details</Link>
      </Stack>
    </Card>
  );
}

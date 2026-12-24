"use client";
import { Caption, Code, Emphasis, Heading, Stack, Strong, Text } from "@huzstudio/suna-ui";

export function TextExample() {
  return (
    <Stack gap="sm">
      <Text size="sm">Small text</Text>
      <Text>Body text</Text>
      <Text size="lg">Large text</Text>
    </Stack>
  );
}

export function HeadingExample() {
  return <Heading as="h3">Workspace settings</Heading>;
}

export function CaptionExample() {
  return <Caption>Updated five minutes ago</Caption>;
}

export function CodeExample() {
  return <Code>@huzstudio/suna-ui</Code>;
}

export function StrongExample() {
  return <Strong>Changes are permanent.</Strong>;
}

export function EmphasisExample() {
  return <Emphasis>Only workspace owners can edit this.</Emphasis>;
}

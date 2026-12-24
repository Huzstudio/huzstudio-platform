"use client";
import { Button, ButtonGroup, ButtonGroupItem, IconButton, Link, Toggle } from "@huzstudio/suna-ui";
import { ArrowRightIcon, SettingsIcon } from "@huzstudio/suna-icons";

export function ButtonExample() {
  return (
    <>
      <Button>Save changes</Button>
      <Button variant="secondary">Cancel</Button>
      <Button variant="outline">Preview</Button>
      <Button variant="ghost">Skip</Button>
      <Button variant="destructive">Delete</Button>
    </>
  );
}

export function ButtonIconsExample() {
  return (
    <>
      <Button variant="secondary" leadingIcon={<SettingsIcon />}>
        Settings
      </Button>
      <Button trailingIcon={<ArrowRightIcon />}>
        Continue
      </Button>
    </>
  );
}

export function IconButtonExample() {
  return <IconButton aria-label="Settings" icon={<SettingsIcon />} />;
}

export function LinkExample() {
  return <Link href="/components">Browse components</Link>;
}

export function ButtonGroupExample() {
  return (
    <ButtonGroup aria-label="History" wrap>
      <ButtonGroupItem>Undo</ButtonGroupItem>
      <ButtonGroupItem>Redo</ButtonGroupItem>
    </ButtonGroup>
  );
}

export function ToggleExample() {
  return <Toggle>Bold</Toggle>;
}

export function ButtonSizesExample() {
  return (
    <>
      {(["sm", "md", "lg", "xl"] as const).map((size) => (
        <Button key={size} size={size}>
          {size}
        </Button>
      ))}
    </>
  );
}

export function ButtonStatesExample() {
  return (
    <>
      <Button loading>Saving</Button>
      <Button disabled>Disabled</Button>
    </>
  );
}

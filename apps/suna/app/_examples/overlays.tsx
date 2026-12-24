"use client";
import { useState } from "react";
import {
  AlertDialog,
  Button,
  ContextMenu,
  Dialog,
  Drawer,
  DropdownMenu,
  HoverCard,
  Link,
  Popover,
  Tooltip,
} from "@huzstudio/suna-ui";

export function DialogExample() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button onClick={() => setOpen(true)}>Open dialog</Button>
      <Dialog open={open} onOpenChange={setOpen} title="Team settings" closeLabel="Close">
        Manage workspace preferences.
      </Dialog>
    </>
  );
}

export function AlertDialogExample() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button onClick={() => setOpen(true)}>Reset filters</Button>
      <AlertDialog
        open={open}
        onOpenChange={setOpen}
        title="Reset filters?"
        description="All selected filters will be cleared."
        confirmLabel="Reset"
        cancelLabel="Cancel"
        onConfirm={() => setOpen(false)}
      />
    </>
  );
}

export function DrawerExample() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button onClick={() => setOpen(true)}>View details</Button>
      <Drawer open={open} onOpenChange={setOpen} title="Plan details" closeLabel="Close">
        Includes five seats.
      </Drawer>
    </>
  );
}

export function PopoverExample() {
  return (
    <Popover title="Billing cycle" trigger={<Button>View cycle</Button>}>
      Renews on the first day of each month.
    </Popover>
  );
}

export function TooltipExample() {
  return (
    <Tooltip content="Add to favorites">
      <Button>Favorite</Button>
    </Tooltip>
  );
}

export function TooltipPlacementExample() {
  return (
    <>
      <Tooltip placement="top" content="Top">
        <Button variant="outline">Top</Button>
      </Tooltip>
      <Tooltip placement="right" content="Right">
        <Button variant="outline">Right</Button>
      </Tooltip>
      <Tooltip placement="bottom" content="Bottom">
        <Button variant="outline">Bottom</Button>
      </Tooltip>
      <Tooltip placement="left" content="Left">
        <Button variant="outline">Left</Button>
      </Tooltip>
    </>
  );
}

export function DropdownMenuExample() {
  const [choice, setChoice] = useState("Actions");
  return (
    <DropdownMenu
      label="Actions"
      trigger={choice}
      items={[
        { id: "Edit", label: "Edit" },
        { id: "Duplicate", label: "Duplicate" },
      ]}
      onSelect={setChoice}
    />
  );
}

export function ContextMenuExample() {
  const [choice, setChoice] = useState("Right-click here");
  return (
    <ContextMenu
      label="Document actions"
      trigger={choice}
      items={[
        { id: "Copy", label: "Copy" },
        { id: "Rename", label: "Rename" },
      ]}
      onSelect={setChoice}
    />
  );
}

export function HoverCardExample() {
  return (
    <HoverCard trigger={<Link href="/components">Suna UI</Link>}>
      Explore the React component catalog.
    </HoverCard>
  );
}

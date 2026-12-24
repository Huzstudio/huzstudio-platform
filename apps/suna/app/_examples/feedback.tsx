"use client";
import { useRef, useState } from "react";
import { createPortal } from "react-dom";
import {
  Button,
  Card,
  Inline,
  Stack,
  Alert,
  Banner,
  EmptyState,
  ErrorState,
  Progress,
  Result,
  Skeleton,
  Spinner,
  Toast,
} from "@huzstudio/suna-ui";
import {
  CheckmarkCircleIcon,
  InformationCircleIcon,
  WarningIcon,
} from "@huzstudio/suna-icons";

export function AlertExample() {
  return (
    <Stack gap="sm" style={{ inlineSize: "min(100%, 26rem)" }}>
      <Alert leadingIcon={<CheckmarkCircleIcon />} title="Export complete">
        Your report is ready to download.
      </Alert>
      <Alert
        variant="error"
        leadingIcon={<WarningIcon />}
        title="Could not sync changes"
      >
        Check your connection and try again.
      </Alert>
    </Stack>
  );
}

export function ToastExample() {
  const [notifications, setNotifications] = useState<
    { id: number; pending: boolean; leaving?: boolean }[]
  >([]);
  const nextId = useRef(0);

  async function createEvent() {
    const id = nextId.current++;
    setNotifications((items) => [...items, { id, pending: true }].slice(-3));
    await new Promise((resolve) => setTimeout(resolve, 900));
    setNotifications((items) =>
      items.map((item) =>
        item.id === id ? { ...item, pending: false } : item,
      ),
    );
  }

  function remove(id: number) {
    setNotifications((items) => items.filter((item) => item.id !== id));
  }

  function dismiss(id: number) {
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      remove(id);
      return;
    }
    setNotifications((items) =>
      items.map((item) => (item.id === id ? { ...item, leaving: true } : item)),
    );
  }

  return (
    <>
      <Button variant="secondary" onClick={createEvent}>
        Create event
      </Button>
      {notifications.length > 0 &&
        createPortal(
          <div className="toast-demo-stack">
            {notifications.map(({ id, pending, leaving }) => (
              <Toast
                key={id}
                data-leaving={leaving || undefined}
                onAnimationEnd={(event) => {
                  if (leaving && event.target === event.currentTarget) remove(id);
                }}
                leadingIcon={
                  pending ? <Spinner size="xs" decorative /> : <CheckmarkCircleIcon />
                }
                dismiss={{
                  label: "Dismiss notification",
                  onDismiss: () => dismiss(id),
                }}
              >
                {pending ? "Creating event…" : "Event created."}
              </Toast>
            ))}
          </div>,
          document.body,
        )}
    </>
  );
}

export function ProgressExample() {
  return (
    <Stack gap="md" style={{ inlineSize: "min(100%, 24rem)" }}>
      <Progress aria-label="Import progress" value={66} />
      <Progress label="Upload progress" value={56} />
    </Stack>
  );
}

export function SpinnerExample() {
  return <Spinner label="Loading reports" />;
}

export function SkeletonExample() {
  return (
    <Inline
      align="center"
      gap="sm"
      wrap={false}
      style={{ inlineSize: "min(100%, 20rem)" }}
    >
      <Skeleton variant="avatar" style={{ flex: "none" }} />
      <Stack gap="xs" style={{ flex: 1 }}>
        <Skeleton />
        <Skeleton style={{ inlineSize: "75%" }} />
      </Stack>
    </Inline>
  );
}

export function SkeletonAvatarExample() {
  return (
    <Inline
      gap="xs"
      align="center"
      wrap={false}
      style={{ inlineSize: "min(100%, 15rem)" }}
    >
      <Skeleton
        variant="avatar"
        style={{ flex: "none", inlineSize: 36, blockSize: 36 }}
      />
      <Stack gap="2xs" style={{ flex: 1 }}>
        <Skeleton size="sm" />
        <Skeleton size="sm" style={{ inlineSize: "65%" }} />
      </Stack>
    </Inline>
  );
}

export function SkeletonCardExample() {
  return (
    <Card
      style={{ inlineSize: "min(100%, 21rem)" }}
      header={
        <Stack gap="2xs">
          <Skeleton style={{ inlineSize: "65%" }} />
          <Skeleton size="sm" style={{ inlineSize: "45%" }} />
        </Stack>
      }
    >
      <Skeleton
        variant="card"
        style={{ aspectRatio: "16 / 9", blockSize: "auto" }}
      />
    </Card>
  );
}

export function SkeletonTextExample() {
  return (
    <Stack gap="xs" style={{ inlineSize: "min(100%, 20rem)" }}>
      <Skeleton />
      <Skeleton />
      <Skeleton style={{ inlineSize: "74%" }} />
    </Stack>
  );
}

export function SkeletonFormExample() {
  return (
    <Stack gap="md" style={{ inlineSize: "min(100%, 20rem)" }}>
      <Stack gap="xs">
        <Skeleton size="sm" style={{ inlineSize: "25%" }} />
        <Skeleton variant="control" />
      </Stack>
      <Stack gap="xs">
        <Skeleton size="sm" style={{ inlineSize: "33%" }} />
        <Skeleton variant="control" />
      </Stack>
      <Skeleton variant="control" style={{ inlineSize: "35%" }} />
    </Stack>
  );
}

export function SkeletonTableExample() {
  return (
    <div
      style={{
        display: "grid",
        gridTemplateColumns: "2fr 1fr 1fr",
        gap: "8px 12px",
        inlineSize: "min(100%, 24rem)",
      }}
    >
      {Array.from({ length: 15 }, (_, index) => (
        <Skeleton key={index} size="sm" />
      ))}
    </div>
  );
}

export function EmptyStateExample() {
  return (
    <EmptyState
      title="No reports yet"
      description="Create a report to see it here."
    />
  );
}

export function ErrorStateExample() {
  const [status, setStatus] = useState<"error" | "loading" | "ready">("error");

  async function retry() {
    setStatus("loading");
    await new Promise((resolve) => setTimeout(resolve, 650));
    setStatus("ready");
  }

  return (
    <div style={{ inlineSize: "min(100%, 24rem)" }}>
      {status === "ready" ? (
        <Card
          header="Reports are available"
          footer={
            <Button
              size="sm"
              variant="secondary"
              onClick={() => setStatus("error")}
            >
              Reset example
            </Button>
          }
        >
          <span role="status">Your workspace reports loaded successfully.</span>
        </Card>
      ) : (
        <ErrorState
          icon={<WarningIcon />}
          title="Couldn’t load reports"
          description="Check your connection, then retry to load your workspace reports."
          retry={
            <Button
              size="sm"
              variant="secondary"
              loading={status === "loading"}
              onClick={retry}
            >
              Try again
            </Button>
          }
        />
      )}
    </div>
  );
}

export function BannerExample() {
  return (
    <Banner leadingIcon={<InformationCircleIcon />}>
      Scheduled maintenance starts at 21:00 UTC.
    </Banner>
  );
}

export function ResultExample() {
  return (
    <Result
      icon={<CheckmarkCircleIcon />}
      title="Invitation sent"
      summary="Your teammate can now join the workspace."
    />
  );
}

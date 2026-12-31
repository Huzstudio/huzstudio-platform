"use client";
import { useState, type ReactNode } from "react";
import { Button, Tabs } from "@huzstudio/suna-ui";
import {
  ExpandIcon,
  ContractIcon,
  DesktopIcon,
  PhonePortraitIcon,
} from "@huzstudio/suna-icons";
import { useExpandedPreview } from "../../.suna-source/packages/suna-blocks/gallery/use-expanded-preview";
import styles from "./preview.module.css";

export function Preview({ children }: { children: ReactNode }) {
  const [mobile, setMobile] = useState(false);
  const { container, expanded, toggleExpanded } = useExpandedPreview();
  const Expand = expanded ? ContractIcon : ExpandIcon;
  const Device = mobile ? DesktopIcon : PhonePortraitIcon;
  return (
    <div ref={container} className={styles.preview} data-expanded={expanded}>
      <div className={styles.tools}>
        <Button
          size="sm"
          variant="outline"
          leadingIcon={<Device size={16} />}
          onClick={() => setMobile(!mobile)}
        >
          {mobile ? "Full width" : "Mobile preview"}
        </Button>
        <Button
          size="sm"
          variant="outline"
          leadingIcon={<Expand size={16} />}
          onClick={toggleExpanded}
        >
          {expanded ? "Exit full screen" : "Full screen"}
        </Button>
      </div>
      <div className={styles.stage} data-mobile={mobile}>
        {children}
      </div>
    </div>
  );
}

export function SourceTabs({
  react,
  css,
  setup,
}: {
  react: ReactNode;
  css: ReactNode;
  setup: ReactNode;
}) {
  return (
    <Tabs
      className={styles.source}
      label="Block source and setup"
      tabs={[
        { value: "react", label: "React", panel: react },
        { value: "css", label: "CSS", panel: css },
        { value: "setup", label: "Setup", panel: setup },
      ]}
    />
  );
}

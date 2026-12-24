"use client";
import { useEffect, useState } from "react";
import { CheckmarkIcon, CopyIcon, ArrowRightIcon } from "@huzstudio/suna-icons";
import { Button, Text } from "@huzstudio/suna-ui";
import { slug } from "./navigation";

export function Contents({ titles }: { titles: string[] }) {
  const [active, setActive] = useState("");
  useEffect(() => {
    const sections = titles.map((t) => document.getElementById(slug(t)));
    function update() {
      const last = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
      const found = sections.filter((s) => s && s.getBoundingClientRect().top <= 145).at(-1);
      setActive((last ? sections.at(-1) : found)?.id ?? "");
    }
    update();
    window.addEventListener("scroll", update, { passive: true });
    return () => window.removeEventListener("scroll", update);
  }, [titles]);
  return (
    <nav className="contents" aria-label="On this page">
      <strong>On this page</strong>
      {titles.map((t) => (
        <a
          key={t}
          href={"#" + slug(t)}
          aria-current={(active || slug(titles[0])) === slug(t) ? "location" : undefined}
        >
          {t}
        </a>
      ))}
    </nav>
  );
}

export function CopySnippetButton({ code }: { code: string }) {
  const [message, setMessage] = useState("");
  useEffect(() => {
    if (message) {
      const timer = setTimeout(() => setMessage(""), 2200);
      return () => clearTimeout(timer);
    }
  }, [message]);
  return (
    <>
      <button
        aria-label="Copy code"
        onClick={async () => {
          try {
            await navigator.clipboard.writeText(code);
            setMessage("Copied");
          } catch {
            setMessage("Select code to copy");
          }
        }}
      >
        {message === "Copied" ? <CheckmarkIcon size={17} /> : <CopyIcon size={17} />}
      </button>
      <span className="snippet-status" role="status">{message}</span>
    </>
  );
}
export function FirstButton() {
  const [count, setCount] = useState(0);
  return (
    <div className="preview first-button-preview">
      <Button trailingIcon={<ArrowRightIcon />} onClick={() => setCount((n) => n + 1)}>
        Example button
      </Button>
      <Text role="status" color="secondary">
        {count > 0 && `Clicked ${count} ${count === 1 ? "time" : "times"}`}
      </Text>
    </div>
  );
}

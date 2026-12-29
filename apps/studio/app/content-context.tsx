"use client";
import { createContext, useContext } from "react";
import type { StudioContent } from "./defaults";
type Shared = Pick<
  StudioContent,
  "site" | "images" | "links" | "menu" | "pages" | "discovery"
>;
const Context = createContext<Shared | null>(null);
export function ContentProvider({
  value,
  children,
}: {
  value: Shared;
  children: React.ReactNode;
}) {
  return <Context.Provider value={value}>{children}</Context.Provider>;
}
export function useContent() {
  const data = useContext(Context);
  if (!data) throw Error("Missing studio content");
  return data;
}

import type { NextConfig } from "next";

export default {
  poweredByHeader: false,
  devIndicators: false,
  output: "export",
  trailingSlash: true,
  turbopack: { root: process.cwd() },
} satisfies NextConfig;

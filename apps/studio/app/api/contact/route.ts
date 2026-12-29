export async function POST(request: Request) {
  const origin = process.env.STUDIO_CONTENT_ORIGIN;
  if (!origin) return new Response(null, { status: 503 });
  if (
    request.headers.get("content-type")?.split(";")[0] !== "application/json" ||
    request.headers.get("sec-fetch-site") === "cross-site"
  )
    return new Response(null, { status: 400 });
  const size = Number(request.headers.get("content-length"));
  if (!Number.isSafeInteger(size) || size <= 0 || size > 16384)
    return new Response(null, { status: 413 });
  try {
    const result = await fetch(new URL("/admin/v1/studio/contact", origin), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: await request.arrayBuffer(),
      redirect: "error",
      signal: AbortSignal.timeout(8000),
      cache: "no-store",
    });
    return new Response(null, {
      status: [204, 400, 429].includes(result.status) ? result.status : 503,
    });
  } catch {
    return new Response(null, { status: 503 });
  }
}

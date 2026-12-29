export function GET(request: Request) {
  const country = request.headers.get("cf-ipcountry");
  const destination = country === "RU" ? "/ru" : "/en";
  const query = new URL(request.url).search;

  return new Response(null, {
    status: 307,
    headers: {
      Location: destination + query,
      "Cache-Control": "private, no-store",
      Vary: "CF-IPCountry",
    },
  });
}

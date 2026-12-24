// Loop Blast: serves a WebGL build on this computer, for a check before the itch.io upload (Module 50), or on the local
// network so a phone on the same Wi-Fi can open it (Module 50 device fixes). Every .br and .gz file comes with
// "Content-Encoding: br" or "gzip" and the Content-Type of the file inside it, as a host like itch.io sends them; the
// mapping is the one Unity 6000.3's own local server (WebGLSupport/BuildTools/SimpleWebServer.exe) uses: .wasm
// application/wasm, .js application/javascript, .data application/octet-stream.
//
// Run from the project root (Deno, no other dependency; nothing is written):
//   Release build, this computer only (the default):
//     deno run --allow-net=127.0.0.1:8000 --allow-read=Builds Tools/Serve/serve-webgl.ts
//     then open http://127.0.0.1:8000 in a private window (any browser, Firefox too: gzip works over plain http).
//   Release build on the local network:
//     deno run --allow-net=0.0.0.0:8000 --allow-read=Builds --allow-sys=networkInterfaces Tools/Serve/serve-webgl.ts --lan
//   Test build (Loop Blast > Build > WebGL Test) on the local network:
//     deno run --allow-net=0.0.0.0:8000 --allow-read=Builds --allow-sys=networkInterfaces Tools/Serve/serve-webgl.ts --test --lan
//     For either one, open one of the printed http://<address>:8000 addresses on the phone. Windows may ask once to let
//     Deno through the firewall: allow it on private networks only. Both builds are gzip (D94), which phones accept over
//     plain http. An older Brotli build (.br files) is still served, but browsers may refuse it over plain http.
// Options: --test serves Builds/WebGL-Test instead of Builds/WebGL-Release; --lan listens on every network interface
// instead of this computer only. Stop with Ctrl+C.

const LOCAL_HOSTNAME = "127.0.0.1";
const LAN_HOSTNAME = "0.0.0.0";
const PORT = 8000;
const RELEASE_FOLDER = "Builds/WebGL-Release";
const TEST_FOLDER = "Builds/WebGL-Test";
const INDEX_FILE = "index.html";
const TEST_OPTION = "--test";
const LAN_OPTION = "--lan";

const isTest = Deno.args.includes(TEST_OPTION);
const isLan = Deno.args.includes(LAN_OPTION);
const unknown = Deno.args.filter((arg) => arg !== TEST_OPTION && arg !== LAN_OPTION);
if (unknown.length > 0) {
  console.error(`Unknown option ${unknown.join(" ")}. Options: ${TEST_OPTION}, ${LAN_OPTION}.`);
  Deno.exit(1);
}

const BUILD_FOLDER = isTest ? TEST_FOLDER : RELEASE_FOLDER;
const HOSTNAME = isLan ? LAN_HOSTNAME : LOCAL_HOSTNAME;

// Content-Type by extension of the file as it is before compression.
const CONTENT_TYPES: Record<string, string> = {
  ".html": "text/html; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".js": "application/javascript",
  ".json": "application/json",
  ".wasm": "application/wasm",
  ".data": "application/octet-stream",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".svg": "image/svg+xml",
  ".ico": "image/x-icon",
};

const DEFAULT_TYPE = "application/octet-stream";

// Compressed extension -> Content-Encoding.
const ENCODINGS: Record<string, string> = {
  ".br": "br",
  ".gz": "gzip",
};

function extensionOf(name: string): string {
  const dot = name.lastIndexOf(".");
  return dot < 0 ? "" : name.substring(dot).toLowerCase();
}

// The headers for a file name: Content-Encoding for .br and .gz, and the Content-Type of the file inside.
function headersFor(name: string, size: number): Headers {
  const headers = new Headers();
  let inner = name;
  const encoding = ENCODINGS[extensionOf(name)];
  if (encoding) {
    headers.set("Content-Encoding", encoding);
    inner = name.substring(0, name.length - extensionOf(name).length);
  }

  headers.set("Content-Type", CONTENT_TYPES[extensionOf(inner)] ?? DEFAULT_TYPE);
  headers.set("Content-Length", String(size));
  // Always the newest build on this computer; the game's own data caching still works in the browser.
  headers.set("Cache-Control", "no-store");
  return headers;
}

// The file under the build folder for a URL path, or null when the path tries to leave it.
function fileFor(urlPath: string): string | null {
  const decoded = decodeURIComponent(urlPath);
  const parts = decoded.split("/").filter((part) => part.length > 0);
  if (parts.some((part) => part === ".." || part.includes("\\"))) {
    return null;
  }

  return parts.length === 0 ? `${BUILD_FOLDER}/${INDEX_FILE}` : `${BUILD_FOLDER}/${parts.join("/")}`;
}

async function handle(request: Request): Promise<Response> {
  if (request.method !== "GET" && request.method !== "HEAD") {
    return new Response("Method not allowed", { status: 405 });
  }

  const file = fileFor(new URL(request.url).pathname);
  if (file === null) {
    return new Response("Forbidden", { status: 403 });
  }

  try {
    const info = await Deno.stat(file);
    const path = info.isDirectory ? `${file}/${INDEX_FILE}` : file;
    const body = await Deno.readFile(path);
    const headers = headersFor(path, body.byteLength);
    return new Response(request.method === "HEAD" ? null : body, { status: 200, headers });
  } catch (error) {
    if (error instanceof Deno.errors.NotFound) {
      return new Response("Not found", { status: 404 });
    }

    throw error;
  }
}

// The addresses a phone on the same network can use: every IPv4 address of this computer except loopback.
function lanAddresses(): string[] {
  return Deno.networkInterfaces()
    .filter((network) => network.family === "IPv4" && !network.address.startsWith("127."))
    .map((network) => `http://${network.address}:${PORT}`);
}

try {
  await Deno.stat(`${BUILD_FOLDER}/${INDEX_FILE}`);
} catch {
  const command = isTest ? "Loop Blast > Build > WebGL Test" : "Loop Blast > Build > WebGL Release";
  console.error(`${BUILD_FOLDER}/${INDEX_FILE} not found. Run ${command} first, and run this script from the project root.`);
  Deno.exit(1);
}

if (isLan) {
  const addresses = lanAddresses();
  console.log(`Serving ${BUILD_FOLDER} on the local network (Ctrl+C to stop). Open on a phone on the same Wi-Fi:`);
  for (const address of addresses) {
    console.log(`  ${address}`);
  }

  if (addresses.length === 0) {
    console.log("  (no network address found; is this computer on Wi-Fi or Ethernet?)");
  }
} else {
  console.log(`Serving ${BUILD_FOLDER} at http://${HOSTNAME}:${PORT} (Ctrl+C to stop).`);
}

Deno.serve({ hostname: HOSTNAME, port: PORT, onListen: () => {} }, handle);

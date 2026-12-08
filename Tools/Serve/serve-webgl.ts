// Loop Blast: serves the release WebGL build (Builds/WebGL-Release) on this computer, for a check before the
// itch.io upload (Module 50). The build is Brotli-compressed with the decompression fallback off, so every .br
// file must come with "Content-Encoding: br" and the Content-Type of the file inside it, as a host like itch.io
// sends them; the mapping is the one Unity 6000.3's own local server (WebGLSupport/BuildTools/SimpleWebServer.exe)
// uses: .wasm.br application/wasm, .js.br application/javascript, .data.br application/octet-stream.
//
// Run from the project root (Deno, no other dependency; nothing is written):
//   deno run --allow-net=127.0.0.1:8000 --allow-read=Builds/WebGL-Release Tools/Serve/serve-webgl.ts
// then open http://127.0.0.1:8000 in a private window (Chrome or Edge; Firefox may refuse Brotli over plain http).
// Stop with Ctrl+C.

const HOSTNAME = "127.0.0.1";
const PORT = 8000;
const BUILD_FOLDER = "Builds/WebGL-Release";
const INDEX_FILE = "index.html";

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

try {
  await Deno.stat(`${BUILD_FOLDER}/${INDEX_FILE}`);
} catch {
  console.error(`${BUILD_FOLDER}/${INDEX_FILE} not found. Run Loop Blast > Build > WebGL Release first, and run this script from the project root.`);
  Deno.exit(1);
}

console.log(`Serving ${BUILD_FOLDER} at http://${HOSTNAME}:${PORT} (Ctrl+C to stop).`);
Deno.serve({ hostname: HOSTNAME, port: PORT, onListen: () => {} }, handle);

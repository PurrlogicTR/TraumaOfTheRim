// Renders workshop/src/<name>.html to workshop/img/<name>.png, 640 px wide, at 1x.
//
//   NODE_PATH=<folder that contains playwright-core> node workshop/render.cjs [name ...]
//
// With no name it renders every page in workshop/src plus the variants listed in src/renders.json
// (one template page, several images: {"out-name": {"page": "bar", "query": "word=FAQ"}}). Pages are served from the repo root over a local
// http server (so the real textures under Textures/ load without file:// restrictions). The fonts are
// open fonts fetched once into workshop/.fonts (gitignored); nothing from them is redistributed.
const http = require("http");
const https = require("https");
const fs = require("fs");
const path = require("path");
const { chromium } = require("playwright-core");
let sharp = null;
try { sharp = require("sharp"); } catch (e) { /* optional */ }

const root = path.resolve(__dirname, "..");
const fontDir = path.join(__dirname, ".fonts");
const FONTS = {
  "Bevan-Regular.ttf": "ofl/bevan/Bevan-Regular.ttf",
  "CourierPrime-Bold.ttf": "ofl/courierprime/CourierPrime-Bold.ttf",
  "AtkinsonHyperlegible-Regular.ttf": "ofl/atkinsonhyperlegible/AtkinsonHyperlegible-Regular.ttf",
  "AtkinsonHyperlegible-Bold.ttf": "ofl/atkinsonhyperlegible/AtkinsonHyperlegible-Bold.ttf",
};
const TYPES = { ".html": "text/html", ".css": "text/css", ".js": "text/javascript", ".png": "image/png", ".ttf": "font/ttf", ".xml": "text/xml" };

function download(url, file) {
  return new Promise((ok, ko) => https.get(url, res => {
    if (res.statusCode !== 200) { res.resume(); return ko(new Error(url + " -> " + res.statusCode)); }
    res.pipe(fs.createWriteStream(file)).on("finish", ok).on("error", ko);
  }).on("error", ko));
}

async function ensureFonts() {
  fs.mkdirSync(fontDir, { recursive: true });
  for (const [name, remote] of Object.entries(FONTS)) {
    const file = path.join(fontDir, name);
    if (!fs.existsSync(file)) await download("https://raw.githubusercontent.com/google/fonts/main/" + remote, file);
  }
}

(async () => {
  await ensureFonts();
  const src = path.join(__dirname, "src");
  const out = path.join(__dirname, "img");
  fs.mkdirSync(out, { recursive: true });
  const wanted = process.argv.slice(2);
  const manifest = fs.existsSync(path.join(src, "renders.json")) ? JSON.parse(fs.readFileSync(path.join(src, "renders.json"), "utf8")) : {};
  const templates = new Set(Object.values(manifest).map(v => v.page));
  const jobs = fs.readdirSync(src).filter(f => f.endsWith(".html")).map(f => f.slice(0, -5)).filter(n => !templates.has(n)).map(n => ({ out: n, page: n, query: "" }))
    .concat(Object.entries(manifest).map(([out, v]) => ({ out, page: v.page, query: v.query || "" })))
    .filter(j => !wanted.length || wanted.includes(j.out));
  if (!jobs.length) throw new Error("no page to render");

  const server = http.createServer((req, res) => {
    const file = path.join(root, decodeURIComponent(req.url.split("?")[0]));
    if (!file.startsWith(root) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); return res.end(); }
    res.writeHead(200, { "Content-Type": TYPES[path.extname(file)] || "application/octet-stream" });
    fs.createReadStream(file).pipe(res);
  }).listen(0, "127.0.0.1");
  await new Promise(r => server.once("listening", r));
  const port = server.address().port;

  const browser = await chromium.launch(process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {});
  try {
    for (const job of jobs) {
      const name = job.out;
      const page = await browser.newPage({ viewport: { width: 640, height: 400 }, deviceScaleFactor: 1 });
      await page.goto(`http://127.0.0.1:${port}/workshop/src/${job.page}.html${job.query ? "?" + job.query : ""}`);
      await page.waitForFunction(() => window.__ready || window.__error, null, { timeout: 30000 });
      const error = await page.evaluate(() => window.__error);
      if (error) throw new Error(name + ": " + error);
      const target = page.locator("#sheet, #bar").first();
      const file = path.join(out, name + ".png");
      await target.screenshot({ path: file, omitBackground: name.startsWith("bar-") });
      // Textured pages compress poorly as truecolor: shrink to a palette when sharp is installed (optional)
      if (sharp) {
        const packed = await sharp(file).png({ palette: true, quality: 92, effort: 10, dither: 0.8 }).toBuffer();
        if (packed.length < fs.statSync(file).size) fs.writeFileSync(file, packed);
      }
      const box = await target.boundingBox();
      console.log(`${name}.png  ${Math.round(box.width)}x${Math.round(box.height)}  ${fs.statSync(file).size} bytes`);
      await page.close();
    }
  } finally {
    await browser.close();
    server.close();
  }
})().catch(e => { console.error(e); process.exit(1); });

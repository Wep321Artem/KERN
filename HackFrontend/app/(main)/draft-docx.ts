import JSZip from "jszip";

export type DocxPaper = { width: number; height: number; top: number; right: number; bottom: number; left: number };

type Format = { halfPoints: number; bold: boolean; italic: boolean; underline: boolean; spacing: number };
type ImagePart = { id: string; name: string; bytes: Uint8Array; ext: string };

const font = "Times New Roman";

export async function downloadDocx(fileName: string, html: string, paper: DocxPaper, fontPx: number) {
  const blob = await buildDocx(html, paper, fontPx);
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = /\.docx$/i.test(fileName) ? fileName : `${fileName || "Черновик"}.docx`;
  document.body.append(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(link.href);
}

export async function buildDocx(html: string, paper: DocxPaper, fontPx: number) {
  const root = new DOMParser().parseFromString(html, "text/html").body;
  if (!root) throw new Error("empty");
  const images: ImagePart[] = [];
  const body = await blocksOf(root, images, Math.max(12, Math.round(fontPx * 1.5)));
  const zip = new JSZip();
  zip.file("[Content_Types].xml", contentTypes(images));
  zip.folder("_rels")?.file(".rels", `<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>`);
  const word = zip.folder("word");
  word?.file("document.xml", documentXml(body, paper));
  if (images.length) {
    const rels = images.map((image) => `<Relationship Id="${image.id}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/${image.name}"/>`).join("");
    word?.folder("_rels")?.file("document.xml.rels", `<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">${rels}</Relationships>`);
    const media = word?.folder("media");
    for (const image of images) media?.file(image.name, image.bytes);
  }
  return zip.generateAsync({ type: "blob", mimeType: "application/vnd.openxmlformats-officedocument.wordprocessingml.document" });
}

async function blocksOf(root: Element, images: ImagePart[], halfPoints: number) {
  let xml = "";
  for (const child of [...root.childNodes]) {
    if (child.nodeType === Node.TEXT_NODE && !(child.textContent ?? "").trim()) continue;
    if (!(child instanceof Element)) continue;
    xml += await blockXml(child, images, halfPoints);
  }
  return xml || `<w:p/>`;
}

async function blockXml(element: Element, images: ImagePart[], halfPoints: number): Promise<string> {
  const name = element.localName;
  if (element.getAttribute("data-page-break") === "true") return `<w:p><w:r><w:br w:type="page"/></w:r></w:p>`;
  if (name === "table") return tableXml(element, images, halfPoints);
  if (name === "div" || name === "section" || name === "article") {
    const blocks = [...element.children].filter((child) => isBlock(child));
    if (blocks.length) return blocksOf(element, images, halfPoints);
  }
  if (name === "ul" || name === "ol") {
    let xml = "";
    for (const item of [...element.children]) xml += await blockXml(item, images, halfPoints);
    return xml;
  }
  return paragraphXml(element, images, halfPoints);
}

function isBlock(element: Element) {
  return ["p", "div", "table", "ul", "ol", "li", "h1", "h2", "h3", "h4", "section", "article", "blockquote"].includes(element.localName);
}

async function paragraphXml(element: Element, images: ImagePart[], baseSize: number) {
  const style = element.getAttribute("style") ?? "";
  const rules = declarations(style);
  const size = fontHalfPoints(rules.get("font-size"), baseSize);
  const spacing = letterSpacing(rules.get("letter-spacing"), size);
  const format: Format = {
    halfPoints: size,
    bold: /^(700|800|900|bold|bolder)$/.test(rules.get("font-weight") ?? ""),
    italic: rules.get("font-style") === "italic",
    underline: false,
    spacing,
  };
  const runs = await inlineXml(element, format, images);
  return `<w:p>${paragraphProps(rules, format)}${runs}</w:p>`;
}

function paragraphProps(rules: Map<string, string>, format: Format) {
  const align = rules.get("text-align");
  const jc = align === "center" || align === "right" || align === "both" || align === "justify" ? (align === "both" ? "both" : align === "justify" ? "both" : align) : "";
  const box = margins(rules);
  const indent = cssPx(rules.get("text-indent"));
  const line = lineTwips(rules.get("line-height"));
  const spacing = [`w:before="${twips(box.top)}"`, `w:after="${twips(box.bottom)}"`, line ? `w:line="${line}" w:lineRule="auto"` : ""].filter(Boolean).join(" ");
  const ind = indent ? `<w:ind w:firstLine="${Math.max(0, twips(indent))}"${indent < 0 ? ` w:left="${twips(-indent)}"` : ""}/>` : "";
  return `<w:pPr>${spacing ? `<w:spacing ${spacing}/>` : ""}${ind}${jc ? `<w:jc w:val="${jc}"/>` : ""}${runProps(format)}</w:pPr>`;
}

async function inlineXml(element: Element, format: Format, images: ImagePart[]) {
  let xml = "";
  for (const child of [...element.childNodes]) xml += await nodeXml(child, format, images);
  return xml;
}

async function nodeXml(node: Node, format: Format, images: ImagePart[]): Promise<string> {
  if (node.nodeType === Node.TEXT_NODE) return textRun(node.textContent ?? "", format);
  if (!(node instanceof Element)) return "";
  if (node.localName === "br") return `<w:r>${runProps(format)}<w:br/></w:r>`;
  if (node.localName === "img") return imageRun(node, images);
  if (node.localName === "table") return tableXml(node, images, format.halfPoints);
  const style = node.getAttribute("style") ?? "";
  const rules = declarations(style);
  const next: Format = { ...format };
  if (node.localName === "strong" || node.localName === "b" || /^(700|800|900|bold|bolder)$/.test(rules.get("font-weight") ?? "")) next.bold = true;
  if (node.localName === "em" || node.localName === "i" || rules.get("font-style") === "italic") next.italic = true;
  if (node.localName === "u" || (rules.get("text-decoration") ?? "").includes("underline")) next.underline = true;
  const sized = fontHalfPoints(rules.get("font-size"), 0);
  if (sized) next.halfPoints = sized;
  const spacing = letterSpacing(rules.get("letter-spacing"), next.halfPoints);
  if (spacing) next.spacing = spacing;
  if ((node.localName === "span" || node.localName === "div") && isBlank(node)) {
    return textRun("\u00A0".repeat(blankCount(rules.get("width"))), { ...next, underline: true });
  }
  return inlineXml(node, next, images);
}

function textRun(text: string, format: Format) {
  if (!text) return "";
  const space = /^\s|\s$|\s{2,}|\u00A0/.test(text) ? ` xml:space="preserve"` : "";
  return `<w:r>${runProps(format)}<w:t${space}>${escapeXml(text)}</w:t></w:r>`;
}

function runProps(format: Format) {
  return `<w:rPr><w:rFonts w:ascii="${font}" w:hAnsi="${font}" w:cs="${font}"/>${format.bold ? "<w:b/>" : ""}${format.italic ? "<w:i/>" : ""}${format.underline ? `<w:u w:val="single"/>` : ""}${format.spacing ? `<w:spacing w:val="${format.spacing}"/>` : ""}<w:sz w:val="${format.halfPoints}"/><w:szCs w:val="${format.halfPoints}"/></w:rPr>`;
}

async function imageRun(image: Element, images: ImagePart[]) {
  const src = image.getAttribute("src") ?? "";
  if (!src) return "";
  const loaded = await loadImage(src);
  if (!loaded) throw new Error("image");
  const index = images.length + 1;
  const name = `image${index}.${loaded.ext}`;
  const id = `rId${index}`;
  images.push({ id, name, bytes: loaded.bytes, ext: loaded.ext });
  const width = cssPx(image.getAttribute("width")) || cssPx(declarations(image.getAttribute("style") ?? "").get("width")) || 76;
  const heightAttr = cssPx(image.getAttribute("height"));
  const heightStyle = declarations(image.getAttribute("style") ?? "").get("height");
  const height = heightStyle && heightStyle !== "auto" ? cssPx(heightStyle) : heightAttr || Math.round(width * 1.3);
  const cx = Math.round(width * 9525);
  const cy = Math.round(height * 9525);
  return `<w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0"><wp:extent cx="${cx}" cy="${cy}"/><wp:effectExtent l="0" t="0" r="0" b="0"/><wp:docPr id="${index}" name="${name}"/><wp:cNvGraphicFramePr><a:graphicFrameLocks noChangeAspect="1"/></wp:cNvGraphicFramePr><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic><pic:nvPicPr><pic:cNvPr id="${index}" name="${name}"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed="${id}"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="${cx}" cy="${cy}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r>`;
}

async function tableXml(table: Element, images: ImagePart[], halfPoints: number) {
  const rows = [...table.querySelectorAll(":scope > tbody > tr, :scope > tr")];
  const plain = table.classList.contains("sign") || rows.every((row) => [...row.children].every((cell) => (cell.getAttribute("style") ?? "").includes("border:none") || (cell.getAttribute("style") ?? "").includes("border: none")));
  const borders = plain
    ? `<w:tblBorders><w:top w:val="nil"/><w:left w:val="nil"/><w:bottom w:val="nil"/><w:right w:val="nil"/><w:insideH w:val="nil"/><w:insideV w:val="nil"/></w:tblBorders>`
    : `<w:tblBorders><w:top w:val="single" w:sz="4" w:space="0" w:color="B7C6D6"/><w:left w:val="single" w:sz="4" w:space="0" w:color="B7C6D6"/><w:bottom w:val="single" w:sz="4" w:space="0" w:color="B7C6D6"/><w:right w:val="single" w:sz="4" w:space="0" w:color="B7C6D6"/><w:insideH w:val="single" w:sz="4" w:space="0" w:color="B7C6D6"/><w:insideV w:val="single" w:sz="4" w:space="0" w:color="B7C6D6"/></w:tblBorders>`;
  let body = "";
  let columns = 0;
  for (const row of rows) {
    const cells = [...row.children].filter((cell) => cell.localName === "td" || cell.localName === "th");
    columns = Math.max(columns, cells.length);
    let rowXml = "";
    for (const cell of cells) rowXml += await cellXml(cell, images, halfPoints);
    body += `<w:tr>${rowXml}</w:tr>`;
  }
  const grid = Array.from({ length: Math.max(columns, 1) }, () => `<w:gridCol w:w="${Math.round(9000 / Math.max(columns, 1))}"/>`).join("");
  return `<w:tbl><w:tblPr><w:tblW w:w="5000" w:type="pct"/>${borders}</w:tblPr><w:tblGrid>${grid}</w:tblGrid>${body}</w:tbl>`;
}

async function cellXml(cell: Element, images: ImagePart[], halfPoints: number) {
  const rules = declarations(cell.getAttribute("style") ?? "");
  const width = percentFiftieths(rules.get("width"));
  const align = rules.get("vertical-align") === "bottom" ? "bottom" : rules.get("vertical-align") === "center" ? "center" : "";
  const span = Number(cell.getAttribute("colspan")) || 1;
  const blocks = [...cell.children].filter((child) => isBlock(child));
  const inner = blocks.length ? await blocksOf(cell, images, halfPoints) : await paragraphXml(cell, images, halfPoints);
    return `<w:tc><w:tcPr>${width ? `<w:tcW w:w="${width}" w:type="pct"/>` : ""}${span > 1 ? `<w:gridSpan w:val="${span}"/>` : ""}${align ? `<w:vAlign w:val="${align}"/>` : ""}<w:tcMar><w:top w:w="0" w:type="dxa"/><w:left w:w="0" w:type="dxa"/><w:bottom w:w="0" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tcMar></w:tcPr>${inner || "<w:p/>"}</w:tc>`;
}

async function loadImage(src: string) {
  if (src.startsWith("data:")) {
    const match = /^data:image\/(png|jpeg|jpg|gif);base64,([a-z0-9+/=\s]+)$/i.exec(src);
    if (!match) return null;
    const ext = match[1].toLowerCase() === "jpg" ? "jpeg" : match[1].toLowerCase();
    const binary = atob(match[2].replace(/\s/g, ""));
    const bytes = new Uint8Array(binary.length);
    for (let index = 0; index < binary.length; index += 1) bytes[index] = binary.charCodeAt(index);
    return { bytes, ext };
  }
  try {
    const response = await fetch(src);
    if (!response.ok) return null;
    const type = response.headers.get("content-type") ?? "";
    const ext = type.includes("png") ? "png" : type.includes("gif") ? "gif" : "jpeg";
    return { bytes: new Uint8Array(await response.arrayBuffer()), ext };
  } catch {
    return null;
  }
}

function contentTypes(images: ImagePart[]) {
  const extras = [...new Set(images.map((image) => image.ext))].map((ext) => {
    const type = ext === "png" ? "image/png" : ext === "gif" ? "image/gif" : "image/jpeg";
    return `<Default Extension="${ext}" ContentType="${type}"/>`;
  }).join("");
  return `<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
<Default Extension="xml" ContentType="application/xml"/>
${extras}
<Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
</Types>`;
}

function documentXml(body: string, paper: DocxPaper) {
  const width = twips(paper.width);
  const height = twips(paper.height);
  return `<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture">
<w:body>${body}<w:sectPr><w:pgSz w:w="${width}" w:h="${height}"/><w:pgMar w:top="${twips(paper.top)}" w:right="${twips(paper.right)}" w:bottom="${twips(paper.bottom)}" w:left="${twips(paper.left)}" w:header="567" w:footer="567" w:gutter="0"/></w:sectPr></w:body>
</w:document>`;
}

function declarations(style: string) {
  const map = new Map<string, string>();
  for (const part of style.split(";")) {
    const index = part.indexOf(":");
    if (index < 0) continue;
    map.set(part.slice(0, index).trim().toLowerCase(), part.slice(index + 1).trim().toLowerCase());
  }
  return map;
}

function margins(rules: Map<string, string>) {
  const box = { top: 0, right: 0, bottom: 0, left: 0 };
  const margin = rules.get("margin");
  if (margin) {
    const parts = margin.split(/\s+/).map(cssPx);
    if (parts.length === 1) box.top = box.right = box.bottom = box.left = parts[0];
    else if (parts.length === 2) { box.top = box.bottom = parts[0]; box.right = box.left = parts[1]; }
    else if (parts.length === 3) { box.top = parts[0]; box.right = box.left = parts[1]; box.bottom = parts[2]; }
    else if (parts.length >= 4) { box.top = parts[0]; box.right = parts[1]; box.bottom = parts[2]; box.left = parts[3]; }
  }
  if (rules.has("margin-top")) box.top = cssPx(rules.get("margin-top"));
  if (rules.has("margin-right")) box.right = cssPx(rules.get("margin-right"));
  if (rules.has("margin-bottom")) box.bottom = cssPx(rules.get("margin-bottom"));
  if (rules.has("margin-left")) box.left = cssPx(rules.get("margin-left"));
  return box;
}

function cssPx(value: string | null | undefined) {
  if (!value) return 0;
  const number = Number.parseFloat(value);
  return Number.isFinite(number) ? number : 0;
}

function twips(px: number) {
  return Math.max(0, Math.round(px * 15));
}

function fontHalfPoints(value: string | undefined, fallback: number) {
  if (!value) return fallback;
  const number = Number.parseFloat(value);
  if (!Number.isFinite(number) || number <= 0) return fallback;
  if (value.endsWith("pt")) return Math.round(number * 2);
  return Math.round(number * 1.5);
}

function letterSpacing(value: string | undefined, halfPoints: number) {
  if (!value || value === "normal") return 0;
  const number = Number.parseFloat(value);
  if (!Number.isFinite(number) || number === 0) return 0;
  if (value.endsWith("em")) return Math.round(number * (halfPoints / 2) * 20);
  if (value.endsWith("px")) return Math.round(number * 15);
  return 0;
}

function lineTwips(value: string | undefined) {
  if (!value || value === "normal") return 276;
  const number = Number.parseFloat(value);
  if (!Number.isFinite(number) || number <= 0) return 276;
  if (value.endsWith("px")) return Math.round(number * 15);
  return Math.round(number * 240);
}

function isBlank(element: Element) {
  const style = element.getAttribute("style") ?? "";
  return /border-bottom\s*:/.test(style) && !(element.textContent ?? "").trim();
}

function blankCount(width: string | undefined) {
  const px = cssPx(width);
  if (!px) return 8;
  return Math.max(3, Math.min(36, Math.round(px / 7.5)));
}

function percentFiftieths(value: string | undefined) {
  if (!value?.endsWith("%")) return 0;
  const number = Number.parseFloat(value);
  return Number.isFinite(number) ? Math.round(number * 50) : 0;
}

function escapeXml(value: string) {
  return value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;");
}

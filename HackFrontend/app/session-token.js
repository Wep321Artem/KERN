import { createHash } from "node:crypto";

export function sessionDigest(token) {
  return createHash("sha256").update(token).digest("hex");
}

import { Suspense, type ReactNode } from "react";
import { requireAdmin } from "../../session";

export const instant = false;

export default function AdminLayout({ children }: { children: ReactNode }) {
  return <Suspense fallback={null}><Gate>{children}</Gate></Suspense>;
}

async function Gate({ children }: { children: ReactNode }) {
  await requireAdmin();
  return children;
}

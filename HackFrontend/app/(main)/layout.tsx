import { Suspense, type ReactNode } from "react";
import { requireUser } from "../session";

export const instant = false;

export default function MainLayout({ children }: { children: ReactNode }) {
  return <Suspense fallback={null}><Gate>{children}</Gate></Suspense>;
}

async function Gate({ children }: { children: ReactNode }) {
  await requireUser();
  return children;
}

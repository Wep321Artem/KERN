import { Suspense, type ReactNode } from "react";
import { allowGuest } from "../session";

export const instant = false;

export default function AuthLayout({ children }: { children: ReactNode }) {
  return <Suspense fallback={null}><Gate>{children}</Gate></Suspense>;
}

async function Gate({ children }: { children: ReactNode }) {
  await allowGuest();
  return children;
}

import type { Metadata } from "next";
import { Manrope } from "next/font/google";
import { redirect } from "next/navigation";
import { currentUser, hasAdminAccess } from "../session";
import { DocumentsScreen } from "./documents-screen";

const manrope = Manrope({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500", "600", "700", "800"],
});

export const instant = false;
export const maxDuration = 90;
export const metadata: Metadata = { title: "Документы" };

export default async function MainPage() {
  const user = await currentUser();
  if (!user) redirect("/auth");
  const admin = await hasAdminAccess();
  return (
    <main className={manrope.className}>
      <DocumentsScreen admin={admin} />
    </main>
  );
}

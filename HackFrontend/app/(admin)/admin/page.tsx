import type { Metadata } from "next";
import { Manrope } from "next/font/google";
import Link from "next/link";
import { Logo } from "../../logo";
import { ProfileLink } from "../../profile-link";
import { HomeLink } from "../../home-link";
import { hasAdminAccess } from "../../session";
import { Hierarchy } from "./hierarchy";

const manrope = Manrope({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500", "600", "700", "800"],
});

export const instant = false;
export const metadata: Metadata = { title: "Иерархия документооборота" };

export default async function AdminPage() {
  const allowed = await hasAdminAccess();

  return (
    <main className={`${manrope.className} flex min-h-dvh flex-col bg-[#f5f8fc] text-[#0b1f33]`} style={{ colorScheme: "light" }}>
      <header className="flex h-16 items-center gap-3 border-b border-[#dfe8f2] bg-white px-4 min-[1100px]:px-8">
        <Link href="/" className="shrink-0 rounded-[8px] transition duration-200 ease-out hover:opacity-80 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--brand)]">
          <Logo tone="onLight" />
        </Link>
        <p className="hidden min-w-0 flex-1 text-[14px] leading-5 font-semibold text-[#4f647a] min-[800px]:block">Рабочее пространство&nbsp;&nbsp;/&nbsp;&nbsp;{allowed ? "Иерархия" : "Недостаточно прав"}</p>
        <div className="ml-auto flex items-center gap-3">
          <Link href="/" className="text-[14px] leading-5 font-semibold text-[var(--brand)]">Документы</Link>
          <img src="/documents/bell.svg" width={20} height={20} alt="" className="max-w-none" />
          <ProfileLink />
        </div>
      </header>
      <div className="flex min-h-0 flex-1 flex-col px-4 py-4 min-[1100px]:px-8 min-[1100px]:py-5">
        {allowed ? <Hierarchy /> : (
          <div className="flex items-start gap-3">
            <HomeLink />
            <div>
              <h1 className="text-[22px] leading-7 font-extrabold tracking-[-0.4px]">Недостаточно прав</h1>
              <p className="mt-1 text-[14px] leading-5 font-medium text-[#4f647a]">Раздел администратора открыт только для роли администратора.</p>
            </div>
          </div>
        )}
      </div>
    </main>
  );
}

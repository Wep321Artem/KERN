import type { Metadata } from "next";
import { Manrope } from "next/font/google";
import Link from "next/link";
import { HomeLink } from "../../home-link";
import { Logo } from "../../logo";
import { ProfileLink } from "../../profile-link";
import { LogoutButton } from "../../logout-button";
import { currentUser } from "../../session";

const manrope = Manrope({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500", "600", "700", "800"],
});

export const instant = false;
export const metadata: Metadata = { title: "Профиль" };

export default async function ProfilePage() {
  const user = await currentUser();
  const name = user?.name?.trim() || "";
  const email = user?.email ?? "";
  const letters = initials(name || email);

  return (
    <main className={`${manrope.className} flex min-h-dvh flex-col bg-[#f5f8fc] text-[#0b1f33]`} style={{ colorScheme: "light" }}>
      <header className="flex h-16 items-center gap-3 border-b border-[#dfe8f2] bg-white px-4 min-[1100px]:px-8">
        <Link href="/" className="shrink-0 rounded-[8px] transition duration-200 ease-out hover:opacity-80 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--brand)]">
          <Logo tone="onLight" mark="wide" />
        </Link>
        <p className="hidden min-w-0 flex-1 truncate text-[14px] leading-5 font-semibold text-[#4f647a] min-[800px]:block">Рабочее пространство&nbsp;&nbsp;/&nbsp;&nbsp;Профиль</p>
        <div className="ml-auto flex items-center gap-3">
          <Link href="/" className="text-[14px] leading-5 font-semibold text-[var(--brand)]">Документы</Link>
          <img src="/documents/bell.svg" width={20} height={20} alt="" className="max-w-none" />
          <ProfileLink current />
        </div>
      </header>
      <div className="flex flex-1 flex-col gap-[18px] px-4 py-5 min-[1100px]:px-8 min-[1100px]:py-[22px]">
        <div className="flex max-w-[720px] flex-col gap-[18px]">
          <div className="flex flex-col gap-1">
            <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
              <HomeLink />
              <h1 className="text-[clamp(36px,6vw,49px)] leading-[1.2] font-extrabold tracking-[-1.8px] min-[1100px]:leading-[59px]">Профиль</h1>
            </div>
          </div>
          {user ? <AccountCard name={name || "Пользователь"} email={email} role={roleLabel(user.role)} letters={letters} /> : <GuestCard />}
        </div>
      </div>
    </main>
  );
}

function AccountCard({ name, email, role, letters }: { name: string; email: string; role: string; letters: string }) {
  return (
    <section className="overflow-hidden rounded-[24px] border border-[#dfe8f2] bg-white shadow-[0_1px_2px_rgba(17,45,72,0.04),0_3px_10px_rgba(17,45,72,0.06)]">
      <div className="flex items-center gap-4 border-b border-[#dfe8f2] px-5 py-5 min-[800px]:px-6">
        <span className="flex size-16 shrink-0 items-center justify-center rounded-full bg-[var(--brand-soft)] text-[20px] leading-6 font-extrabold tracking-[-0.3px] text-[var(--brand)]">{letters || "—"}</span>
        <div className="min-w-0">
          <p className="truncate text-[24px] leading-[31px] font-extrabold tracking-[-0.45px]">{name}</p>
          <p className="truncate text-[14px] leading-5 font-medium text-[#4f647a]">{email}</p>
        </div>
      </div>
      <dl>
        <Row label="Имя" value={name} />
        <Row label="Рабочая почта" value={email} />
        <div className="flex flex-col gap-1 px-5 py-4 min-[800px]:flex-row min-[800px]:items-center min-[800px]:gap-4 min-[800px]:px-6">
          <dt className="w-[168px] shrink-0 text-[13px] leading-5 font-semibold text-[#5d6f82]">Роль</dt>
          <dd>
            <span className="inline-flex h-7 items-center rounded-full bg-[var(--brand-soft)] px-2.5 text-[12px] leading-[18px] font-semibold text-[var(--brand)]">{role}</span>
          </dd>
        </div>
      </dl>
      <div className="flex border-t border-[#dfe8f2] px-5 py-4 min-[800px]:px-6">
        <LogoutButton className="h-10 border border-[#dfe8f2] bg-white text-[14px] leading-5 font-semibold text-[#4f647a]" />
      </div>
    </section>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex flex-col gap-1 border-b border-[#dfe8f2] px-5 py-4 min-[800px]:flex-row min-[800px]:items-center min-[800px]:gap-4 min-[800px]:px-6">
      <dt className="w-[168px] shrink-0 text-[13px] leading-5 font-semibold text-[#5d6f82]">{label}</dt>
      <dd className="min-w-0 truncate text-[15px] leading-[22px] font-bold">{value}</dd>
    </div>
  );
}

function GuestCard() {
  return (
    <section className="flex flex-col items-start gap-4 rounded-[24px] border border-[#dfe8f2] bg-white px-5 py-6 shadow-[0_1px_2px_rgba(17,45,72,0.04),0_3px_10px_rgba(17,45,72,0.06)] min-[800px]:px-6">
      <p className="text-[15px] leading-[22px] font-medium text-[#4f647a]">Войдите, чтобы увидеть данные учётной записи.</p>
      <Link href="/auth" className="flex h-12 items-center justify-center rounded-[13px] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-5 text-[15px] leading-6 font-semibold text-white shadow-[0_3px_5px_rgba(6,25,46,0.18)]">Войти</Link>
    </section>
  );
}

function roleLabel(role: string) {
  const value = role.toLowerCase();
  if (value === "admin") return "Администратор";
  if (value === "user") return "Пользователь";
  return role;
}

function initials(value: string) {
  const local = value.split("@")[0] ?? "";
  const letters = local.replace(/[^0-9a-zA-Zа-яА-ЯёЁ]/g, "");
  return (letters.slice(0, 2) || value.slice(0, 2)).toUpperCase();
}

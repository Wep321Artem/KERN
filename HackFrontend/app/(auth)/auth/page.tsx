import type { Metadata } from "next";
import { Manrope } from "next/font/google";
import { Logo } from "../../logo";
import { LoginForm } from "./login-form";

const manrope = Manrope({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500", "600", "700", "800"],
});

export const instant = false;
export const metadata: Metadata = { title: "Вход" };

export default function AuthPage() {
  return (
    <main className={`${manrope.className} auth-screen flex min-h-dvh flex-col bg-white text-[#0b1f33] min-[1100px]:flex-row`} style={{ colorScheme: "light" }}>
      <style>{`
        .auth-screen { width: 100%; max-width: 100vw; overflow-x: hidden; }
        .auth-card, .auth-card form, .auth-card form > * { min-width: 0; max-width: 100%; }
        .auth-card input, .auth-card h1, .auth-card p { max-width: 100%; }
        .auth-card h1 { overflow-wrap: anywhere; }
      `}</style>
      <section className="flex items-center bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-6 py-5 min-[1100px]:hidden">
        <Logo />
      </section>
      <section className="relative hidden min-h-dvh w-[46%] shrink-0 overflow-hidden bg-gradient-to-b from-[var(--brand-deep)] to-[var(--brand)] min-[1100px]:block min-[1440px]:w-[658px]">
        <div className="pointer-events-none absolute inset-x-0 bottom-0 flex h-[520px] justify-center">
          <img src="/auth/brand-wave.svg" width={658} height={520} alt="" className="max-w-none" />
        </div>
        <div className="relative z-10 px-[51px] pt-[50px]">
          <Logo />
        </div>
        <div className="relative z-10 mt-[90px] px-[58px]">
        <div className="flex max-w-[542px] flex-col gap-[19px]">
          <div className="flex items-center gap-[9px]">
            <span className="h-[2px] w-[18px] rounded-[2px] bg-[var(--brand-on-dark)]" />
            <p className="text-[11px] leading-[17px] font-bold tracking-[1.65px] text-[var(--brand-on-dark)]">РАБОЧЕЕ ПРОСТРАНСТВО</p>
          </div>
          <p className="text-[clamp(40px,4.6vw,61px)] leading-[65px] font-extrabold tracking-[-2.5px] text-white">
            <span className="block">Проверьте</span>
            <span className="block">документы</span>
            <span className="block">до отправки</span>
          </p>
          <p className="max-w-[542px] text-[16px] leading-[26px] font-medium text-[#b7cee3]">
            ИИ найдёт ошибки, проверит комплектность и поможет привести документы в соответствие с образцами государственных документов.
          </p>
        </div>
        </div>
      </section>
      <section className="flex w-full min-w-0 flex-1 items-center justify-center bg-gradient-to-r from-[#f8fbff] to-[#ebf2f9] px-4 py-8 min-[480px]:px-6 min-[480px]:py-10">
        <LoginForm />
      </section>
    </main>
  );
}


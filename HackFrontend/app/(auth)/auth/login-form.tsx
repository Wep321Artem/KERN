"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import gsap from "gsap";
import { useGSAP } from "@gsap/react";
import { beginAuthSuccess } from "../../auth-transition";
import { productName } from "../../brand";
import { login, type LoginState } from "../../register";

gsap.registerPlugin(useGSAP);

const initialLogin: LoginState = { email: "", error: "", remember: false, ok: false, stamp: 0 };

function sessionStamp() {
  if (typeof window === "undefined") return 0;
  return Number(sessionStorage.getItem("lint-auth-stamp")) || 0;
}

function emailIssue(value: string) {
  const email = value.trim();
  if (!email) return "Введите рабочую почту.";
  if (email.length > 254 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return "Введите почту в формате name@agency.gov.";
  return "";
}

function passwordIssue(value: string) {
  if (!value) return "Введите пароль.";
  if (value.length < 8) return "Пароль должен быть не короче 8 символов.";
  if (value.length > 128) return "Пароль должен быть не длиннее 128 символов.";
  return "";
}

export function LoginForm() {
  const [state, action, pending] = useActionState(login, initialLogin);
  const errorCard = useRef<HTMLParagraphElement>(null);
  const [showPassword, setShowPassword] = useState(false);
  const [email, setEmail] = useState(state.email);
  const [password, setPassword] = useState("");
  const [emailTouched, setEmailTouched] = useState(false);
  const [passwordTouched, setPasswordTouched] = useState(false);
  const emailMessage = emailIssue(email);
  const passwordMessage = passwordIssue(password);
  const showEmailIssue = emailTouched && !!emailMessage;
  const showPasswordIssue = passwordTouched && !!passwordMessage;
  const ready = !emailMessage && !passwordMessage;
  const spent = state.ok && sessionStamp() === state.stamp;

  useEffect(() => {
    if (!state.ok || sessionStamp() === state.stamp) return;
    sessionStorage.setItem("lint-auth-stamp", String(state.stamp));
    beginAuthSuccess();
  }, [state.ok, state.stamp]);

  useGSAP(() => {
    const card = errorCard.current;
    if (!state.error || !card) return;
    const motion = gsap.matchMedia();
    motion.add({ reduceMotion: "(prefers-reduced-motion: reduce)", screen: "(min-width: 0px)" }, (context) => {
      const reduce = Boolean(context.conditions?.reduceMotion);
      const timeline = gsap.timeline();
      timeline.fromTo(card, { autoAlpha: 0, y: reduce ? 0 : -6 }, { autoAlpha: 1, y: 0, duration: reduce ? 0.01 : 0.28, ease: "power2.out" });
      if (!reduce) timeline.fromTo(".auth-error-mark", { scaleX: 0 }, { scaleX: 1, duration: 0.22, ease: "power2.out", transformOrigin: "left center" }, 0);
    }, card);
    return () => motion.revert();
  }, { dependencies: [state.stamp], scope: errorCard });

  return (
    <div className="auth-card box-border flex max-w-[482px] flex-col gap-[26px] rounded-[24px] border border-[#dce7f2] bg-white px-6 pt-[34px] pb-[30px] shadow-[0_2px_6px_rgba(22,57,87,0.05),0_12px_34px_rgba(22,57,87,0.09)] min-[480px]:px-9" style={{ width: "min(482px, calc(100vw - 48px))" }}>
      <div className="flex flex-col gap-3">
        <div className="flex w-fit items-center gap-[7px] rounded-full bg-[var(--brand-soft)] py-[5px] pr-[11px] pl-[9px]">
          <span className="flex size-[14px] items-center justify-center">
            <img src="/auth/badge-lock.svg" width={10.3542} height={11.5208} alt="" className="max-w-none" />
          </span>
          <span className="text-[10px] leading-[15px] font-extrabold tracking-[1.02px] text-[var(--brand)]">СЛУЖЕБНЫЙ ДОСТУП</span>
        </div>
        <div className="flex flex-col gap-[7px]">
          <h1 className="text-[32px] leading-[41px] font-extrabold tracking-[-0.92px] break-words text-[#0b1f33]">Вход в систему {productName}</h1>
          <p className="text-[14px] leading-[21px] font-medium text-[#51677d]">Войдите с рабочей почтой и паролем.</p>
        </div>
      </div>
      <form action={action} className="flex flex-col gap-[14px]">
        <div className="relative flex flex-col gap-[7px]">
          <label htmlFor="email" className="text-[13px] leading-[19px] font-semibold text-[#16324d]">Рабочая почта</label>
          <input
            id="email"
            size={1}
            type="email"
            name="email"
            autoComplete="email"
            autoFocus
            required
            maxLength={254}
            value={email}
            placeholder="name@agency.gov"
            aria-invalid={showEmailIssue}
            aria-describedby={showEmailIssue ? "email-error" : undefined}
            onBlur={() => setEmailTouched(true)}
            onChange={(event) => { setEmail(event.target.value); setEmailTouched(true); }}
            className={fieldClass(showEmailIssue, "pr-[14px]")}
          />
          <span className="pointer-events-none absolute top-[41px] left-[14px] flex size-[18px] items-center justify-center">
            <img src="/auth/mail.svg" width={14.8125} height={11.8125} alt="" className="max-w-none" />
          </span>
          {showEmailIssue ? <p id="email-error" className="text-[12px] leading-[18px] font-medium text-[#9b2c2c]">{emailMessage}</p> : null}
        </div>
        <div className="relative flex flex-col gap-[7px]">
          <label htmlFor="password" className="text-[13px] leading-[19px] font-semibold text-[#16324d]">Пароль</label>
          <input
            id="password"
            size={1}
            type={showPassword ? "text" : "password"}
            name="password"
            autoComplete="current-password"
            required
            minLength={8}
            maxLength={128}
            value={password}
            placeholder="••••••••"
            aria-invalid={showPasswordIssue}
            aria-describedby={showPasswordIssue ? "password-error" : undefined}
            onBlur={() => setPasswordTouched(true)}
            onChange={(event) => { setPassword(event.target.value); setPasswordTouched(true); }}
            className={fieldClass(showPasswordIssue, "pr-12")}
          />
          <span className="pointer-events-none absolute top-[41px] left-[14px] flex size-[18px] items-center justify-center">
            <img src="/auth/lock.svg" width={13.3125} height={14.8125} alt="" className="max-w-none" />
          </span>
          <button
            type="button"
            className="absolute top-[29px] right-1 z-10 flex h-[42px] w-10 items-center justify-center rounded-[10px]"
            aria-label={showPassword ? "Скрыть пароль" : "Показать пароль"}
            aria-pressed={showPassword}
            onClick={() => setShowPassword((value) => !value)}
          >
            <EyeIcon revealed={showPassword} />
          </button>
          {showPasswordIssue ? <p id="password-error" className="text-[12px] leading-[18px] font-medium text-[#9b2c2c]">{passwordMessage}</p> : null}
        </div>
        <label className="flex h-[30px] w-fit cursor-pointer items-center gap-[9px]">
          <input
            type="checkbox"
            name="remember"
            defaultChecked={state.remember}
            className="peer size-5 appearance-none rounded-[6px] border border-[#a0b6ca] bg-white checked:border-[var(--brand)] checked:bg-[var(--brand)]"
          />
          <span className="text-[13px] font-semibold text-[#0b1f33]">Запомнить меня</span>
        </label>
        <button
          disabled={pending || !ready || (state.ok && !spent)}
          className="relative flex h-14 w-full items-center justify-center rounded-[13px] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] text-[16px] leading-6 font-semibold text-white shadow-[0_3px_4.5px_var(--brand-ring)] disabled:cursor-not-allowed disabled:opacity-60"
        >
          Войти
          <span className="pointer-events-none absolute top-[19px] right-[18px] flex size-[18px] items-center justify-center">
            <img src="/auth/arrow.svg" width={12.5625} height={10.3125} alt="" className="max-w-none" />
          </span>
        </button>
        {state.error ? (
          <p ref={errorCard} key={state.stamp} role="alert" className="flex items-center gap-[9px] text-[13px] leading-[19px] font-medium text-[#9b2c2c]">
            <span className="auth-error-mark h-[2px] w-[18px] shrink-0 origin-left rounded-[2px] bg-[#9b2c2c]" />
            {state.error}
          </p>
        ) : null}
      </form>
      <div className="flex flex-col gap-4">
        <div className="h-px w-full bg-[#e0e8f0]" />
        <p className="text-center text-[12px] leading-[18px] font-medium text-[#51677d]">Нет доступа? Обратитесь к администратору.</p>
      </div>
    </div>
  );
}

function fieldClass(invalid: boolean, padding: string) {
  const border = invalid
    ? "border-[#d27a7a] focus:border-[#9b2c2c] focus:shadow-[0_0_0_3px_rgba(155,44,44,0.16)]"
    : "border-[#ccd9e6] focus:border-[var(--brand)] focus:shadow-[0_0_0_3px_var(--brand-ring)]";
  return `h-12 w-full min-w-0 rounded-[12px] border bg-[#fbfdff] pl-[43px] text-[14px] leading-5 font-normal text-[#0b1f33] outline-none placeholder:text-[#546c82] ${padding} ${border}`;
}

function EyeIcon({ revealed }: { revealed: boolean }) {
  return (
    <svg width="18" height="18" viewBox="0 0 18 18" fill="none" aria-hidden="true" className="max-w-none overflow-visible">
      <path d="M1.2 9C2.7 6.1 5.2 4.3 9 4.3C12.8 4.3 15.3 6.1 16.8 9C15.3 11.9 12.8 13.7 9 13.7C5.2 13.7 2.7 11.9 1.2 9Z" stroke="#426581" strokeWidth="1.4" strokeLinecap="round" strokeLinejoin="round" />
      <circle cx="9" cy="9" r="2.15" stroke="#426581" strokeWidth="1.4" className={`origin-center transition duration-200 ease-out motion-reduce:transition-none ${revealed ? "scale-0 opacity-0" : "scale-100 opacity-100"}`} />
      <path d="M3.1 14.4L14.9 3.6" stroke="#426581" strokeWidth="1.4" strokeLinecap="round" pathLength={1} strokeDasharray={1} className={`origin-center transition-all duration-200 ease-out motion-reduce:transition-none ${revealed ? "opacity-100" : "opacity-0"}`} style={{ strokeDashoffset: revealed ? 0 : 1 }} />
    </svg>
  );
}

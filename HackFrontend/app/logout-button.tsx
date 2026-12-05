"use client";

import { cancelAuthSuccess } from "./auth-transition";
import { logout } from "./register";

export function LogoutButton({ className }: { className?: string }) {
  return (
    <button
      type="button"
      className={`inline-flex cursor-pointer items-center gap-1.5 rounded-[10px] px-3 py-1.5 transition-[background-color,color,transform] duration-200 ease-out hover:-translate-y-px hover:bg-[var(--brand-soft)] hover:text-[var(--brand)] motion-reduce:transition-none motion-reduce:hover:translate-y-0 ${className ?? ""}`}
      onClick={async () => {
        cancelAuthSuccess();
        await logout();
        window.location.assign("/auth");
      }}
    >
      <svg width={16} height={16} viewBox="0 0 16 16" fill="none" aria-hidden="true" className="max-w-none">
        <path d="M6.5 3.25H4.25a1 1 0 0 0-1 1v7.5a1 1 0 0 0 1 1H6.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
        <path d="M9 8h4.25M11.5 5.75 13.75 8 11.5 10.25" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
      </svg>
      Выйти
    </button>
  );
}

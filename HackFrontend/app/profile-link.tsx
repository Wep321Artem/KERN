import Link from "next/link";

export function ProfileLink({ current = false }: { current?: boolean }) {
  return (
    <Link href="/profile" aria-label="Профиль" aria-current={current ? "page" : undefined} className="flex size-8 items-center justify-center rounded-full bg-[var(--brand-soft)] text-[var(--brand)] transition duration-200 ease-out hover:bg-[var(--brand-soft-strong)] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--brand)]">
      <svg width={16} height={16} viewBox="0 0 16 16" fill="none" aria-hidden="true" className="max-w-none">
        <circle cx="8" cy="5.25" r="2.25" stroke="currentColor" strokeWidth="1.5" />
        <path d="M3.4 13.1c.45-2.2 2.2-3.35 4.6-3.35s4.15 1.15 4.6 3.35" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      </svg>
    </Link>
  );
}

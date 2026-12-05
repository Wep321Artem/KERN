import Link from "next/link";

export function HomeLink() {
  return (
    <Link href="/" aria-label="На главную" className="inline-flex size-10 shrink-0 items-center justify-center rounded-[12px] border border-[#dfe8f2] bg-white text-[#4f647a] transition-[background-color,color,transform] duration-200 ease-out hover:-translate-y-px hover:bg-[var(--brand-soft)] hover:text-[var(--brand)] motion-reduce:transition-none motion-reduce:hover:translate-y-0 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--brand)]">
      <svg width={16} height={16} viewBox="0 0 16 16" fill="none" aria-hidden="true" className="max-w-none">
        <path d="M10 3.5 5.5 8 10 12.5" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" />
      </svg>
    </Link>
  );
}

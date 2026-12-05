"use client";

import { useRef, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { Manrope } from "next/font/google";
import gsap from "gsap";
import { useGSAP } from "@gsap/react";
import { authGeneration } from "./auth-transition";
import { Logo } from "./logo";

const manrope = Manrope({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500", "600", "700", "800"],
});

gsap.registerPlugin(useGSAP);

export function AuthCurtain() {
  const root = useRef<HTMLDivElement>(null);
  const router = useRouter();
  const pathname = usePathname();
  const [shown, setShown] = useState(false);
  const ticket = useRef(0);

  useGSAP(() => {
    const open = (event: Event) => {
      ticket.current = (event as CustomEvent<number>).detail;
      setShown(true);
    };
    const close = () => setShown(false);
    window.addEventListener("lint-auth-success", open);
    window.addEventListener("lint-auth-cancel", close);
    return () => {
      window.removeEventListener("lint-auth-success", open);
      window.removeEventListener("lint-auth-cancel", close);
    };
  }, []);

  useGSAP(() => {
    const node = root.current;
    if (!shown || !node) return;
    router.prefetch("/");
    const panel = node.querySelector<HTMLElement>("[data-panel]");
    const copy = node.querySelector<HTMLElement>("[data-copy]");
    if (!panel || !copy) return;
    const wave = node.querySelector<HTMLElement>("[data-wave]");
    const lines = copy.querySelectorAll<HTMLElement>("[data-line]");
    const mark = copy.querySelector<HTMLElement>("[data-mark]");
    if (!wave || !mark) return;
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    gsap.set(node, { autoAlpha: 1, y: 0, yPercent: 0 });
    gsap.set(panel, { autoAlpha: 1, force3D: true });
    if (reduce) {
      gsap.set([wave, copy, lines, mark], { autoAlpha: 1, x: 0, y: 0, scaleX: 1 });
      if (ticket.current === authGeneration()) router.push("/");
      return;
    }
    gsap.set(wave, { x: 36, y: 18, autoAlpha: 0 });
    gsap.set(lines, { autoAlpha: 0, x: 28 });
    gsap.set(mark, { scaleX: 0, transformOrigin: "right center" });
    const timeline = gsap.timeline({ defaults: { ease: "power2.out", force3D: true } });
    timeline
      .to(wave, { x: 0, y: 0, autoAlpha: 1, duration: 0.62 }, 0)
      .to(lines, { autoAlpha: 1, x: 0, duration: 0.4, stagger: 0.05 }, 0.05)
      .to(mark, { scaleX: 1, duration: 0.28 }, 0.12)
      .call(() => {
        if (ticket.current === authGeneration()) router.push("/");
      }, [], 0.58);
    return () => { timeline.kill(); };
  }, { dependencies: [shown], scope: root });

  useGSAP(() => {
    const node = root.current;
    if (!shown || pathname !== "/" || !node) return;
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const tween = gsap.to(node, {
      yPercent: reduce ? 0 : -100,
      duration: reduce ? 0.01 : 0.78,
      ease: "power2.inOut",
      force3D: true,
      overwrite: "auto",
      onComplete: () => setShown(false),
    });
    return () => { tween.kill(); };
  }, { dependencies: [shown, pathname], scope: root });

  if (!shown) return null;

  return (
    <div ref={root} role="status" className={`${manrope.className} fixed inset-0 z-[80] overflow-hidden`} style={{ visibility: "hidden" }}>
      <div data-panel className="absolute inset-0 bg-gradient-to-b from-[var(--brand-deep)] to-[var(--brand)]">
        <img data-wave src="/auth/brand-wave.svg" width={658} height={520} alt="" className="pointer-events-none absolute right-0 bottom-0 h-[58%] w-full max-w-none object-cover object-right" />
        <div data-copy className="relative z-10 ml-auto flex w-full max-w-[640px] flex-col items-end px-6 pt-[11vh] text-right min-[1100px]:pr-[8vw]">
          <div data-line><Logo /></div>
          <div data-line className="mt-10 flex items-center gap-[9px]">
            <span data-mark className="h-[2px] w-[18px] origin-right rounded-[2px] bg-[var(--brand-on-dark)]" />
            <p className="text-[11px] leading-[17px] font-bold tracking-[1.65px] text-[var(--brand-on-dark)]">РАБОЧЕЕ ПРОСТРАНСТВО</p>
          </div>
          <p data-line className="mt-5 text-[clamp(36px,4vw,52px)] leading-[1.1] font-extrabold tracking-[-1.8px] text-white">Вход выполнен</p>
          <p data-line className="mt-4 max-w-[420px] text-[16px] leading-[26px] font-medium text-[#b7cee3]">Открываем документы</p>
        </div>
      </div>
    </div>
  );
}

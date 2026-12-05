import { productName } from "./brand";

export function Logo({ tone = "onDark", mark = "always" }: { tone?: "onDark" | "onLight"; mark?: "always" | "wide" }) {
  const textColor = tone === "onDark" ? "text-white" : "text-[var(--brand)]";
  const markVisibility = mark === "wide" ? "hidden min-[1100px]:block" : "";
  const markTone = tone === "onDark" ? "brightness-0 invert" : "";
  return (
    <div className={`flex h-[30px] items-center gap-2 ${textColor}`}>
      <span className={`flex h-[30px] w-[28px] shrink-0 items-center ${markVisibility}`}>
        <img src="/logo/Vector.svg" width={28} height={30} alt="" aria-hidden="true" className={`block max-w-none ${markTone}`} />
      </span>
      <span className="text-[23px] leading-[30px] font-extrabold tracking-[-0.45px]">{productName}</span>
    </div>
  );
}

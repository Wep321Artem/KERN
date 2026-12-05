import type { Metadata } from "next";
import "./globals.css";
import { AuthCurtain } from "./auth-curtain";
import { brandColor, brandDeep, productName } from "./brand";

export const metadata: Metadata = { title: { default: productName, template: `%s — ${productName}` } };

export default function RootLayout({ children }: LayoutProps<"/">) {
  return <html lang="ru" style={{ "--brand": brandColor, "--brand-deep": brandDeep }}><body>{children}<AuthCurtain /></body></html>;
}

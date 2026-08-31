import type { Metadata, Viewport } from "next";
import { Geist, Geist_Mono } from "next/font/google";
import "./globals.css";

const geist = Geist({
  subsets: ["latin"],
  variable: "--font-geist",
  display: "swap",
});

const geistMono = Geist_Mono({
  subsets: ["latin"],
  variable: "--font-geist-mono",
  display: "swap",
});

export const metadata: Metadata = {
  metadataBase: new URL("https://brightness-control-ten.vercel.app"),
  title: "Brightness Control — Multi-monitor brightness for Windows",
  description:
    "A free, portable Windows app for controlling every compatible monitor independently through DDC/CI.",
  applicationName: "Brightness Control",
  keywords: [
    "monitor brightness control",
    "Windows brightness app",
    "DDC/CI",
    "multi-monitor brightness",
  ],
  authors: [{ name: "Wrakeeb", url: "https://github.com/w-rakeeb" }],
  alternates: {
    canonical: "/",
  },
  openGraph: {
    title: "Brightness Control",
    description: "Independent hardware brightness control for every monitor.",
    type: "website",
    images: [
      {
        url: "/screenshots/brightness-control-main.jpg",
        width: 720,
        height: 400,
        alt: "Brightness Control managing two monitors",
      },
    ],
  },
  twitter: {
    card: "summary_large_image",
    title: "Brightness Control",
    description: "Independent hardware brightness control for every monitor.",
    images: ["/screenshots/brightness-control-main.jpg"],
  },
};

export const viewport: Viewport = {
  width: "device-width",
  initialScale: 1,
  themeColor: "#090b10",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="en" className={`${geist.variable} ${geistMono.variable}`}>
      <body>{children}</body>
    </html>
  );
}

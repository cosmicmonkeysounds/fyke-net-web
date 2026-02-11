import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: 'export',
  trailingSlash: false,
  assetPrefix: '/eels',
  images: {
    unoptimized: true, // Required for static export
  },
  // Disable API routes for static export (we use external API)
  // The config API was only for dev mode
};

export default nextConfig;

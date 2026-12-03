import type { NextConfig } from 'next';

// Fully static build (no server): deployable to Cloudflare Workers static assets / Pages.
const nextConfig: NextConfig = {
  output: 'export',
  trailingSlash: true,
  images: { unoptimized: true },
  transpilePackages: ['@my-workstation/profile-schema'],
  reactStrictMode: true,
};

export default nextConfig;

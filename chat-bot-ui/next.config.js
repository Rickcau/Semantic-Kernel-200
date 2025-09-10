/** @type {import('next').NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  swcMinify: true,
  // Disable eslint during build for now
  eslint: {
    ignoreDuringBuilds: true,
  },
  // Enable SWC compilation cache
  compiler: {
    removeConsole: process.env.NODE_ENV === "production"
  }
}

module.exports = nextConfig
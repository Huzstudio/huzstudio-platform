export default {
  devIndicators: false,
  output: "standalone",
  async redirects() {
    return [{ source: "/", destination: "/en", permanent: false }];
  },
};

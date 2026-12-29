export default {
  devIndicators: false,
  async redirects() {
    return [{ source: "/", destination: "/en", permanent: false }];
  },
};

export const products = [
  ["payhuz", "https://payhuz.com"],
  ["netmetric", "https://github.com/Huzstudio/netmetric"],
  ["suna", "https://suna.huzstudio.com"],
  ["dine", "https://dine.huzstudio.com"],
];
export function logo(name: string) {
  return "/" + name + (name === "netmetric" ? ".png" : ".svg");
}

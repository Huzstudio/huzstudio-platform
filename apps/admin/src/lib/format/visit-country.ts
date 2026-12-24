const countries = new Intl.DisplayNames(['tr'], { type: 'region' });
export function visitCountry(code: string | null): string {
  if (!code || !/^[A-Z]{2}$/.test(code) || ['XX', 'ZZ'].includes(code)) return 'Bilinmiyor';
  const name = countries.of(code);
  return name && name !== code ? `${name} (${code})` : code;
}

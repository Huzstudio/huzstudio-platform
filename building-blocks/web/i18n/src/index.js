export const locales = ['tr', 'en', 'ru'];
export const defaultLocale = 'en';
export function isLocale(value) {
  return locales.includes(value);
}
export function preferredLocale(supported, fallback, acceptLanguage) {
  const preferences = (acceptLanguage ?? '')
    .split(',')
    .map((part, index) => {
      const [tag, ...parameters] = part.trim().split(';');
      const quality = parameters.find((value) => value.trim().startsWith('q='));
      const q = quality ? Number(quality.trim().slice(2)) : 1;
      return { locale: tag.toLowerCase().split('-')[0], q, index };
    })
    .filter((item) => Number.isFinite(item.q) && item.q > 0 && item.q <= 1)
    .sort((a, b) => b.q - a.q || a.index - b.index);
  for (const item of preferences) if (supported.includes(item.locale)) return item.locale;
  return fallback;
}
export function browserLocale(acceptLanguage) {
  return preferredLocale(locales, defaultLocale, acceptLanguage);
}
// ISO 3166-1 alpha-2 only; Cloudflare XX/T1 and malformed hints use the browser.
const countries = new Set(
  'AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS YE YT ZA ZM ZW'.split(
    ' ',
  ),
);
export function resolveLocale(preference, country, acceptLanguage) {
  if (isLocale(preference)) return preference;
  const code = typeof country === 'string' ? country.trim().toUpperCase() : '';
  if (countries.has(code)) return code === 'TR' ? 'tr' : code === 'RU' ? 'ru' : 'en';
  return browserLocale(acceptLanguage);
}
export function translator(locale, messages) {
  return (source, values = {}) =>
    (messages[source]?.[locale] ?? source).replace(/\{(\w+)\}/g, (match, key) =>
      String(values[key] ?? match),
    );
}

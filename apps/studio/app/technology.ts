import type { Lang } from "./copy.ts";

export const technologies = {
  cloudflare: [
    "Cloudflare",
    "https://www.cloudflare.com/",
    "İçerik dağıtımı ve ağ güvenliği",
    "Content delivery and network security",
    "Доставка контента и защита сети",
  ],
  hetzner: [
    "Hetzner",
    "https://www.hetzner.com/",
    "Uygulama ve sunucu altyapısı",
    "Application hosting and infrastructure",
    "Серверная инфраструктура",
  ],
  netmetric: [
    "NetMetric",
    "https://github.com/Huzstudio/netmetric",
    ".NET uygulamalarında performans takibi",
    "Performance metrics for .NET",
    "Метрики производительности .NET",
  ],
  github: [
    "GitHub",
    "https://github.com/huzstudio",
    "Açık kaynak projelerimiz ve kod paylaşımı",
    "Our open source projects and code",
    "Наши проекты с открытым кодом",
  ],
  react: [
    "React",
    "https://react.dev/",
    "Etkileşimli kullanıcı arayüzleri",
    "Interactive user interfaces",
    "Интерактивные интерфейсы",
  ],
  postgresql: [
    "PostgreSQL",
    "https://www.postgresql.org/",
    "İlişkisel veri yönetimi",
    "Relational data storage",
    "Реляционные базы данных",
  ],
  docker: [
    "Docker",
    "https://www.docker.com/",
    "Uygulamaları konteynerlerde çalıştırma",
    "Running applications in containers",
    "Запуск приложений в контейнерах",
  ],
  rust: [
    "Rust",
    "https://rust-lang.org/",
    "Bellek güvenliğine odaklanan sistemler",
    "Memory-safe systems programming",
    "Системное программирование",
  ],
  suna: [
    "Suna",
    "https://suna.huzstudio.com/",
    "Ortak tasarım dili ve React bileşenleri",
    "Design tokens and React components",
    "Дизайн-токены и компоненты React",
  ],
  dotnet: [
    ".NET",
    "https://dotnet.microsoft.com/",
    "Web servisleri ve API geliştirme",
    "Web services and APIs",
    "Веб-сервисы и API",
  ],
} as const;
export function technologyCards(lang: Lang) {
  const index = { tr: 2, en: 3, ru: 4 }[lang];
  return Object.fromEntries(
    Object.entries(technologies).map(([key, values]) => [
      key,
      {
        label: values[0],
        title: values[index],
        href: values[1],
        image: "/tech/" + key + ".svg",
      },
    ]),
  );
}

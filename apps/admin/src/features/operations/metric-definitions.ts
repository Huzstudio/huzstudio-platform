export const metricDefinitions = {
  traffic: [
    { id: 'requests', title: 'İstek hızı', unit: 'istek/sn' },
    { id: 'errors', title: 'Sunucu hata oranı', unit: '%' },
    { id: 'p50', title: 'p50 yanıt süresi', unit: 'sn' },
    { id: 'p95', title: 'p95 yanıt süresi', unit: 'sn' },
    { id: 'p99', title: 'p99 yanıt süresi', unit: 'sn' },
    { id: '2xx', title: '2xx yanıtları', unit: 'istek/sn' },
    { id: '3xx', title: '3xx yanıtları', unit: 'istek/sn' },
    { id: '4xx', title: '4xx yanıtları', unit: 'istek/sn' },
    { id: '5xx', title: '5xx yanıtları', unit: 'istek/sn' },
  ],
  resources: [
    { id: 'cpu', title: 'Uygulama CPU kullanımı', unit: '%' },
    { id: 'memory', title: 'Uygulama belleği', unit: 'MiB', scale: 1 / 1048576 },
    { id: 'ready', title: 'Readiness ölçümü', unit: 'durum' },
    { id: 'sampleAge', title: 'Kaynak ölçümünün yaşı', unit: 'sn' },
  ],
  database: [
    { id: 'available', title: 'Veritabanı ölçümü erişimi', unit: 'durum' },
    { id: 'bytes', title: 'Veritabanı boyutu', unit: 'MiB', scale: 1 / 1048576 },
    { id: 'connections', title: 'Veritabanı bağlantıları', unit: 'bağlantı' },
    { id: 'commits', title: 'Başarılı işlem hızı', unit: 'işlem/sn' },
    { id: 'rollbacks', title: 'Geri alınan işlem hızı', unit: 'işlem/sn' },
    { id: 'deadlocks', title: 'Deadlock hızı', unit: 'olay/sn' },
    { id: 'cacheRatio', title: 'Blok önbelleği isabeti', unit: '%' },
    { id: 'sampleAge', title: 'Veritabanı ölçümünün yaşı', unit: 'sn' },
  ],
} satisfies Record<string, { id: string; title: string; unit: string; scale?: number }[]>;

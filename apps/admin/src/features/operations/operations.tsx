'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Tabs } from '@cloudflare/kumo/components/tabs';
import { PageHeading } from '@/components/page-heading';
import { Choice } from '@/components/choice';
import { services, windows } from './service-options';
import { ServiceHealth } from './service-health';
import { MetricsView } from './metrics-view';
import { SlowEndpoints } from './slow-endpoints';
import { Logs } from './logs';
import { Alerts } from './alerts';
const tabs = [
  { value: 'overview', label: 'Genel durum' },
  { value: 'traffic', label: 'Trafik ve performans' },
  { value: 'logs', label: 'Loglar' },
  { value: 'resources', label: 'CPU ve bellek' },
  { value: 'database', label: 'Veritabanı' },
  { value: 'alerts', label: 'Uyarılar' },
];
export function Operations() {
  const [service, setService] = useState(services[0].value);
  const [window, setWindow] = useState('15m');
  const [tab, setTab] = useState('overview');
  const [revision, setRevision] = useState(0);
  return (
    <>
      <PageHeading
        title="Operasyon"
        description="Servis sağlığı, trafik, performans, loglar, kaynaklar ve uyarılar için merkezi izleme."
        action={<Button onClick={() => setRevision((v) => v + 1)}>Yenile</Button>}
      />
      <div className="mb-6 flex flex-wrap gap-4">
        <Choice label="Servis" value={service} onChange={setService} options={services} />
        <Choice label="Zaman aralığı" value={window} onChange={setWindow} options={windows} />
      </div>
      <Tabs
        variant="underline"
        tabs={tabs}
        value={tab}
        onValueChange={setTab}
        labels={{ scrollStart: 'Önceki sekmeler', scrollEnd: 'Sonraki sekmeler' }}
      />
      <section
        key={service + '-' + window + '-' + tab + '-' + revision}
        className="mt-6 space-y-6"
        aria-label={tabs.find((item) => item.value === tab)?.label}
      >
        {tab === 'overview' && (
          <>
            <ServiceHealth service={service} />
            <MetricsView service={service} window={window} view="traffic" compact />
            <SlowEndpoints service={service} />
          </>
        )}
        {tab === 'traffic' && (
          <>
            <MetricsView service={service} window={window} view="traffic" />
            <SlowEndpoints service={service} />
          </>
        )}
        {tab === 'logs' && <Logs service={service} window={window} />}
        {(tab === 'resources' || tab === 'database') && (
          <MetricsView service={service} window={window} view={tab} />
        )}
        {tab === 'alerts' && <Alerts service={service} window={window} />}
      </section>
      <p className="mt-6 text-sm text-kumo-subtle">
        Veriler otomatik olarak sağlıklı kabul edilmez. Yenile son ölçümleri alır; örnek zamanını ve
        veri eksiklerini kontrol edin. Denetim kayıtları ayrı ekrandadır.
      </p>
    </>
  );
}

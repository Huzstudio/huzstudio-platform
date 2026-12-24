'use client';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Table } from '@cloudflare/kumo/components/table';
export function DataTable<T>({
  rows,
  columns,
  rowKey,
  empty = 'Henüz kayıt bulunmuyor.',
}: {
  rows: T[];
  columns: { label: string; render: (row: T) => React.ReactNode }[];
  rowKey: (row: T) => string;
  empty?: string;
}) {
  return (
    <LayerCard className="overflow-x-auto">
      <Table className="w-full text-sm">
        <Table.Header>
          <Table.Row>
            {columns.map((column) => (
              <Table.Head key={column.label} className="text-sm font-medium">
                {column.label}
              </Table.Head>
            ))}
          </Table.Row>
        </Table.Header>
        <Table.Body>
          {rows.map((row) => (
            <Table.Row key={rowKey(row)}>
              {columns.map((column) => (
                <Table.Cell key={column.label} className="text-sm">
                  {column.render(row)}
                </Table.Cell>
              ))}
            </Table.Row>
          ))}
        </Table.Body>
      </Table>
      {rows.length === 0 && <p className="px-6 py-12 text-center text-kumo-subtle">{empty}</p>}
    </LayerCard>
  );
}

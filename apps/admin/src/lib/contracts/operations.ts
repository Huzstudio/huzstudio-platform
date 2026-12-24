import { z } from 'zod';
const sample = z.tuple([z.number(), z.string()]);
export const vectorSchema = z.object({
  status: z.literal('success'),
  data: z.object({
    resultType: z.literal('vector'),
    result: z.array(z.object({ metric: z.record(z.string(), z.string()), value: sample })),
  }),
});
export const logsSchema = z.object({
  status: z.literal('success'),
  data: z.object({
    resultType: z.literal('streams'),
    result: z.array(
      z.object({
        stream: z.record(z.string(), z.string()),
        values: z.array(z.tuple([z.string(), z.string()])),
      }),
    ),
  }),
});
export function numericSample(value: string): number | null {
  if (!value.trim()) return null;
  const number = Number(value);
  return Number.isFinite(number) ? number : null;
}

export const matrixSchema = z.object({
  status: z.literal('success'),
  data: z.object({
    resultType: z.literal('matrix'),
    result: z.array(
      z.object({
        metric: z.record(z.string(), z.string()),
        values: z.array(z.tuple([z.number(), z.string()])),
      }),
    ),
  }),
});
export const healthSchema = z.array(
  z.object({
    service: z.string(),
    liveness: z.enum(['healthy', 'unhealthy', 'unreachable', 'unconfigured']),
    readiness: z.enum(['healthy', 'unhealthy', 'unreachable', 'unconfigured']),
    checkedAt: z.string(),
  }),
);
export const alertsSchema = z.object({
  items: z.array(
    z.object({
      name: z.string(),
      service: z.string(),
      state: z.string(),
      severity: z.string(),
      summary: z.string(),
      holdSeconds: z.number(),
      lastEvaluation: z.string(),
      health: z.string(),
      activeAt: z.string().nullable(),
    }),
  ),
});
export type MetricMatrix = z.infer<typeof matrixSchema>;

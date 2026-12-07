import type { EntityDto } from '@abp/ng.core';

export interface MetricasIntegracionDto {
  totalLlamadas?: number;
  exitosas?: number;
  noEncontradas?: number;
  limiteDeConsultas?: number;
  proveedorNoDisponible?: number;
  errores?: number;
  tasaExito?: number;
  duracionPromedioMs?: number;
  porTipo: MetricaPorTipoDto[];
}

export interface MetricasIntegracionInputDto {
  desde?: string | null;
  hasta?: string | null;
}

export interface MetricaPorTipoDto {
  tipo?: TipoLlamadaExterna;
  total?: number;
  exitosas?: number;
  duracionPromedioMs?: number;
}

export type TipoLlamadaExterna = 'CodigoBarras' | 'TextoLibre';

import type { EntityDto } from '@abp/ng.core';
import type { EstadoEvaluacionPreferencias } from '../preferencias/models';
import type { EstadoItemDespensa } from './estado-item-despensa.enum';
import type { EstadoVencimientoItem } from './estado-vencimiento-item.enum';

export interface ActualizarNotaDespensaItemDto {
  nota?: string | null;
}

export interface CreateDespensaItemDto {
  productoId: string;
  cantidad?: number | null;
  unidad?: string | null;
  fechaVencimiento?: string | null;
}

export interface DespensaItemDto extends EntityDto<string> {
  productoId?: string;
  nombreProducto?: string | null;
  cantidad?: number | null;
  unidad?: string | null;
  fechaVencimiento?: string | null;
  estado?: EstadoItemDespensa;
  nota?: string | null;
  estadoVencimiento?: EstadoVencimientoItem;
  diasParaVencer?: number | null;
  advertenciaVencimiento?: string | null;
  estadoPreferencias?: EstadoEvaluacionPreferencias | null;
  coincidenciasPreferencias: string[];
  mostrarAlertasPreferencias?: boolean;
}

export interface UpdateDespensaItemDto {
  cantidad?: number | null;
  unidad?: string | null;
  fechaVencimiento?: string | null;
}

import { mapEnumToOptions } from '@abp/ng.core';

export enum EstadoVencimientoItem {
  SinFecha = 'SinFecha',
  Vencido = 'Vencido',
  VenceHoy = 'VenceHoy',
  ProximoAVencer = 'ProximoAVencer',
  Vigente = 'Vigente',
}

export const estadoVencimientoItemOptions = mapEnumToOptions(EstadoVencimientoItem);

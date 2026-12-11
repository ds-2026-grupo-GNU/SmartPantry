import type { EntityDto } from '@abp/ng.core';

export interface CreateProductoDto {
  nombre: string;
  codigoBarras?: string | null;
  marca?: string | null;
  categorias?: string | null;
  ingredientes?: string | null;
  alergenos?: string | null;
  nutriScore?: string | null;
  nova?: number | null;
}

export interface GuardarProductoExternoDto {
  codigoBarras: string;
  nombre: string;
  marca?: string | null;
  imagenUrl?: string | null;
  categorias?: string | null;
  ingredientes?: string | null;
  alergenos?: string | null;
  nutriScore?: string | null;
  nova?: number | null;
}

export interface ProductoDto extends EntityDto<string> {
  nombre?: string;
  codigoBarras?: string | null;
  marca?: string | null;
  imagenUrl?: string | null;
  categorias?: string | null;
  ingredientes?: string | null;
  alergenos?: string | null;
  nutriScore?: string | null;
  nova?: number | null;
  fuenteDatos?: string | null;
  fechaConsulta?: string | null;
}

export interface UpdateProductoDto {
  nombre: string;
  marca?: string | null;
  categorias?: string | null;
  ingredientes?: string | null;
  alergenos?: string | null;
  nutriScore?: string | null;
  nova?: number | null;
}

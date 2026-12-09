import type { EstadoConsultaProductoExterno } from './estado-consulta-producto-externo.enum';

export interface BuscarProductoExternoDto {
  consulta: string;
  maxResultados?: number;
  pagina?: number;
}

export interface ConsultarProductoExternoDto {
  codigoBarras: string;
}

export interface ProductoExternoDto {
  estado?: EstadoConsultaProductoExterno;
  codigoBarras?: string | null;
  nombre?: string | null;
  marca?: string | null;
  imagenUrl?: string | null;
  categorias?: string | null;
  ingredientes?: string | null;
  alergenos?: string | null;
  nutriScore?: string | null;
  nova?: number | null;
}

export interface ResultadoBusquedaExternaDto {
  estado?: EstadoConsultaProductoExterno;
  productos: ProductoExternoDto[];
  consulta?: string | null;
  total?: number | null;
  pagina?: number;
  tamanoPagina?: number;
}

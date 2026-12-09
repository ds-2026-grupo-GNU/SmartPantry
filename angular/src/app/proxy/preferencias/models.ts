export interface ActualizarPreferenciaAlimentariaDto {
  alergenos?: string[] | null;
  ingredientes?: string[] | null;
  mostrarAlertas?: boolean;
  diasUmbralVencimiento?: number;
}

export interface EvaluarProductoExternoDto {
  alergenos?: string | null;
  ingredientes?: string | null;
}

export interface EvaluacionProductoDto {
  productoId?: string;
  estado?: EstadoEvaluacionPreferencias;
  coincidencias: string[];
  mostrarAlertas?: boolean;
}

export type EstadoEvaluacionPreferencias =
  | 'SinPreferencias'
  | 'SinCoincidencias'
  | 'Coincidencia'
  | 'NoVerificable';

export interface PreferenciaAlimentariaDto {
  alergenos: string[];
  ingredientes: string[];
  mostrarAlertas?: boolean;
  diasUmbralVencimiento?: number;
  tienePreferencias?: boolean;
}

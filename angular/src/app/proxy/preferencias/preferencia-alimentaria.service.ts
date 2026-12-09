import type {
  ActualizarPreferenciaAlimentariaDto,
  EvaluacionProductoDto,
  EvaluarProductoExternoDto,
  PreferenciaAlimentariaDto,
} from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class PreferenciaAlimentariaService {
  private restService = inject(RestService);
  apiName = 'Default';

  evaluarProducto = (productoId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, EvaluacionProductoDto>({
      method: 'POST',
      headers: { Accept: 'application/json' },
      url: `/api/app/preferencia-alimentaria/evaluar-producto/${productoId}`,
    },
    { apiName: this.apiName,...config });

  evaluarProductoExterno = (input: EvaluarProductoExternoDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, EvaluacionProductoDto>({
      method: 'POST',
      headers: { Accept: 'application/json' },
      url: '/api/app/preferencia-alimentaria/evaluar-producto-externo',
      body: input,
    },
    { apiName: this.apiName,...config });

  get = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PreferenciaAlimentariaDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/preferencia-alimentaria',
    },
    { apiName: this.apiName,...config });

  update = (input: ActualizarPreferenciaAlimentariaDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, PreferenciaAlimentariaDto>({
      method: 'PUT',
      headers: { Accept: 'application/json' },
      url: '/api/app/preferencia-alimentaria',
      body: input,
    },
    { apiName: this.apiName,...config });
}

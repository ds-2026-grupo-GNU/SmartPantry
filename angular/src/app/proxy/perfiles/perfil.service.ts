import type { FotoPerfilDto, UpdateFotoPerfilDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class PerfilService {
  private restService = inject(RestService);
  apiName = 'Default';

  getFoto = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, FotoPerfilDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/perfil/foto',
    },
    { apiName: this.apiName,...config });

  removeFoto = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/perfil/foto',
    },
    { apiName: this.apiName,...config });

  updateFoto = (input: UpdateFotoPerfilDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, FotoPerfilDto>({
      method: 'PUT',
      headers: { Accept: 'application/json' },
      url: '/api/app/perfil/foto',
      body: input,
    },
    { apiName: this.apiName,...config });
}

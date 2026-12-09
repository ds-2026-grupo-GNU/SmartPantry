import type { MetricasIntegracionDto, MetricasIntegracionInputDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class MetricasIntegracionService {
  private restService = inject(RestService);
  apiName = 'Default';

  get = (input: MetricasIntegracionInputDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, MetricasIntegracionDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/metricas-integracion',
      params: { desde: input.desde, hasta: input.hasta },
    },
    { apiName: this.apiName,...config });
}

import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CoreModule } from '@abp/ng.core';

import { MetricasIntegracionService } from '../proxy/integracion-externa/metricas-integracion.service';
import { MetricasIntegracionDto } from '../proxy/integracion-externa/models';

@Component({
  selector: 'app-integration-metrics',
  standalone: true,
  imports: [CommonModule, CoreModule, ReactiveFormsModule],
  templateUrl: './integration-metrics.component.html',
})
export class IntegrationMetricsComponent implements OnInit {
  private readonly metricasService = inject(MetricasIntegracionService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  cargando = true;
  error = false;
  metricas: MetricasIntegracionDto | null = null;

  readonly form = this.fb.group({
    desde: [this.formatearFecha(this.haceDias(29))],
    hasta: [this.formatearFecha(new Date())],
  });

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando = true;
    this.error = false;

    const valores = this.form.getRawValue();

    this.metricasService
      .get({
        desde: this.aIso(valores.desde),
        hasta: this.aIso(valores.hasta),
      })
      .subscribe({
        next: (metricas) => {
          this.metricas = metricas;
          this.cargando = false;
          this.cdr.detectChanges();
        },
        error: () => {
          this.error = true;
          this.cargando = false;
          this.cdr.detectChanges();
        },
      });
  }

  private haceDias(dias: number): Date {
    const fecha = new Date();
    fecha.setDate(fecha.getDate() - dias);
    return fecha;
  }

  private formatearFecha(fecha: Date): string {
    return fecha.toISOString().split('T')[0];
  }

  private aIso(fecha: string | null | undefined): string | null {
    return fecha ? new Date(`${fecha}T00:00:00Z`).toISOString() : null;
  }
}

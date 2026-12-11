import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CoreModule } from '@abp/ng.core';

import { PreferenciaAlimentariaService } from '../proxy/preferencias/preferencia-alimentaria.service';
import { PreferenciaAlimentariaDto } from '../proxy/preferencias/models';

@Component({
  selector: 'app-preferences',
  standalone: true,
  imports: [CommonModule, CoreModule, ReactiveFormsModule],
  templateUrl: './preferences.component.html',
})
export class PreferencesComponent implements OnInit {
  private readonly preferenciasService = inject(PreferenciaAlimentariaService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  cargando = true;
  guardando = false;
  guardado = false;
  error = false;
  tienePreferencias = false;

  readonly form = this.fb.group({
    alergenos: [''],
    ingredientes: [''],
    mostrarAlertas: [true],
    diasUmbralVencimiento: [3, [Validators.required, Validators.min(1), Validators.max(30)]],
  });

  ngOnInit(): void {
    this.cargar();
  }

  guardar(): void {
    if (this.form.invalid || this.guardando) {
      return;
    }

    this.guardando = true;
    this.guardado = false;
    this.error = false;

    const valores = this.form.getRawValue();

    this.preferenciasService
      .update({
        alergenos: this.dividirTerminos(valores.alergenos),
        ingredientes: this.dividirTerminos(valores.ingredientes),
        mostrarAlertas: !!valores.mostrarAlertas,
        diasUmbralVencimiento: Number(valores.diasUmbralVencimiento),
      })
      .subscribe({
        next: (preferencias) => {
          this.aplicar(preferencias);
          this.guardando = false;
          this.guardado = true;
          this.cdr.detectChanges();
        },
        error: () => {
          this.guardando = false;
          this.error = true;
          this.cdr.detectChanges();
        },
      });
  }

  private cargar(): void {
    this.cargando = true;
    this.error = false;

    this.preferenciasService.get().subscribe({
      next: (preferencias) => {
        this.aplicar(preferencias);
        this.cargando = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.cargando = false;
        this.error = true;
        this.cdr.detectChanges();
      },
    });
  }

  private aplicar(preferencias: PreferenciaAlimentariaDto): void {
    this.tienePreferencias = !!preferencias.tienePreferencias;
    this.form.patchValue({
      alergenos: (preferencias.alergenos ?? []).join(', '),
      ingredientes: (preferencias.ingredientes ?? []).join(', '),
      mostrarAlertas: preferencias.mostrarAlertas ?? true,
      diasUmbralVencimiento: preferencias.diasUmbralVencimiento ?? 3,
    });
  }

  private dividirTerminos(valor: string | null | undefined): string[] {
    return (valor ?? '')
      .split(',')
      .map((termino) => termino.trim())
      .filter((termino) => termino.length > 0);
  }
}

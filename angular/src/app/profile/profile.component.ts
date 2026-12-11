import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { CoreModule } from '@abp/ng.core';

import { PerfilService } from '../proxy/perfiles/perfil.service';

export const TIPOS_FOTO_PERMITIDOS = ['image/png', 'image/jpeg', 'image/webp'];
export const MAX_BYTES_FOTO = 256 * 1024;

type ErrorFoto = 'InvalidType' | 'TooLarge' | 'Error' | null;
type ExitoFoto = 'Saved' | 'Removed' | null;

/**
 * RF-02: foto de perfil opcional. Nombre y correo se editan desde /account/manage (ABP).
 */
@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, CoreModule, RouterModule],
  templateUrl: './profile.component.html',
})
export class ProfileComponent implements OnInit {
  private readonly perfilService = inject(PerfilService);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly tiposPermitidos = TIPOS_FOTO_PERMITIDOS.join(',');

  cargando = true;
  procesando = false;
  fotoGuardada: string | null = null;
  fotoSeleccionada: string | null = null;
  error: ErrorFoto = null;
  exito: ExitoFoto = null;

  get preview(): string | null {
    return this.fotoSeleccionada ?? this.fotoGuardada;
  }

  ngOnInit(): void {
    this.cargar();
  }

  onArchivoSeleccionado(event: Event): void {
    const input = event.target as HTMLInputElement;
    const archivo = input.files?.[0];
    this.exito = null;

    if (!archivo) {
      return;
    }

    const errorValidacion = this.validarArchivo(archivo);
    if (errorValidacion) {
      this.error = errorValidacion;
      this.fotoSeleccionada = null;
      input.value = '';
      return;
    }

    this.error = null;
    const lector = new FileReader();
    lector.onload = () => {
      this.fotoSeleccionada = lector.result as string;
      this.cdr.detectChanges();
    };
    lector.onerror = () => {
      this.error = 'Error';
      this.cdr.detectChanges();
    };
    lector.readAsDataURL(archivo);
  }

  validarArchivo(archivo: Pick<File, 'type' | 'size'>): ErrorFoto {
    if (!TIPOS_FOTO_PERMITIDOS.includes(archivo.type)) {
      return 'InvalidType';
    }

    if (archivo.size > MAX_BYTES_FOTO) {
      return 'TooLarge';
    }

    return null;
  }

  guardar(): void {
    if (!this.fotoSeleccionada || this.procesando) {
      return;
    }

    this.iniciar();
    this.perfilService.updateFoto({ fotoDataUrl: this.fotoSeleccionada }).subscribe({
      next: (foto) => {
        this.fotoGuardada = foto.fotoDataUrl ?? null;
        this.fotoSeleccionada = null;
        this.terminar('Saved');
      },
      error: () => this.fallar(),
    });
  }

  quitar(): void {
    if (this.procesando) {
      return;
    }

    if (!this.fotoGuardada) {
      this.fotoSeleccionada = null;
      return;
    }

    this.iniciar();
    this.perfilService.removeFoto().subscribe({
      next: () => {
        this.fotoGuardada = null;
        this.fotoSeleccionada = null;
        this.terminar('Removed');
      },
      error: () => this.fallar(),
    });
  }

  private cargar(): void {
    this.cargando = true;
    this.error = null;

    this.perfilService.getFoto().subscribe({
      next: (foto) => {
        this.fotoGuardada = foto.fotoDataUrl ?? null;
        this.cargando = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.cargando = false;
        this.error = 'Error';
        this.cdr.detectChanges();
      },
    });
  }

  private iniciar(): void {
    this.procesando = true;
    this.error = null;
    this.exito = null;
  }

  private terminar(exito: ExitoFoto): void {
    this.procesando = false;
    this.exito = exito;
    this.cdr.detectChanges();
  }

  private fallar(): void {
    this.procesando = false;
    this.error = 'Error';
    this.cdr.detectChanges();
  }
}

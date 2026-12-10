
import { Component, OnInit, ChangeDetectorRef, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CoreModule, ListService, PagedResultDto } from '@abp/ng.core';
import { ThemeSharedModule, ConfirmationService, Confirmation } from '@abp/ng.theme.shared';

import { DespensaItemService } from '../proxy/despensa/despensa-item.service';
import { DespensaItemDto } from '../proxy/despensa/models';
import { EstadoItemDespensa } from '../proxy/despensa/estado-item-despensa.enum';
import { EstadoVencimientoItem } from '../proxy/despensa/estado-vencimiento-item.enum';

import { ProductoService } from '../proxy/productos/producto.service';
import { ProductoDto } from '../proxy/productos/models';

import { EMPTY, catchError } from 'rxjs';

@Component({
  selector: 'app-my-pantry',
  standalone: true,
  imports: [CommonModule, CoreModule, ReactiveFormsModule, ThemeSharedModule],
  providers: [ListService],
  templateUrl: './my-pantry.component.html',
  styleUrl: './my-pantry.component.scss',
})
export class MyPantryComponent implements OnInit {
  public readonly list = inject(ListService);

  private readonly despensaItemService = inject(DespensaItemService);
  private readonly productoService = inject(ProductoService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly fb = inject(FormBuilder);
  private readonly confirmation = inject(ConfirmationService);

  items = { items: [], totalCount: 0 } as PagedResultDto<DespensaItemDto>;
  isLoading = true;
  hasError = false;

  isModalOpen = false;
  form!: FormGroup;
  productos: ProductoDto[] = [];
  selectedItem: DespensaItemDto | null = null;
  estados = EstadoItemDespensa;
  estadosVencimiento = EstadoVencimientoItem;

  // RF-14: nota privada por ítem.
  isNoteModalOpen = false;
  noteForm!: FormGroup;
  noteItem: DespensaItemDto | null = null;

  ngOnInit() {
    this.buildForm();

    const streamCreator = (query: any) =>
      this.despensaItemService
        .getList(query, { skipHandleError: true })
        .pipe(
          catchError((error: any) => {
            console.error('Error al cargar la despensa:', error);

            this.hasError = true;
            this.isLoading = false;
            this.cdr.detectChanges();

            return EMPTY;
          })
        );

    this.list.hookToQuery(streamCreator).subscribe({
      next: (response) => {
        this.items = response as PagedResultDto<DespensaItemDto>;
        this.hasError = false;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });

    this.list.get();
    this.loadProductos();
  }

  loadProductos() {
    this.productoService
      .getList(
        { maxResultCount: 1000, skipCount: 0 } as any,
        { skipHandleError: true }
      )
      .subscribe({
        next: (res: any) => {
          this.productos = res.items || [];
        },
        error: (error: any) => {
          console.error('Error al cargar los productos:', error);
          this.productos = [];
        },
      });
  }

  loadItems(): void {
    this.isLoading = true;
    this.hasError = false;
    this.list.get();
  }

  createItem(): void {
    this.selectedItem = null;

    if (!this.form) {
      this.buildForm();
    } else {
      this.form.reset({
        productoId: null,
        cantidad: null,
        unidad: null,
        fechaVencimiento: null,
      });
    }

    this.isModalOpen = true;
  }

  buildForm(): void {
    this.form = this.fb.group({
      productoId: [null, Validators.required],
      cantidad: [null, [Validators.min(0)]],
      unidad: [null, Validators.maxLength(50)],
      fechaVencimiento: [null],
    });

    this.noteForm = this.fb.group({
      nota: [null, Validators.maxLength(1000)],
    });
  }

  save(): void {
    if (this.form.invalid) {
      return;
    }

    const payload = {
      ...this.form.value,
      fechaVencimiento: this.form.value.fechaVencimiento || null,
    };

    const request = this.selectedItem?.id
      ? this.despensaItemService.update(this.selectedItem.id, payload)
      : this.despensaItemService.create(payload);

    request.subscribe({
      next: () => {
        this.isModalOpen = false;
        this.form.reset();
        this.list.get();
      },
      error: (err: any) => {
        console.error('Error devuelto por el servidor:', err);
      },
    });
  }

  marcarComoConsumido(
    id: string | undefined,
    nombreProducto: string | null | undefined
  ): void {
    if (!id) {
      return;
    }

    const nombreSeguro = nombreProducto || 'este producto';

    this.confirmation
      .warn(
        `¿Estás seguro de que deseas marcar "${nombreSeguro}" como consumido?`,
        'Confirmar acción'
      )
      .subscribe((status: Confirmation.Status) => {
        if (status === Confirmation.Status.confirm) {
          this.despensaItemService.marcarComoConsumido(id).subscribe({
            next: () => {
              this.list.get();
            },
            error: (err: any) => {
              console.error('Error al marcar como consumido:', err);
            },
          });
        }
      });
  }

  deleteItem(
    id: string | undefined,
    nombreProducto: string | null | undefined
  ): void {
    if (!id) {
      return;
    }

    const nombreSeguro = nombreProducto || 'este producto';

    this.confirmation
      .warn(
        `¿Estás seguro de que deseas eliminar "${nombreSeguro}" de tu despensa?`,
        'Confirmar eliminación'
      )
      .subscribe((status: Confirmation.Status) => {
        if (status === Confirmation.Status.confirm) {
          this.despensaItemService.delete(id).subscribe(() => {
            this.list.get();
          });
        }
      });
  }

  editItem(item: DespensaItemDto): void {
    this.selectedItem = item;

    let fechaFormateada = null;

    if (item.fechaVencimiento) {
      fechaFormateada = new Date(item.fechaVencimiento)
        .toISOString()
        .split('T')[0];
    }

    this.form.patchValue({
      productoId: item.productoId,
      cantidad: item.cantidad,
      unidad: item.unidad,
      fechaVencimiento: fechaFormateada,
    });

    this.isModalOpen = true;
  }

  editNote(item: DespensaItemDto): void {
    this.noteItem = item;
    this.noteForm.reset({ nota: item.nota ?? null });
    this.isNoteModalOpen = true;
  }

  saveNote(): void {
    if (!this.noteItem?.id || this.noteForm.invalid) {
      return;
    }

    this.despensaItemService
      .actualizarNota(this.noteItem.id, { nota: this.noteForm.value.nota })
      .subscribe({
        next: () => {
          this.isNoteModalOpen = false;
          this.list.get();
        },
        error: (err: any) => {
          console.error('Error al guardar la nota:', err);
        },
      });
  }

  estadoVencimientoClase(estado?: EstadoVencimientoItem): string {
    switch (estado) {
      case EstadoVencimientoItem.Vencido:
        return 'bg-danger';
      case EstadoVencimientoItem.VenceHoy:
        return 'bg-warning text-dark';
      case EstadoVencimientoItem.ProximoAVencer:
        return 'bg-info text-dark';
      default:
        return 'bg-secondary';
    }
  }

  estadoVencimientoTexto(estado?: EstadoVencimientoItem, dias?: number | null): string {
    switch (estado) {
      case EstadoVencimientoItem.Vencido:
        return '::Pantry:Expired';
      case EstadoVencimientoItem.VenceHoy:
        return '::Pantry:ExpiresToday';
      case EstadoVencimientoItem.ProximoAVencer:
        return dias === null || dias === undefined
          ? '::Pantry:NoDate'
          : '::Pantry:ExpiresIn';
      default:
        return '::Pantry:NoDate';
    }
  }

  // RF-12: sólo se muestran avisos accionables y si el usuario habilitó las alertas.
  mostrarAdvertenciaPreferencias(item: DespensaItemDto): boolean {
    if (item.mostrarAlertasPreferencias === false) {
      return false;
    }

    return (
      item.estadoPreferencias === 'Coincidencia' ||
      item.estadoPreferencias === 'NoVerificable'
    );
  }

  advertenciaPreferenciasClase(item: DespensaItemDto): string {
    return item.estadoPreferencias === 'Coincidencia'
      ? 'bg-danger'
      : 'bg-warning text-dark';
  }
}

import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CoreModule } from '@abp/ng.core';

import { CatalogoExternoService } from '../proxy/catalogo-externo/catalogo-externo.service';
import {
  ProductoExternoDto,
  ResultadoBusquedaExternaDto,
} from '../proxy/catalogo-externo/models';
import { EstadoConsultaProductoExterno } from '../proxy/catalogo-externo/estado-consulta-producto-externo.enum';
import { ProductoService } from '../proxy/productos/producto.service';

type ModoBusqueda = 'codigo' | 'texto';

@Component({
  selector: 'app-product-search',
  standalone: true,
  imports: [CommonModule, CoreModule, ReactiveFormsModule],
  templateUrl: './product-search.component.html',
  styleUrl: './product-search.component.scss',
})
export class ProductSearchComponent {
  private readonly catalogoService = inject(CatalogoExternoService);
  private readonly productoService = inject(ProductoService);
  private readonly fb = inject(FormBuilder);

  modo: ModoBusqueda = 'codigo';
  buscando = false;
  mensaje: string | null = null;
  mensajeEsError = false;

  productos: ProductoExternoDto[] = [];
  guardados = new Set<string>();

  readonly form = this.fb.group({
    codigoBarras: [null as string | null, [Validators.pattern(/^\d{8,14}$/)]],
    consulta: [null as string | null, [Validators.minLength(2), Validators.maxLength(100)]],
  });

  cambiarModo(modo: ModoBusqueda): void {
    this.modo = modo;
    this.limpiarResultados();
  }

  buscar(): void {
    if (this.buscando) {
      return;
    }

    this.limpiarResultados();

    if (this.modo === 'codigo') {
      const codigo = (this.form.value.codigoBarras ?? '').trim();
      if (!codigo) {
        this.form.get('codigoBarras')?.markAsTouched();
        return;
      }

      if (this.form.get('codigoBarras')?.invalid) {
        this.form.get('codigoBarras')?.markAsTouched();
        return;
      }

      this.buscarPorCodigo(codigo);
      return;
    }

    const consulta = (this.form.value.consulta ?? '').trim();
    if (consulta.length < 2) {
      this.form.get('consulta')?.markAsTouched();
      return;
    }

    this.buscarPorTexto(consulta);
  }

  guardar(producto: ProductoExternoDto): void {
    if (!producto.codigoBarras || !producto.nombre || this.guardados.has(producto.codigoBarras)) {
      return;
    }

    this.productoService
      .guardarDesdeExterno({
        codigoBarras: producto.codigoBarras,
        nombre: producto.nombre,
        marca: producto.marca ?? null,
        imagenUrl: producto.imagenUrl ?? null,
        categorias: producto.categorias ?? null,
        ingredientes: producto.ingredientes ?? null,
        alergenos: producto.alergenos ?? null,
        nutriScore: producto.nutriScore ?? null,
        nova: producto.nova ?? null,
      })
      .subscribe({
        next: () => {
          this.guardados.add(producto.codigoBarras as string);
          this.mensaje = '::Search:Saved';
          this.mensajeEsError = false;
        },
        error: () => {
          this.mensaje = '::Search:Unavailable';
          this.mensajeEsError = true;
        },
      });
  }

  puedeGuardar(producto: ProductoExternoDto): boolean {
    return !!producto.codigoBarras && !!producto.nombre;
  }

  private buscarPorCodigo(codigo: string): void {
    this.buscando = true;

    this.catalogoService.getPorCodigo({ codigoBarras: codigo }).subscribe({
      next: (resultado) => {
        this.buscando = false;

        if (resultado.estado === EstadoConsultaProductoExterno.Encontrado && resultado.nombre) {
          this.productos = [resultado];
          this.mensaje = null;
          return;
        }

        this.mensaje = this.mensajeParaEstado(resultado.estado);
        this.mensajeEsError = resultado.estado !== EstadoConsultaProductoExterno.NoEncontrado;
      },
      error: () => {
        this.buscando = false;
        this.mensaje = 'Search:Unavailable';
        this.mensajeEsError = true;
      },
    });
  }

  private buscarPorTexto(consulta: string): void {
    this.buscando = true;

    this.catalogoService
      .buscarPorTexto({ consulta, maxResultados: 10 })
      .subscribe({
        next: (resultado: ResultadoBusquedaExternaDto) => {
          this.buscando = false;
          this.productos = resultado.productos ?? [];

          if (this.productos.length > 0) {
            this.mensaje = null;
            return;
          }

          this.mensaje = this.mensajeParaEstado(resultado.estado);
          this.mensajeEsError =
            resultado.estado !== EstadoConsultaProductoExterno.NoEncontrado;
        },
        error: () => {
          this.buscando = false;
          this.mensaje = '::Search:Unavailable';
          this.mensajeEsError = true;
        },
      });
  }

  private mensajeParaEstado(estado?: EstadoConsultaProductoExterno): string {
    switch (estado) {
      case EstadoConsultaProductoExterno.LimiteDeConsultas:
        return '::Search:Limit';
      case EstadoConsultaProductoExterno.ProveedorNoDisponible:
        return '::Search:Unavailable';
      case EstadoConsultaProductoExterno.NoEncontrado:
      default:
        return '::Search:NoResults';
    }
  }

  private limpiarResultados(): void {
    this.productos = [];
    this.mensaje = null;
    this.mensajeEsError = false;
  }
}

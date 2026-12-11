import { ChangeDetectorRef, Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CoreModule } from '@abp/ng.core';
import { ThemeSharedModule } from '@abp/ng.theme.shared';

import { CatalogoExternoService } from '../proxy/catalogo-externo/catalogo-externo.service';
import {
  ProductoExternoDto,
  ResultadoBusquedaExternaDto,
} from '../proxy/catalogo-externo/models';
import { EstadoConsultaProductoExterno } from '../proxy/catalogo-externo/estado-consulta-producto-externo.enum';
import { ProductoService } from '../proxy/productos/producto.service';
import { PreferenciaAlimentariaService } from '../proxy/preferencias/preferencia-alimentaria.service';
import { EstadoEvaluacionPreferencias, EvaluacionProductoDto } from '../proxy/preferencias/models';

type ModoBusqueda = 'codigo' | 'texto';

@Component({
  selector: 'app-product-search',
  standalone: true,
  imports: [CommonModule, CoreModule, ReactiveFormsModule, ThemeSharedModule],
  templateUrl: './product-search.component.html',
  styleUrl: './product-search.component.scss',
})
export class ProductSearchComponent {
  private readonly catalogoService = inject(CatalogoExternoService);
  private readonly productoService = inject(ProductoService);
  private readonly preferenciasService = inject(PreferenciaAlimentariaService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  modo: ModoBusqueda = 'codigo';
  buscando = false;
  mensaje: string | null = null;
  mensajeEsError = false;

  productos: ProductoExternoDto[] = [];
  guardados = new Set<string>();
  evaluaciones = new Map<string, EvaluacionProductoDto>();

  // RF-06: estado de paginación de la búsqueda por texto.
  readonly tamanoPagina = 10;
  consultaActual = '';
  paginaActual = 1;
  totalResultados: number | null = null;

  // RF-07: detalle completo del producto externo.
  detalleProducto: ProductoExternoDto | null = null;
  isDetailModalOpen = false;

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
        next: (guardado) => {
          this.guardados.add(producto.codigoBarras as string);
          this.mensaje = '::Search:Saved';
          this.mensajeEsError = false;
          this.cdr.detectChanges();

          // RF-12: tras guardar, dejamos la evaluación del producto ya persistido.
          if (guardado?.id) {
            this.preferenciasService
              .evaluarProducto(guardado.id)
              .subscribe({
                next: (evaluacion) => {
                  this.evaluaciones.set(this.claveProducto(producto), evaluacion);
                  this.cdr.detectChanges();
                },
                error: () => undefined,
              });
          }
        },
        error: () => {
          this.mensaje = '::Search:Unavailable';
          this.mensajeEsError = true;
          this.cdr.detectChanges();
        },
      });
  }

  puedeGuardar(producto: ProductoExternoDto): boolean {
    return !!producto.codigoBarras && !!producto.nombre;
  }

  // RF-06: la paginación sólo aplica a la búsqueda por texto.
  get totalPaginas(): number | null {
    return this.totalResultados === null
      ? null
      : Math.max(1, Math.ceil(this.totalResultados / this.tamanoPagina));
  }

  get mostrarPaginacion(): boolean {
    return this.modo === 'texto' && this.productos.length > 0;
  }

  get puedeIrAnterior(): boolean {
    return this.paginaActual > 1;
  }

  get puedeIrSiguiente(): boolean {
    if (this.totalPaginas !== null) {
      return this.paginaActual < this.totalPaginas;
    }

    return this.productos.length === this.tamanoPagina;
  }

  irAPaginaAnterior(): void {
    if (!this.puedeIrAnterior || this.buscando) {
      return;
    }

    this.buscarPorTexto(this.consultaActual, this.paginaActual - 1);
  }

  irAPaginaSiguiente(): void {
    if (!this.puedeIrSiguiente || this.buscando) {
      return;
    }

    this.buscarPorTexto(this.consultaActual, this.paginaActual + 1);
  }

  // RF-07 / RF-09: el detalle sólo muestra datos informados por el proveedor.
  abrirDetalle(producto: ProductoExternoDto): void {
    this.detalleProducto = producto;
    this.isDetailModalOpen = true;

    // RF-12: evaluar "al abrir" el detalle, sin necesidad de guardar el producto.
    this.preferenciasService
      .evaluarProductoExterno({
        alergenos: producto.alergenos ?? null,
        ingredientes: producto.ingredientes ?? null,
      })
      .subscribe({
        next: (evaluacion) => {
          this.evaluaciones.set(this.claveProducto(producto), evaluacion);
          this.cdr.detectChanges();
        },
        error: () => undefined,
      });
  }

  evaluacionDe(producto: ProductoExternoDto): EvaluacionProductoDto | undefined {
    return this.evaluaciones.get(this.claveProducto(producto));
  }

  mostrarAlerta(evaluacion?: EvaluacionProductoDto): boolean {
    return !!evaluacion && evaluacion.mostrarAlertas !== false;
  }

  estadoEvaluacionClase(estado?: EstadoEvaluacionPreferencias): string {
    switch (estado) {
      case 'Coincidencia':
        return 'bg-danger';
      case 'NoVerificable':
        return 'bg-warning text-dark';
      case 'SinCoincidencias':
        return 'bg-success';
      default:
        return 'bg-secondary';
    }
  }

  estadoEvaluacionTexto(estado?: EstadoEvaluacionPreferencias): string {
    return `::Preferences:State:${estado ?? 'SinPreferencias'}`;
  }

  private claveProducto(producto: ProductoExternoDto): string {
    return producto.codigoBarras || producto.nombre || '';
  }

  private buscarPorCodigo(codigo: string): void {
    this.buscando = true;

    this.catalogoService.getPorCodigo({ codigoBarras: codigo }).subscribe({
      next: (resultado) => {
        this.buscando = false;

        if (resultado.estado === EstadoConsultaProductoExterno.Encontrado && resultado.nombre) {
          this.productos = [resultado];
          this.mensaje = null;
          this.cdr.detectChanges();
          return;
        }

        this.mensaje = this.mensajeParaEstado(resultado.estado);
        this.mensajeEsError = resultado.estado !== EstadoConsultaProductoExterno.NoEncontrado;
        this.cdr.detectChanges();
      },
      error: () => {
        this.buscando = false;
        this.mensaje = 'Search:Unavailable';
        this.mensajeEsError = true;
        this.cdr.detectChanges();
      },
    });
  }

  private buscarPorTexto(consulta: string, pagina = 1): void {
    this.buscando = true;

    this.catalogoService
      .buscarPorTexto({
        consulta,
        maxResultados: this.tamanoPagina,
        pagina,
      })
      .subscribe({
        next: (resultado: ResultadoBusquedaExternaDto) => {
          this.buscando = false;
          this.productos = resultado.productos ?? [];
          this.consultaActual = resultado.consulta ?? consulta;
          this.paginaActual = resultado.pagina ?? pagina;
          this.totalResultados = resultado.total ?? null;

          if (this.productos.length > 0) {
            this.mensaje = null;
            this.cdr.detectChanges();
            return;
          }

          this.mensaje = this.mensajeParaEstado(resultado.estado);
          this.mensajeEsError =
            resultado.estado !== EstadoConsultaProductoExterno.NoEncontrado;
          this.cdr.detectChanges();
        },
        error: () => {
          this.buscando = false;
          this.mensaje = '::Search:Unavailable';
          this.mensajeEsError = true;
          this.cdr.detectChanges();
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
    this.consultaActual = '';
    this.paginaActual = 1;
    this.totalResultados = null;
  }
}

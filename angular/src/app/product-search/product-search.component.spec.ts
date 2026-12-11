import { ComponentFixture, TestBed, getTestBed } from '@angular/core/testing';
import { NO_ERRORS_SCHEMA, Pipe, PipeTransform } from '@angular/core';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { CoreModule } from '@abp/ng.core';
import { ThemeSharedModule } from '@abp/ng.theme.shared';
import { of } from 'rxjs';

import { ProductSearchComponent } from './product-search.component';
import { CatalogoExternoService } from '../proxy/catalogo-externo/catalogo-externo.service';
import { ProductoExternoDto } from '../proxy/catalogo-externo/models';
import { ProductoService } from '../proxy/productos/producto.service';
import { PreferenciaAlimentariaService } from '../proxy/preferencias/preferencia-alimentaria.service';

@Pipe({ name: 'abpLocalization', standalone: true })
class MockAbpLocalizationPipe implements PipeTransform {
  transform(value: string): string {
    return value;
  }
}

try {
  getTestBed().initTestEnvironment(BrowserDynamicTestingModule, platformBrowserDynamicTesting());
} catch {
  // El entorno ya fue inicializado.
}

function productos(cantidad: number): ProductoExternoDto[] {
  return Array.from({ length: cantidad }, (_, i) => ({
    codigoBarras: `779000000${String(i).padStart(4, '0')}`,
    nombre: `Producto ${i}`,
  }));
}

describe('ProductSearchComponent', () => {
  let component: ProductSearchComponent;
  let fixture: ComponentFixture<ProductSearchComponent>;
  let mockCatalogoService: any;
  let mockProductoService: any;
  let mockPreferenciasService: any;

  beforeEach(async () => {
    mockCatalogoService = {
      getPorCodigo: jasmine.createSpy('getPorCodigo'),
      buscarPorTexto: jasmine.createSpy('buscarPorTexto'),
    };
    mockProductoService = {
      guardarDesdeExterno: jasmine
        .createSpy('guardarDesdeExterno')
        .and.returnValue(of({ id: 'prod-1' })),
    };
    mockPreferenciasService = {
      evaluarProducto: jasmine.createSpy('evaluarProducto').and.returnValue(of({ coincidencias: [] })),
      evaluarProductoExterno: jasmine
        .createSpy('evaluarProductoExterno')
        .and.returnValue(of({ coincidencias: [] })),
    };

    await TestBed.configureTestingModule({
      imports: [ProductSearchComponent],
      schemas: [NO_ERRORS_SCHEMA],
    })
      .overrideComponent(ProductSearchComponent, {
        remove: { imports: [CoreModule, ThemeSharedModule] },
        add: {
          imports: [MockAbpLocalizationPipe],
          schemas: [NO_ERRORS_SCHEMA],
          providers: [
            { provide: CatalogoExternoService, useValue: mockCatalogoService },
            { provide: ProductoService, useValue: mockProductoService },
            { provide: PreferenciaAlimentariaService, useValue: mockPreferenciasService },
          ],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(ProductSearchComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function buscarTexto(cantidad: number, total: number | null = null): void {
    mockCatalogoService.buscarPorTexto.and.returnValue(
      of({ consulta: 'arroz', pagina: 1, total, productos: productos(cantidad) })
    );
    component.cambiarModo('texto');
    component.form.patchValue({ consulta: 'arroz' });
    component.buscar();
  }

  it('puedeGuardar() requiere codigo de barras y nombre', () => {
    expect(component.puedeGuardar({ nombre: 'Arroz' })).toBe(false);
    expect(component.puedeGuardar({ codigoBarras: '7790000000001' })).toBe(false);
    expect(component.puedeGuardar({ codigoBarras: '7790000000001', nombre: 'Arroz' })).toBe(true);
  });

  it('sin total, puedeIrSiguiente solo es true con la pagina completa', () => {
    buscarTexto(component.tamanoPagina);
    expect(component.totalPaginas).toBeNull();
    expect(component.puedeIrSiguiente).toBe(true);

    buscarTexto(component.tamanoPagina - 1);
    expect(component.puedeIrSiguiente).toBe(false);
  });

  it('con total 25 calcula 3 paginas', () => {
    buscarTexto(component.tamanoPagina, 25);

    expect(mockCatalogoService.buscarPorTexto).toHaveBeenCalledWith({
      consulta: 'arroz',
      maxResultados: 10,
      pagina: 1,
    });
    expect(component.totalPaginas).toBe(3);
    expect(component.puedeIrSiguiente).toBe(true);
    expect(component.puedeIrAnterior).toBe(false);
  });

  it('guardar() sin codigo o sin nombre no llama a guardarDesdeExterno', () => {
    component.guardar({ nombre: 'Arroz' });
    component.guardar({ codigoBarras: '7790000000001' });

    expect(mockProductoService.guardarDesdeExterno).not.toHaveBeenCalled();
  });

  it('guardar() con codigo y nombre guarda el producto una sola vez', () => {
    const producto = { codigoBarras: '7790000000001', nombre: 'Arroz' };

    component.guardar(producto);
    component.guardar(producto);

    expect(mockProductoService.guardarDesdeExterno).toHaveBeenCalledTimes(1);
    expect(component.guardados.has('7790000000001')).toBe(true);
    expect(mockPreferenciasService.evaluarProducto).toHaveBeenCalledOnceWith('prod-1');
  });
});

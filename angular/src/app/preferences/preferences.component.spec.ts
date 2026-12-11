import { ComponentFixture, TestBed, getTestBed } from '@angular/core/testing';
import { NO_ERRORS_SCHEMA, Pipe, PipeTransform } from '@angular/core';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { CoreModule } from '@abp/ng.core';
import { of } from 'rxjs';

import { PreferencesComponent } from './preferences.component';
import { PreferenciaAlimentariaService } from '../proxy/preferencias/preferencia-alimentaria.service';
import { PreferenciaAlimentariaDto } from '../proxy/preferencias/models';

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

const PREFERENCIAS: PreferenciaAlimentariaDto = {
  alergenos: ['leche', 'maní'],
  ingredientes: ['azúcar'],
  mostrarAlertas: false,
  diasUmbralVencimiento: 7,
  tienePreferencias: true,
};

describe('PreferencesComponent', () => {
  let component: PreferencesComponent;
  let fixture: ComponentFixture<PreferencesComponent>;
  let mockPreferenciasService: any;

  beforeEach(async () => {
    mockPreferenciasService = {
      get: jasmine.createSpy('get').and.returnValue(of(PREFERENCIAS)),
      update: jasmine.createSpy('update').and.returnValue(of(PREFERENCIAS)),
    };

    await TestBed.configureTestingModule({
      imports: [PreferencesComponent],
      schemas: [NO_ERRORS_SCHEMA],
    })
      .overrideComponent(PreferencesComponent, {
        remove: { imports: [CoreModule] },
        add: {
          imports: [MockAbpLocalizationPipe],
          schemas: [NO_ERRORS_SCHEMA],
          providers: [{ provide: PreferenciaAlimentariaService, useValue: mockPreferenciasService }],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(PreferencesComponent);
    component = fixture.componentInstance;
  });

  it('deberia marcar invalido el umbral con 0 y con 31', () => {
    fixture.detectChanges();
    const umbral = component.form.get('diasUmbralVencimiento')!;

    umbral.setValue(0);
    expect(umbral.invalid).toBe(true);

    umbral.setValue(31);
    expect(umbral.invalid).toBe(true);

    umbral.setValue(30);
    expect(umbral.valid).toBe(true);
  });

  it('deberia cargar el formulario con los valores devueltos por get()', () => {
    fixture.detectChanges();

    expect(mockPreferenciasService.get).toHaveBeenCalledTimes(1);
    expect(component.cargando).toBe(false);
    expect(component.tienePreferencias).toBe(true);
    expect(component.form.getRawValue()).toEqual({
      alergenos: 'leche, maní',
      ingredientes: 'azúcar',
      mostrarAlertas: false,
      diasUmbralVencimiento: 7,
    });
  });

  it('no deberia llamar a update si el formulario es invalido', () => {
    fixture.detectChanges();
    component.form.patchValue({ diasUmbralVencimiento: 0 });

    component.guardar();

    expect(mockPreferenciasService.update).not.toHaveBeenCalled();
  });

  it('deberia llamar a update con los terminos divididos y recortados', () => {
    fixture.detectChanges();
    component.form.patchValue({
      alergenos: '  leche ,  , gluten  ',
      ingredientes: ' sal,azúcar ',
      mostrarAlertas: true,
      diasUmbralVencimiento: 5,
    });

    component.guardar();

    expect(mockPreferenciasService.update).toHaveBeenCalledOnceWith({
      alergenos: ['leche', 'gluten'],
      ingredientes: ['sal', 'azúcar'],
      mostrarAlertas: true,
      diasUmbralVencimiento: 5,
    });
    expect(component.guardado).toBe(true);
    expect(component.guardando).toBe(false);
  });
});

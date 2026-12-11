import { ComponentFixture, TestBed, getTestBed } from '@angular/core/testing';
import { NO_ERRORS_SCHEMA, Pipe, PipeTransform } from '@angular/core';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { provideRouter } from '@angular/router';
import { CoreModule } from '@abp/ng.core';
import { of, throwError } from 'rxjs';

import { MAX_BYTES_FOTO, ProfileComponent } from './profile.component';
import { PerfilService } from '../proxy/perfiles/perfil.service';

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

const FOTO = 'data:image/png;base64,iVBORw0KGgo=';

describe('ProfileComponent', () => {
  let component: ProfileComponent;
  let fixture: ComponentFixture<ProfileComponent>;
  let mockPerfilService: any;

  beforeEach(async () => {
    mockPerfilService = {
      getFoto: jasmine.createSpy('getFoto').and.returnValue(of({ fotoDataUrl: null })),
      updateFoto: jasmine
        .createSpy('updateFoto')
        .and.callFake((input: any) => of({ fotoDataUrl: input.fotoDataUrl })),
      removeFoto: jasmine.createSpy('removeFoto').and.returnValue(of(undefined)),
    };

    await TestBed.configureTestingModule({
      imports: [ProfileComponent],
      providers: [provideRouter([])],
      schemas: [NO_ERRORS_SCHEMA],
    })
      .overrideComponent(ProfileComponent, {
        remove: { imports: [CoreModule] },
        add: {
          imports: [MockAbpLocalizationPipe],
          schemas: [NO_ERRORS_SCHEMA],
          providers: [{ provide: PerfilService, useValue: mockPerfilService }],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(ProfileComponent);
    component = fixture.componentInstance;
  });

  it('deberia cargar la foto guardada del usuario', () => {
    mockPerfilService.getFoto.and.returnValue(of({ fotoDataUrl: FOTO }));

    fixture.detectChanges();

    expect(component.cargando).toBe(false);
    expect(component.fotoGuardada).toBe(FOTO);
    expect(component.preview).toBe(FOTO);
  });

  it('deberia mostrar error si falla la carga', () => {
    mockPerfilService.getFoto.and.returnValue(throwError(() => new Error('Error de red')));

    fixture.detectChanges();

    expect(component.cargando).toBe(false);
    expect(component.error).toBe('Error');
  });

  it('deberia validar tipo y tamano del archivo en el cliente', () => {
    expect(component.validarArchivo({ type: 'image/gif', size: 10 })).toBe('InvalidType');
    expect(component.validarArchivo({ type: 'image/png', size: MAX_BYTES_FOTO + 1 })).toBe('TooLarge');
    expect(component.validarArchivo({ type: 'image/jpeg', size: MAX_BYTES_FOTO })).toBeNull();
    expect(component.validarArchivo({ type: 'image/webp', size: 1024 })).toBeNull();
  });

  it('no deberia llamar al servicio si no hay foto seleccionada', () => {
    fixture.detectChanges();

    component.guardar();

    expect(mockPerfilService.updateFoto).not.toHaveBeenCalled();
  });

  it('deberia guardar la foto seleccionada', () => {
    fixture.detectChanges();
    component.fotoSeleccionada = FOTO;

    component.guardar();

    expect(mockPerfilService.updateFoto).toHaveBeenCalledOnceWith({ fotoDataUrl: FOTO });
    expect(component.fotoGuardada).toBe(FOTO);
    expect(component.fotoSeleccionada).toBeNull();
    expect(component.exito).toBe('Saved');
  });

  it('deberia quitar la foto guardada', () => {
    mockPerfilService.getFoto.and.returnValue(of({ fotoDataUrl: FOTO }));
    fixture.detectChanges();

    component.quitar();

    expect(mockPerfilService.removeFoto).toHaveBeenCalledTimes(1);
    expect(component.fotoGuardada).toBeNull();
    expect(component.exito).toBe('Removed');
  });

  it('deberia descartar una seleccion sin llamar al servicio si no habia foto guardada', () => {
    fixture.detectChanges();
    component.fotoSeleccionada = FOTO;

    component.quitar();

    expect(mockPerfilService.removeFoto).not.toHaveBeenCalled();
    expect(component.fotoSeleccionada).toBeNull();
  });
});

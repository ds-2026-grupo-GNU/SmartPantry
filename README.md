# SmartPantry

Aplicación web para administrar una despensa personal y consultar información de productos alimenticios provenientes de Open Food Facts. El backend está construido con **ABP Framework** (ASP.NET Core, EF Core y SQL Server) y el frontend con **Angular**. La API propia es la única que consume el cliente: el JSON del proveedor externo nunca se expone como contrato público.

> **Aviso importante:** las advertencias de alérgenos, ingredientes y vencimientos son **informativas**. No constituyen consejo médico, diagnóstico ni garantía de aptitud de un producto para una persona. Ante una alergia o condición médica, verificá siempre la información del envase y consultá a un profesional.

---

## Alcance funcional

| RF | Funcionalidad | Dónde se usa |
| --- | --- | --- |
| RF-01 | Autenticación de usuarios | Módulo Account de ABP |
| RF-02 | Perfil de usuario: nombre y correo; foto opcional | Módulo Account de ABP (`/account/manage`) y pantalla **Mi perfil** |
| RF-03 | Preferencias de alérgenos/ingredientes y alertas | Pantalla **Preferencias alimentarias** |
| RF-04 | Administración de usuarios: listar, cambiar rol y deshabilitar cuentas | Módulo Identity de ABP, pantalla `/identity` |
| RF-05 | Búsqueda por código de barras | Pantalla **Buscar productos** |
| RF-06 | Búsqueda por texto paginada (nombre, marca, categoría) | Pantalla **Buscar productos** |
| RF-07 | Detalle del producto con los datos disponibles | Modal de detalle en **Buscar productos** |
| RF-08 | Persistencia interna sin duplicar códigos de barras | Botón **Guardar** del resultado |
| RF-09 | Datos incompletos informados sin inventar valores | Modal de detalle, resultado de búsqueda y despensa |
| RF-10 | Agregar un producto a la despensa | Pantalla **Mi despensa** |
| RF-11 | Listar, editar, marcar consumido y eliminar ítems propios | Pantalla **Mi despensa** |
| RF-12 | Advertencias informativas según preferencias | Detalle, guardado, despensa y API de preferencias |
| RF-13 | Identificación de vencimientos con umbral por usuario | Pantalla **Mi despensa** |
| RF-14 | Nota privada por ítem de despensa | Pantalla **Mi despensa** |
| RF-15 | Proceso periódico e idempotente de vencimientos | Worker en segundo plano |
| HU-05 | Métricas de la integración externa para administradores | Pantalla **Métricas de integración** |

### Incrementos entregados

1. **Catálogo y persistencia:** consulta por código de barras, búsqueda por texto, detalle normalizado, guardado de productos externos, deduplicación por código de barras y manejo explícito de datos faltantes.
2. **Preferencias y advertencias:** administración de alérgenos e ingredientes, comparación normalizada (mayúsculas, acentos y alias frecuentes en español/inglés), alertas informativas y umbral de vencimiento configurable por usuario.
3. **Despensa y administración:** notas privadas, estado de vencimiento por ítem, worker idempotente de advertencias, métricas de integración protegidas por el permiso `SmartPantry.Metricas` y limpieza de las pantallas de ejemplo de la plantilla.
4. **Detalle y evaluación previa:** modal con todos los datos disponibles del producto, aviso explícito de campos no informados y comparación con las preferencias al abrir el detalle o guardar, sin exponer JSON del proveedor.
5. **Advertencias en la despensa:** el listado evalúa cada producto con las preferencias del usuario y muestra avisos informativos junto al estado de vencimiento, respetando la opción de ocultar alertas.
6. **Paginación de la búsqueda por texto:** el contrato propio devuelve página, tamaño y total; la pantalla permite avanzar y retroceder sin perder los filtros ni recargar de más.
7. **Perfil y cierre:** foto de perfil opcional (RF-02) sin migración nueva, fecha de vencimiento opcional en la UI (RF-10), limpieza de las pantallas de ejemplo en Angular, tests de frontend de preferencias/búsqueda/perfil y documentación de la matriz de acceso de administración (RF-04).

---

## Arquitectura

```
src/
  SmartPantry.Domain.Shared     Constantes, enums, permisos y localización (es/en)
  SmartPantry.Domain            Entidades, reglas de negocio, calculadora de vencimiento
  SmartPantry.Application.Contracts  DTOs e interfaces de aplicación
  SmartPantry.Application       AppServices, evaluación de preferencias, registro de métricas
  SmartPantry.EntityFrameworkCore    DbContext, configuraciones y migraciones
  SmartPantry.HttpApi.Host      API, autenticación, clientes HTTP y worker
  SmartPantry.DbMigrator        Migraciones y datos iniciales
angular/                        Aplicación Angular (sólo consume la API propia)
test/                           Pruebas unitarias e integración
```

- Los `AppService` propios están protegidos con `[Authorize]`.
- La pertenencia de un ítem se obtiene de `ICurrentUser`, nunca de un `UserId` enviado por el cliente.
- Si un ítem no existe o pertenece a otro usuario, la API responde **404**, sin revelar su existencia.
- El worker no depende de una sesión HTTP y opera con fechas **UTC**.

---

## Requisitos

- Visual Studio 2022 o superior con la carga de trabajo **Desarrollo de ASP.NET y web**.
- .NET SDK compatible con el proyecto (`net10.0`).
- Node.js 24.15.0 o superior.
- Yarn 1.22.x.
- SQL Server Developer/Express o LocalDB.
- Git.

No se requieren claves ni tokens para las APIs externas utilizadas.

---

## Configuración local

1. Configurá la cadena de conexión en:

   - `src/SmartPantry.DbMigrator/appsettings.json`
   - `src/SmartPantry.HttpApi.Host/appsettings.json`

   Ejemplo con LocalDB:

   ```json
   {
     "ConnectionStrings": {
       "Default": "Server=(LocalDb)\\MSSQLLocalDB;Database=SmartPantry;Trusted_Connection=True;TrustServerCertificate=true"
     }
   }
   ```

2. Restaurá las librerías de cliente:

   ```bash
   abp install-libs
   ```

3. Aplicá las migraciones (incluye la migración `IncrementoFinalCatalogoPreferenciasMetricas`). Ejecutá el comando desde la carpeta del proyecto, porque la aplicación lee `appsettings.json` del directorio de trabajo:

   ```bash
   cd src/SmartPantry.DbMigrator
   dotnet run
   cd ../..
   ```

   Si ya tenías la base creada y acabás de actualizar la rama, volvé a ejecutar este paso: agrega las columnas y tablas nuevas (por ejemplo, `Nota`, preferencias y métricas).

4. Iniciá el backend desde su carpeta:

   ```bash
   cd src/SmartPantry.HttpApi.Host
   dotnet run
   ```

   La API y Swagger quedan disponibles en `https://localhost:44349`.

5. Iniciá el frontend en otra terminal:

   ```bash
   cd angular
   yarn install
   yarn start
   ```

   La aplicación queda disponible en `http://localhost:4200`.

El usuario administrador de desarrollo lo crea la plantilla de ABP. El permiso de métricas se concede automáticamente al rol `admin` mediante un `IDataSeedContributor`.

---

## Integración externa

| Operación | Proveedor | Endpoint |
| --- | --- | --- |
| Consulta por código de barras | Open Food Facts – Product Opener API v3 | `GET https://world.openfoodfacts.org/api/v3/product/{codigo}?fields=...` |
| Búsqueda por texto | Search-a-licious (Open Food Facts) | `POST https://search.openfoodfacts.org/search` |

- Sólo se solicitan los campos necesarios.
- La respuesta del proveedor se traduce a DTOs internos (`ExternalProductDto`, `ProductoExternoDto`); el JSON externo no forma parte del contrato de la API.
- Los errores del proveedor se traducen a estados funcionales: `NoEncontrado`, `LimiteDeConsultas` y `ProveedorNoDisponible`.
- Cada llamada se registra para las métricas de HU-05. Un fallo al registrar la métrica nunca interrumpe la operación principal.
- La UI muestra la fuente de los datos y el aviso de que la información es orientativa.
- Las pruebas automatizadas reemplazan los clientes externos por dobles: **no requieren Internet**.

### Endpoints propios principales

| Método | Ruta | Descripción |
| --- | --- | --- |
| `GET` | `/api/app/catalogo-externo/por-codigo` | Consulta por código de barras |
| `POST` | `/api/app/catalogo-externo/buscar-por-texto` | Búsqueda por texto paginada (`consulta`, `maxResultados`, `pagina`) |
| `POST` | `/api/app/producto/guardar-desde-externo` | Guarda/actualiza un producto externo |
| `GET` / `PUT` | `/api/app/preferencia-alimentaria` | Lee/actualiza preferencias del usuario |
| `POST` | `/api/app/preferencia-alimentaria/evaluar-producto/{productoId}` | Evalúa un producto guardado contra las preferencias |
| `POST` | `/api/app/preferencia-alimentaria/evaluar-producto-externo` | Evalúa datos de un producto externo antes de guardarlo |
| `GET` | `/api/app/despensa-item` | Lista paginada de la despensa del usuario |
| `POST` | `/api/app/despensa-item/{id}/actualizar-nota` | Guarda la nota privada de un ítem |
| `POST` | `/api/app/despensa-item/{id}/marcar-consumido` | Marca un ítem como consumido |
| `GET` / `PUT` / `DELETE` | `/api/app/perfil/foto` | Lee, actualiza o quita la foto de perfil del usuario (RF-02) |
| `GET` | `/api/app/metricas-integracion?desde=...&hasta=...` | Métricas de integración (permiso `SmartPantry.Metricas`) |

---

## Decisiones de negocio y técnicas

### Preferencias y advertencias (RF-03, RF-12)

- Los alérgenos e ingredientes se guardan como listas normalizadas (texto separado por comas, sin distinción de mayúsculas ni acentos).
- Se reconocen alias frecuentes en español e inglés para alérgenos comunes.
- Si el producto no informa alérgenos o ingredientes, el resultado es **no verificable**: el sistema no inventa ni presume ausencia.
- La comparación está encapsulada en `EvaluadorPreferencias`, reutilizable desde cualquier flujo.
- El detalle del producto, el guardado y el listado de despensa evalúan el producto con el mismo evaluador; la despensa incluye el estado y las coincidencias de cada ítem.
- Las advertencias son informativas y nunca bloquean el guardado ni el consumo.

### Vencimientos (RF-13, RF-15)

- El umbral por defecto es de **3 días** (`DespensaConsts.DiasUmbralAvisoVencimiento`) y puede configurarse por usuario.
- El worker procesa ítems disponibles y aquellos con una advertencia activa, compara fechas UTC por día calendario y **crea, actualiza, desactiva o reactiva** una única advertencia por ítem.
- La idempotencia se apoya en una clave lógica por `DespensaItemId` y un índice único en base de datos. Ejecuciones repetidas no generan duplicados ni escrituras innecesarias.
- Los ítems consumidos se conservan como historial; no se eliminan automáticamente.

### Catálogo y persistencia (RF-05 a RF-09)

- Un producto externo se guarda con los datos ya consultados; si el código de barras existe, se actualiza en lugar de duplicarse.
- El detalle del producto muestra nombre, marca, imagen, categorías, ingredientes, alérgenos, Nutri-Score y NOVA. Cada campo ausente se indica como **no informado por el proveedor**.
- Al abrir el detalle y al guardar, el producto se compara con las preferencias del usuario mediante el mismo evaluador reutilizable; el aviso se muestra sólo si el usuario habilitó las alertas en pantalla.
- El código de barras se normaliza y se protege con un índice único filtrado.
- Los campos ausentes se muestran como no especificados, sin completar valores por inferencia.
- La búsqueda por texto es paginada: el contrato propio devuelve página, tamaño de página y total; si el proveedor no informa el total, la UI habilita la página siguiente sólo cuando recibe una página completa.
- El JSON del proveedor nunca se expone: el backend lo traduce a DTOs propios antes de responder.

### Despensa, notas y aislamiento (RF-10, RF-11, RF-14)

- La lista utiliza `ListService` de ABP para paginación y recarga.
- Las fechas se persisten en UTC y se muestran con el formato regional del navegador.
- Las notas son privadas por usuario, con un máximo de 1000 caracteres.
- Errores de lectura: mensaje localizado y botón de reintento. Errores de escritura: notificación global de ABP.

### Identidad, perfil y administración (RF-02, RF-04)

- Nombre visible, correo y administración de usuarios usan los módulos Account e Identity de ABP, sin código propio.
- La foto de perfil se guarda en las `ExtraProperties` del usuario (clave `SmartPantry.FotoPerfil`), sin migración nueva. `PerfilAppService` opera siempre sobre el usuario autenticado y valida PNG/JPEG/WEBP de hasta 256 KB.
- `/api/identity/*` exige los permisos `AbpIdentity.*`: anónimo `401`, usuario sin rol `403`, `admin` `200`. Una cuenta deshabilitada no puede iniciar sesión.
- Decisión y matriz de acceso ejecutada: Wiki, página **Identidad-perfil-y-administracion**.

### Métricas y administración (HU-05)

- El panel muestra totales, tasa de éxito, duración promedio y desglose por tipo de llamada.
- Sólo es accesible con el permiso `SmartPantry.Metricas`; el menú y la ruta también respetan esa política.
- No se almacenan tokens, credenciales ni el cuerpo completo de las respuestas externas.

---

## Pruebas y verificación

Backend:

```bash
dotnet build ./SmartPantry.slnx --configuration Debug
dotnet test ./SmartPantry.slnx --configuration Debug --no-build
```

Frontend:

```bash
cd angular
yarn build
yarn test:run
```

### Cobertura unitaria (Domain y Application)

La cobertura se mide sólo sobre el código propio de reglas y casos de uso de `SmartPantry.Domain`
y `SmartPantry.Application`. El archivo `CodeCoverage.runsettings` de la raíz incluye esos dos
ensamblados y excluye ensamblados de test, DTOs, migraciones, código generado, seeders,
arranque/configuración, mapeos y el código de ejemplo de la plantilla de ABP.

```bash
dotnet test test/SmartPantry.Domain.Tests/SmartPantry.Domain.Tests.csproj \
  --settings CodeCoverage.runsettings --collect:"Code Coverage;Format=Cobertura"

dotnet test test/SmartPantry.Application.Tests/SmartPantry.Application.Tests.csproj \
  --settings CodeCoverage.runsettings --collect:"Code Coverage;Format=Cobertura"
```

Cada corrida genera un informe Cobertura en `TestResults/`. La cobertura consolidada se calcula
uniendo las líneas por archivo y número de línea (para no duplicar las que aparecen en ambos
informes) y aplicando `100 × líneas cubiertas / líneas válidas`, sin promediar porcentajes.

Resultado consolidado sobre `main`: **889 / 946 líneas = 94,0 %**, por encima del mínimo
exigido de 70 %.

Estado actual:

- **Backend:** 190 pruebas correctas (Domain 62, Application 58, EF Core 70), incluyendo
  integración con SQLite en memoria, clientes externos simulados, pruebas unitarias de los
  AppServices y de las reglas de dominio con dobles, y una prueba de acceso anónimo con la
  autorización real de ABP.
- **Frontend:** compilación de producción correcta y **26 pruebas correctas** (Mi despensa,
  Preferencias, Buscar productos y Mi perfil).
- El workflow de CI ejecuta restore/build/test del backend y `yarn install --frozen-lockfile`, `yarn build` y `yarn test:run` del frontend.

---

## Seguridad y datos

- Los AppServices propios usan la política `SmartPantry.UsuarioAutenticado`, que exige un usuario
  autenticado en el propio interceptor de ABP (no sólo en el middleware HTTP). Así una llamada
  interna anónima tampoco puede ejecutar la operación.
- La propiedad de los datos se comprueba siempre contra el usuario del token; un ítem o una nota
  ajenos responden 404 y nunca se modifican.
- No se incluyen secretos, tokens ni cadenas de conexión reales en el repositorio.
- No se debe usar una base de datos remota para el desarrollo local.
- La información de productos se obtiene de Open Food Facts y puede estar incompleta o desactualizada; la aplicación la presenta como referencia y no como verdad absoluta.

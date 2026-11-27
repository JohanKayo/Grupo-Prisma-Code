# Grupo Prisma – Sistema de gestión para el Comedor Infantil Santa Ana de Cala Cala

Plataforma de acceso restringido para llevar el registro de niños, asistencia, pagos e inventario de donativos
(ODS 2 – Hambre Cero y ODS 12 – Producción y consumo responsables).

## Arquitectura por capas

| Proyecto | Responsabilidad | Depende de |
| --- | --- | --- |
| `Prisma.Dominio` | Entidades y reglas de negocio (RN1–RN8) | nada |
| `Prisma.Aplicacion` | Casos de uso (servicios) e interfaces (contratos) | Dominio |
| `Prisma.Infraestructura` | Implementaciones: memoria hoy, MySQL/Aiven después | Aplicación, Dominio |
| `Prisma.Web` (pendiente) | Interfaz web y control de acceso | Aplicación, Infraestructura |
| `Prisma.Pruebas` | Pruebas unitarias con xUnit | todos |

Regla: las dependencias apuntan hacia adentro. El Dominio no conoce la base de datos ni la web.

## Módulos y requerimientos

| Módulo | Requerimientos | Estado |
| --- | --- | --- |
| Niños | RF1, RN1 | Base lista |
| Asistencia | RF2, RN2, RN5 | Base lista |
| Inventario y donativos | RF4, RF5, RN6, RN7 | Base lista |
| Pagos | RF3, RN3, RN4, RN5 | Pendiente |
| Usuarios y acceso | RN8, 5.6, 5.7 | Pendiente |

## Programa de prueba: registro de niños (`Prueba-Comedor`)

Aplicación de consola en C# que sirve para probar de punta a punta la base de datos MySQL y los modelos matemáticos
de `Solución-Matematica`. Es una prueba aislada: **no forma parte de las capas** de la arquitectura y no reemplaza a
`Prisma.Infraestructura`.

Qué hace:

- Registra niños (nombre y apellido) y los muestra, leyendo y escribiendo en la tabla `nino`.
- Ejecuta los tres modelos matemáticos: menú semanal de costo mínimo (Simplex), raciones a preparar (vendedor de
  periódicos) y fila de ingreso M/M/1. En las raciones, la demanda media es la cantidad de niños registrados.

Separación por structs:

| Archivo | Responsabilidad |
| --- | --- |
| `ConexionBD.cs` | Datos de conexión (por defecto los de XAMPP en localhost) |
| `Nino.cs` | Datos de un niño (fila de la tabla `nino`) |
| `RepositorioNinos.cs` | Único punto que habla con MySQL: registrar y listar |
| `CalculosComedor.cs` | Une la base de datos con el modelo de raciones |
| `Modelos/` | Copia de los modelos de `Solución-Matematica` (Simplex, MenuSemanal, Raciones, Cola) y su entrada por consola |

Cómo ejecutarlo:

1. Iniciar MySQL en XAMPP y crear una base vacía llamada `comedor_santa_ana`.
2. Importar `Prueba-Comedor/BaseDatos/comedor_santa_ana.sql` (trae usuarios y 5 niños ficticios de prueba).
3. Desde la carpeta `Prueba-Comedor`: `dotnet run`.

Notas:

- Los niños nuevos se guardan con el usuario `1` (`admin_prueba`), porque `nino` exige un usuario que los gestione.
- Los modelos de `Modelos/` están duplicados respecto a `Solución-Matematica`; si cambian allá, hay que actualizarlos aquí.
- `ConexionBD` usa `root` sin contraseña solo para XAMPP local. Para Aiven no se escriben credenciales en el código (ver "Cómo trabajar").

## Cómo trabajar

- Rama `main`: solo versiones que funcionan. Rama `develop`: integración. Cada tarea: `feature/<modulo>`.
- Mensajes de commit: `feat:`, `fix:`, `test:`, `docs:`, `refactor:` + descripción corta.
- Todo cambio entra por Pull Request revisado por otro integrante.
- No subir contraseñas ni cadenas de conexión (Aiven). Usar `dotnet user-secrets` o variables de entorno.

## Ejecutar las pruebas

```
dotnet test
```

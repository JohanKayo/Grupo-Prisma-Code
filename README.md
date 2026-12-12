# SISCOMI · Sistema de gestión del Comedor Infantil Santa Ana de Cala Cala

Sistema de acceso restringido para llevar el registro de niños, asistencia, pagos e inventario de donativos con control de vencimientos. Contribuye al **ODS 2 (Hambre Cero)** y al **ODS 12 (Producción y consumo responsables)**.

Proyecto Integrador I · UNIFRANZ, Ingeniería de Sistemas e Innovación Digital · Grupo Prisma · Cochabamba, Bolivia.

**Versión actual: 1.4** (aplicación de escritorio pulida: interfaz más legible, validaciones más claras y código con una descripción breve por bloque; cada fórmula del modelo matemático se localiza buscando «SOLUCIÓN MATEMÁTICA» con Ctrl + Shift + F).

| Componente | Tecnología |
|---|---|
| Aplicación de escritorio | C# (.NET 8, Windows Forms) |
| Base de datos | MySQL / MariaDB (`comedor_santa_ana`), ejecutada con XAMPP |

---

## Contenido del repositorio

```
Grupo-Prisma-Code/
├── SISCOMI-Ver1.4/                       Versión actual del sistema
│   ├── SISCOMI-VersionEjecutable1.4/     Aplicación de escritorio
│   │   ├── ComedorSantaAna.csproj        Proyecto de Visual Studio
│   │   ├── Db.cs, Ui.cs, Logo.cs         Base de datos, elementos visuales y logo
│   │   ├── Frm*.cs, Uc*.cs               Ventanas y pestañas (una por módulo)
│   │   ├── Recursos/                     Logo e ícono incrustados en el .exe
│   │   ├── LEEME_Mapa_*.txt              Mapa del código y glosario
│   │   └── CAMBIOS_v1.4.txt              Lista de cambios de esta versión
│   ├── DB-Base de datos/                 Script SQL (estructura y datos de prueba) y diagramas ER
│   └── .gitignore
├── src/                                  Prototipo por capas (Dominio, Aplicación, Infraestructura)
├── Tests/                                Pruebas unitarias (xUnit)
└── README.md                             Este archivo
```

> Los nombres de carpetas con espacios (por ejemplo `DB-Base de datos`) deben ir **entre comillas** en la consola.

## Novedades de la versión 1.4

**Interfaz**
- Las filas de colores de *Asistencia* e *Inventario* usan tonos oscuros: antes la letra blanca no se leía sobre el fondo claro.
- Tablas con filas alternas; los estados del Panel se escriben igual que en Inventario («Próximo a vencer») y «Vence hoy» se pinta en rojo.
- Todos los avisos llevan el título «SISCOMI · Comedor Santa Ana».

**Comodidad de uso**
- *Asistencia*: al marcar a un niño, la lista conserva la fila elegida y su posición (antes saltaba al inicio).
- *Donaciones*: el donante o producto recién creado queda ya elegido.
- *Ingreso*: el cursor empieza en «Usuario», se avisa si falta un dato y, ante una clave errónea, se borra y se reintenta.
- *Salir* pide confirmación.

**Validaciones y seguridad**
- *Nuevo donante* y *Nuevo producto* validan sin cerrar la ventana y avisan si el nombre ya existe o si el teléfono es inválido.
- *Usuarios*: la contraseña nueva exige 8 o más caracteres con mayúscula, minúscula, número y símbolo.
- Un error inesperado muestra un aviso en lugar de cerrar el programa.

La lista completa está en `CAMBIOS_v1.4.txt`.

## Módulos del sistema

| Módulo | Requerimiento | Descripción |
|---|---|---|
| Niños | RF-01, RN1 | Registro, búsqueda y baja lógica; evita duplicados |
| Asistencia | RF-02, RN2, RN5 | Una asistencia por niño y día; permite pago pendiente |
| Pagos | RF-03, RN3, RN4 | Cuota de 2 Bs, diaria, semanal o mensual |
| Donaciones | RF-04, RN6 | Donantes y productos; vencimiento obligatorio en perecederos |
| Inventario | RF-04, RF-05, RN7 | Existencias por lote, salidas y alertas de vencimiento |
| Panel y Reportes | RF-05, RF-07 | Totales, alertas y promedio por día, sin nombres de niños |
| Usuarios y roles | RF-06, RN8 | Administrador, encargado de asistencia y encargado de inventario |

## Modelo matemático

Todo el cálculo es aritmética básica (sumas, productos y divisiones). Cada fórmula está explicada en el código, bajo el rótulo `SOLUCIÓN MATEMÁTICA`.

| Área | Fórmula | Qué calcula | Dónde está |
|---|---|---|---|
| Cobro | `M = n × C` | Monto de un pago (C = 2 Bs) | `Db.cs` · `Servicios.Cobrar`, `UcPagos.cs` |
| Cobro | `P = n_sp × C` | Dinero por cobrar | `UcPanel.cs`, `UcAsistencia.cs` |
| Cobro | `T = Σ Mᵢ` | Total cobrado | `UcPanel.cs`, `UcReportes.cs` |
| Asistencia | `A = Σ p_d` | Asistencias del período | `UcReportes.cs` |
| Asistencia | `Prom = A ÷ D` | Promedio de niños por día (D = días con asistencia) | `UcReportes.cs` |
| Asistencia | `% = (p_d ÷ I) × 100` | Porcentaje de asistencia diaria | `UcReportes.cs`, `UcAsistencia.cs` |
| Inventario | `Disp = Q − Σ s_j` | Cantidad disponible en un lote | `UcInventario.cs` |
| Inventario | `c ≤ Disp` | Condición para permitir una salida | `UcInventario.cs` |

---

## Inicio rápido

### Requisitos

- Windows 10 u 11
- [XAMPP](https://www.apachefriends.org/) con MySQL/MariaDB (guía en la sección siguiente)
- Visual Studio 2022 con la carga de trabajo «Desarrollo de escritorio con .NET» (.NET 8)
- Opcional: [DBeaver](https://dbeaver.io/) o MySQL Workbench para administrar la base de datos

### 1. Crear la base de datos

Siga la guía de la sección **Configurar XAMPP y la base de datos**.

### 2. Ejecutar la aplicación

1. Abra `SISCOMI-Ver1.4/SISCOMI-VersionEjecutable1.4/ComedorSantaAna.csproj` en Visual Studio 2022.
2. Si su MySQL no es el estándar de XAMPP, ajuste las constantes del inicio de `Db.cs` (`Servidor`, `Puerto`, `BaseDatos`, `Usuario`, `Clave`).
3. Si había una versión anterior, borre antes las carpetas `bin` y `obj`. Presione **F5**.
4. Ingrese con un usuario de prueba del script SQL y cree sus propios usuarios desde la pestaña *Usuarios*.

Para generar un ejecutable que pueda copiarse a otra computadora: en Visual Studio, *Compilar → Publicar* (o `dotnet publish -c Release`). La computadora debe tener acceso al MySQL del comedor y el *runtime* de .NET 8 de escritorio.

---

## Configurar XAMPP y la base de datos

1. **Instalar XAMPP.** Descárguelo de <https://www.apachefriends.org/> e instálelo. Con MySQL basta; Apache no es necesario.
2. **Iniciar MySQL.** Abra el *Panel de control de XAMPP* y pulse **Start** en la fila de **MySQL**. Debe ponerse en verde. La columna **Port(s)** muestra el puerto (normalmente `3306`). Si no arranca, otro programa usa ese puerto: ciérrelo o cambie el puerto y anótelo en `Db.cs`.
3. **Importar el script.** Elija una de estas formas (el archivo está en `DB-Base de datos`):
   - **DBeaver o MySQL Workbench:** cree una conexión MySQL a `localhost`, puerto `3306`, usuario `root`, sin contraseña; abra `BDProyectoIntegrador.sql` y ejecútelo completo (en DBeaver, `Alt + X`).
   - **phpMyAdmin:** inicie también Apache, abra <http://localhost/phpmyadmin>, pestaña *Importar* y elija el archivo.
   - **Consola:** `C:\xampp\mysql\bin\mysql.exe -u root < "BDProyectoIntegrador.sql"`
4. **Comprobar.** Debe existir la base `comedor_santa_ana` con 12 tablas y las vistas `vista_existencias` y `vista_resumen_nino`.

> **Atención:** el script empieza con `DROP DATABASE IF EXISTS comedor_santa_ana;`. Volver a ejecutarlo borra todos los datos y deja solo los registros de prueba. Haga una copia de seguridad antes de repetirlo en una base con datos reales.

El script incluye usuarios y registros ficticios de prueba. Antes de usar el sistema con datos reales, cree usuarios propios desde la pestaña *Usuarios* y desactive los de prueba.

**Copia de seguridad manual.** Con MySQL encendido, en una terminal:

```powershell
C:\xampp\mysql\bin\mysqldump.exe -u root comedor_santa_ana > copia_comedor.sql
```

Guarde el archivo resultante fuera de la computadora del comedor (un USB o la nube).

---

## Arquitectura por capas (prototipo en `src/`)

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `Prisma.Dominio` | Entidades y reglas de negocio (RN1–RN8) | nada |
| `Prisma.Aplicacion` | Casos de uso (servicios) e interfaces (contratos) | Dominio |
| `Prisma.Infraestructura` | Implementaciones: memoria hoy, MySQL después | Aplicación, Dominio |
| `Prisma.Pruebas` | Pruebas unitarias con xUnit | todos |

Regla: las dependencias apuntan hacia adentro. El Dominio no conoce la base de datos ni la interfaz. Para ejecutar las pruebas: `dotnet test`.

La aplicación de escritorio usa una organización más simple: las pestañas (`Uc*.cs`) piden los datos a una clase central de acceso (`Db.cs`) y los muestran en tablas. La separación completa en capas queda como mejora futura.

## Reglas de negocio

| Regla | Descripción |
|---|---|
| RN1 | Un niño tiene un único registro |
| RN2 | Una asistencia por niño y día |
| RN3 | La cuota es de 2 Bs por comida |
| RN4 | El pago puede ser diario, semanal o mensual |
| RN5 | Se puede registrar la asistencia aunque el pago quede pendiente |
| RN6 | Los productos perecederos exigen fecha de vencimiento |
| RN7 | Un lote que vence en 7 días o menos es «Próximo a vencer»; pasada la fecha, «Vencido» |
| RN8 | Cada persona usa su propio usuario, con permisos según su rol |

## Limitaciones conocidas y mejoras previstas

- Las contraseñas se guardan con SHA-256 **sin sal**; se recomienda pasar a *bcrypt* o a un hash con sal.
- La conexión a MySQL está escrita en `Db.cs`; una mejora sería leerla de un archivo de configuración.
- Las copias de seguridad son manuales (ver sección anterior).
- Los modelos de optimización (menú semanal, raciones) quedan como trabajo futuro.
- La estimación de reducción de la fila es teórica; debe confirmarse midiendo en el comedor.

## Cómo trabajar

- Rama `main`: solo versiones que funcionan. Rama `develop`: integración. Cada tarea: `feature/<módulo>`. La rama `version-final` guarda la entrega completa del proyecto.
- Mensajes de commit: `feat:`, `fix:`, `test:`, `docs:`, `refactor:` + descripción corta.
- Todo cambio entra por Pull Request revisado por otro integrante.
- No subir contraseñas ni cadenas de conexión con datos reales.

Clonar directamente la rama final:

```bash
git clone -b version-final https://github.com/JohanKayo/Grupo-Prisma-Code.git
```

Subir cambios:

```bash
git status
git add .
git commit -m "docs: descripción corta del cambio"
git push
```

## Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| «No se pudo conectar a MySQL» | MySQL está apagado: pulse Start en XAMPP. Revise que el puerto de `Db.cs` coincida con el del panel. |
| «La base 'comedor_santa_ana' no existe» | Importe `BDProyectoIntegrador.sql` (ver sección de XAMPP). |
| «MySQL rechazó el usuario…» | Revise `Usuario` y `Clave` en `Db.cs`. XAMPP trae `root` sin contraseña. |
| «Usuario o contraseña incorrectos» | Revise mayúsculas y minúsculas; compruebe que el usuario esté activo. |
| Se rechaza la contraseña de un usuario nuevo | Debe tener 8 o más caracteres con mayúscula, minúscula, número y símbolo. |
| Error de *collation* al importar el SQL | Importe el `BDProyectoIntegrador.sql` de este repositorio, compatible con MariaDB (utf8mb4). |
| La aplicación no compila tras actualizar | Borre las carpetas `bin` y `obj` y vuelva a compilar. |

## Equipo · Grupo Prisma

Johan Camil Cayo Aroni (**Líder del proyecto**) · Jonas Mamani Villca · Esteban Alberto Revollo Villafan · Marcelo Torrez Calcina · Dennys Jhoel Martinez Ordoñez · Nahuel Matias Costa Benito

Docentes: Lic. Gerald Michael Gutierrez Maldonado, Lic. Monica Liz Ustariz Vasquez, Lic. Jonas Fernando Meruvia Perez, Lic. Vidal Estrada Veizaga.

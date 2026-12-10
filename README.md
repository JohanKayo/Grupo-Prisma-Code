# SISCOMI · Sistema de gestión del Comedor Infantil Santa Ana de Cala Cala

Sistema de acceso restringido para llevar el registro de niños, asistencia, pagos e inventario de donativos con control de vencimientos. Contribuye al **ODS 2 (Hambre Cero)** y al **ODS 12 (Producción y consumo responsables)**.

Proyecto Integrador I · UNIFRANZ, Ingeniería de Sistemas e Innovación Digital · Grupo Prisma · Cochabamba, Bolivia.

**Versión actual: 1.3** (logo SISCOMI, promedio por día en los reportes y código de escritorio comentado línea por línea).

El sistema existe en **dos versiones que usan la misma base de datos** (`comedor_santa_ana`, MySQL / MariaDB):

| Versión | Tecnología | Para qué sirve |
|---|---|---|
| Aplicación de escritorio | C# (.NET 8, Windows Forms) | Uso diario en la computadora del comedor |
| Versión web | Node.js + Express + una página HTML | Uso desde el navegador, incluso desde otro equipo o el celular |

---

## Contenido del repositorio

```
Grupo-Prisma-Code/
├── SISCOMI-Ver1.3/                       Versión actual del sistema
│   ├── SISCOMI-VersionWeb1.3/            Servidor web
│   │   ├── server.js, package.json       Servidor Express y dependencias
│   │   ├── .env.example                  Plantilla de configuración (el .env real NO se sube)
│   │   └── public/                       index.html y logos (logo-siscomi.png, logo-icono.png, favicon.png)
│   ├── SISCOMI-VersionEjecutable1.3/     Aplicación de escritorio
│   │   ├── ComedorSantaAna.csproj        Proyecto de Visual Studio
│   │   ├── Db.cs, Ui.cs, Logo.cs         Base de datos, elementos visuales y logo
│   │   ├── Frm*.cs, Uc*.cs               Ventanas y pestañas (una por módulo)
│   │   ├── Recursos/                     Logo e ícono incrustados en el .exe
│   │   └── LEEME_Mapa_*.txt              Mapa del código y glosario
│   ├── DB-Base de datos/                 Script SQL (estructura y datos de prueba) y diagramas ER
│   └── .gitignore
├── src/                                  Prototipo por capas (Dominio, Aplicación, Infraestructura)
├── Tests/                                Pruebas unitarias (xUnit)
└── README.md                             Este archivo
```

> Los nombres de carpetas con espacios (por ejemplo `DB-Base de datos`) deben ir **entre comillas** en la consola.

## Novedades de la versión 1.3

- Logo y nombre **SISCOMI** en ambas versiones (pantalla de ingreso, barra superior e ícono de la ventana o pestaña).
- Reportes: **promedio por día**, botones «Últimos 7 días» y «Últimos 30 días» y aviso si «Desde» es posterior a «Hasta» (ya estaban en la web; ahora también en escritorio).
- Código de escritorio **comentado línea por línea** y con bloques `SOLUCIÓN MATEMÁTICA` que muestran la fórmula, un ejemplo numérico y dónde se aplica.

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

| Área | Fórmula | Qué calcula | Dónde está (escritorio) |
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
- [Node.js 18 o superior](https://nodejs.org/) (solo para la versión web)
- Visual Studio 2022 con .NET 8 (solo para la aplicación de escritorio)
- Opcional: [DBeaver](https://dbeaver.io/) o MySQL Workbench para administrar la base de datos

### 1. Crear la base de datos

Siga la guía de la sección **Configurar XAMPP y la base de datos**.

### 2. Versión web

Desde la carpeta `SISCOMI-Ver1.3/SISCOMI-VersionWeb1.3`:

```bash
npm install
cp .env.example .env     # en Windows (cmd): copy .env.example .env
npm start
```

Abra <http://localhost:3000>. Para entrar desde otro equipo, vea **Publicar el sitio con un túnel**.

### 3. Aplicación de escritorio

1. Abra `SISCOMI-Ver1.3/SISCOMI-VersionEjecutable1.3/ComedorSantaAna.csproj` en Visual Studio 2022.
2. Si su MySQL no es el estándar de XAMPP, ajuste las constantes del inicio de `Db.cs` (`Servidor`, `Puerto`, `BaseDatos`, `Usuario`, `Clave`).
3. Presione F5. Si hubo una versión anterior, borre antes las carpetas `bin` y `obj` de esa carpeta.

---

## Configurar XAMPP y la base de datos

1. **Instalar XAMPP.** Descárguelo de <https://www.apachefriends.org/> e instálelo. Con MySQL basta; Apache no es necesario.
2. **Iniciar MySQL.** Abra el *Panel de control de XAMPP* y pulse **Start** en la fila de **MySQL**. Debe ponerse en verde. La columna **Port(s)** muestra el puerto (normalmente `3306`). Si no arranca, otro programa usa ese puerto: ciérrelo o cambie el puerto y anótelo para el `.env` y `Db.cs`.
3. **Importar el script.** Elija una de estas formas (el archivo está en `DB-Base de datos`):
   - **DBeaver o MySQL Workbench:** cree una conexión MySQL a `localhost`, puerto `3306`, usuario `root`, sin contraseña; abra `BDProyectoIntegrador.sql` y ejecútelo completo (en DBeaver, `Alt + X`).
   - **phpMyAdmin:** inicie también Apache, abra <http://localhost/phpmyadmin>, pestaña *Importar* y elija el archivo.
   - **Consola:** `C:\xampp\mysql\bin\mysql.exe -u root < "BDProyectoIntegrador.sql"`
4. **Comprobar.** Debe existir la base `comedor_santa_ana` con 12 tablas y las vistas `vista_existencias` y `vista_resumen_nino`.

> **Atención:** el script empieza con `DROP DATABASE IF EXISTS comedor_santa_ana;`. Volver a ejecutarlo borra todos los datos y deja solo los registros de prueba. Haga una copia de seguridad antes de repetirlo en una base con datos reales.

El script incluye usuarios y registros ficticios de prueba. Antes de usar el sistema con datos reales, cree usuarios propios desde la pestaña *Usuarios* y desactive los de prueba.

### Configuración del servidor web (`.env`)

Copie `.env.example` como `.env` y complételo. Si no existe la plantilla, cree el archivo `.env` con estas variables:

| Variable | Significado | Valor típico en XAMPP |
|---|---|---|
| `DB_HOST` | Dónde está MySQL | `localhost` |
| `DB_PORT` | Puerto de MySQL | `3306` |
| `DB_USER` | Usuario de MySQL | `root` |
| `DB_PASSWORD` | Contraseña de MySQL | (vacía) |
| `DB_NAME` | Nombre de la base | `comedor_santa_ana` |
| `JWT_SECRET` | Clave que firma las sesiones | un texto largo y aleatorio |
| `PORT` | Puerto del sitio web | `3000` |

El archivo `.env` **nunca se sube a GitHub** (está en `.gitignore`). Se comparte solo por canales privados.

---

## Publicar el sitio con un túnel (acceso desde cualquier equipo)

Un túnel de Cloudflare permite abrir el sitio desde cualquier dispositivo con internet **sin abrir puertos del router ni configurar IP fijas**. La computadora donde corre el sistema debe permanecer encendida mientras se use.

1. Inicie MySQL en XAMPP (Start en verde).
2. Inicie el servidor web: en una terminal, dentro de `SISCOMI-VersionWeb1.3`, ejecute `npm start`. Debe verse un mensaje con `http://localhost:3000`; compruebe que abre en el navegador de esa misma computadora.
3. Instale `cloudflared` (una sola vez), en PowerShell:
   ```powershell
   winget install --id Cloudflare.cloudflared
   ```
   Cierre y vuelva a abrir la terminal después de instalarlo.
4. En una **segunda terminal** (deje la primera abierta):
   ```powershell
   cloudflared tunnel --url http://localhost:3000
   ```
5. Entre los mensajes aparece una dirección como `https://palabras-al-azar.trycloudflare.com`. Esa es la dirección pública: ábrala desde el celular o desde otra computadora.

**Cosas que debe saber**

- La dirección **cambia cada vez** que se reinicia el túnel. Es ideal para demostraciones y pruebas.
- Para cerrar el acceso, detenga el túnel con `Ctrl + C`. Mientras esté abierto, cualquiera que tenga la dirección puede ver la pantalla de ingreso.
- **Seguridad:** cambie las contraseñas de prueba, use un `JWT_SECRET` largo y no deje el túnel abierto sin necesidad. No comparta la dirección en lugares públicos.
- Si MySQL se apaga, el sitio muestra un mensaje claro y se recupera solo al volver a encender MySQL.
- Para una dirección fija se necesita una cuenta gratuita de Cloudflare y un dominio propio, usando un *túnel con nombre*.

**Alternativa: misma red Wi-Fi (sin internet).** En la computadora del sistema, ejecute `ipconfig` y anote la *Dirección IPv4* (por ejemplo `192.168.1.20`). Desde otro equipo de la misma red abra `http://192.168.1.20:3000`. Si no carga, permita Node.js en el Firewall de Windows (redes privadas).

---

## Arquitectura por capas (prototipo en `src/`)

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `Prisma.Dominio` | Entidades y reglas de negocio (RN1–RN8) | nada |
| `Prisma.Aplicacion` | Casos de uso (servicios) e interfaces (contratos) | Dominio |
| `Prisma.Infraestructura` | Implementaciones: memoria hoy, MySQL después | Aplicación, Dominio |
| `Prisma.Pruebas` | Pruebas unitarias con xUnit | todos |

Regla: las dependencias apuntan hacia adentro. El Dominio no conoce la base de datos ni la web. Para ejecutar las pruebas: `dotnet test`.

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

## Cómo trabajar

- Rama `main`: solo versiones que funcionan. Rama `develop`: integración. Cada tarea: `feature/<módulo>`. La rama `version-final` guarda la entrega completa del proyecto.
- Mensajes de commit: `feat:`, `fix:`, `test:`, `docs:`, `refactor:` + descripción corta.
- Todo cambio entra por Pull Request revisado por otro integrante.
- No subir contraseñas ni cadenas de conexión. Usar `.env` (ignorado por Git), `dotnet user-secrets` o variables de entorno.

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
| «No se pudo conectar con la base de datos» | MySQL está apagado: pulse Start en XAMPP. Revise que `DB_PORT` coincida con el puerto del panel. |
| `npm` no se reconoce | Instale Node.js 18 o superior y reabra la terminal. |
| `Cannot find module 'dotenv'` | Falta instalar las dependencias: ejecute `npm install` dentro de la carpeta con `server.js`. |
| Falta `JWT_SECRET` al hacer `npm start` | Cree el archivo `.env` (copie `.env.example`) y complete `JWT_SECRET`. |
| La página no abre con doble clic | Debe abrirse desde <http://localhost:3000> con el servidor encendido (`npm start`). |
| «Usuario o contraseña incorrectos» | Revise mayúsculas y minúsculas; compruebe que el usuario esté activo. |
| Error de *collation* al importar el SQL | Importe el `BDProyectoIntegrador.sql` de este repositorio, compatible con MariaDB (utf8mb4). |
| El túnel muestra error de conexión | Confirme que `npm start` sigue corriendo en `http://localhost:3000`. |
| El puerto 3000 está ocupado | Cambie `PORT` en `.env` y use ese número también en el comando del túnel. |
| La aplicación de escritorio no compila tras actualizar | Borre las carpetas `bin` y `obj` y vuelva a compilar. |

## Equipo · Grupo Prisma

Johan Camil Cayo Aroni (**Líder del proyecto**) · Jonas Mamani Villca · Esteban Alberto Revollo Villafan · Marcelo Torrez Calcina · Dennys Jhoel Martinez Ordoñez · Nahuel Matias Costa Benito

Docentes: Lic. Gerald Michael Gutierrez Maldonado, Lic. Monica Liz Ustariz Vasquez, Lic. Jonas Fernando Meruvia Perez, Lic. Vidal Estrada Veizaga.

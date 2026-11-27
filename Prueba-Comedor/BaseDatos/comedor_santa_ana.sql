-- =====================================================
-- Base de datos: Comedor Infantil Santa Ana (Grupo Prisma)
-- Motor: MySQL 8+ (compatible con Aiven + DBeaver)
-- Basado en el esquema relacional y el diagrama ER
-- =====================================================
-- En Aiven normalmente se usa la base "defaultdb", por eso no se crea otra.

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS pago_asistencia, detalle_donacion, donacion, producto,
                     asistencia, pago, nino, usuario;
SET FOREIGN_KEY_CHECKS = 1;

-- ---------- ESTRUCTURA ----------

CREATE TABLE usuario (
  id_usuario     INT AUTO_INCREMENT PRIMARY KEY,
  nombre_usuario VARCHAR(50)  NOT NULL UNIQUE,
  contrasena     VARCHAR(255) NOT NULL,           -- guardar siempre el hash, nunca texto plano
  rol            VARCHAR(30)  NOT NULL
) ENGINE=InnoDB;

CREATE TABLE nino (
  id_nino    INT AUTO_INCREMENT PRIMARY KEY,
  nombre     VARCHAR(60) NOT NULL,
  apellido   VARCHAR(60) NOT NULL,
  id_usuario INT NOT NULL,                        -- usuario que gestiona al niño
  CONSTRAINT fk_nino_usuario FOREIGN KEY (id_usuario) REFERENCES usuario(id_usuario)
) ENGINE=InnoDB;

CREATE TABLE asistencia (
  id_asistencia INT AUTO_INCREMENT PRIMARY KEY,
  fecha         DATE NOT NULL,
  id_nino       INT  NOT NULL,
  UNIQUE KEY uq_asistencia_dia (id_nino, fecha),  -- un niño no se registra dos veces el mismo día
  CONSTRAINT fk_asistencia_nino FOREIGN KEY (id_nino) REFERENCES nino(id_nino)
) ENGINE=InnoDB;

CREATE TABLE pago (
  id_pago        INT AUTO_INCREMENT PRIMARY KEY,
  fecha_pago     DATE NOT NULL,
  monto          DECIMAL(8,2) NOT NULL CHECK (monto > 0),
  modalidad_pago VARCHAR(30)  NOT NULL,
  id_nino        INT NOT NULL,
  CONSTRAINT fk_pago_nino FOREIGN KEY (id_nino) REFERENCES nino(id_nino)
) ENGINE=InnoDB;

CREATE TABLE pago_asistencia (
  id_pago       INT NOT NULL,
  id_asistencia INT NOT NULL,
  PRIMARY KEY (id_pago, id_asistencia),
  CONSTRAINT fk_pa_pago       FOREIGN KEY (id_pago)       REFERENCES pago(id_pago),
  CONSTRAINT fk_pa_asistencia FOREIGN KEY (id_asistencia) REFERENCES asistencia(id_asistencia)
) ENGINE=InnoDB;

CREATE TABLE producto (
  id_producto     INT AUTO_INCREMENT PRIMARY KEY,
  nombre_producto VARCHAR(80) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE donacion (
  id_donacion     INT AUTO_INCREMENT PRIMARY KEY,
  fecha_recepcion DATE NOT NULL
) ENGINE=InnoDB;

CREATE TABLE detalle_donacion (
  id_detalle          INT AUTO_INCREMENT PRIMARY KEY,
  cantidad_recibida   INT NOT NULL CHECK (cantidad_recibida > 0),
  cantidad_disponible INT NOT NULL CHECK (cantidad_disponible >= 0),
  fecha_vencimiento   DATE NULL,
  id_donacion         INT NOT NULL,
  id_producto         INT NOT NULL,
  CONSTRAINT chk_disponible CHECK (cantidad_disponible <= cantidad_recibida),
  CONSTRAINT fk_detalle_donacion FOREIGN KEY (id_donacion) REFERENCES donacion(id_donacion),
  CONSTRAINT fk_detalle_producto FOREIGN KEY (id_producto) REFERENCES producto(id_producto)
) ENGINE=InnoDB;

-- ---------- DATOS DE PRUEBA ----------

-- Usuarios (contraseña de prueba: "prueba123", guardada como hash SHA-256)
INSERT INTO usuario (id_usuario, nombre_usuario, contrasena, rol) VALUES
  (1, 'admin_prueba',     SHA2('prueba123', 256), 'administrador'),
  (2, 'voluntario_prueba', SHA2('prueba123', 256), 'voluntario');

-- 5 niños ficticios
INSERT INTO nino (id_nino, nombre, apellido, id_usuario) VALUES
  (1, 'Lucía',     'Mamani Quispe',    1),
  (2, 'Diego',     'Condori Flores',   1),
  (3, 'Valeria',   'Choque Gutiérrez', 2),
  (4, 'Sebastián', 'Villca Torrez',    2),
  (5, 'Camila',    'Rojas Apaza',      1);

-- Asistencias
INSERT INTO asistencia (id_asistencia, fecha, id_nino) VALUES
  (1,  '2026-11-23', 1), (2,  '2026-11-24', 1), (3,  '2026-11-25', 1),
  (4,  '2026-11-23', 2), (5,  '2026-11-24', 2),
  (6,  '2026-11-23', 3), (7,  '2026-11-25', 3),
  (8,  '2026-11-24', 4),
  (9,  '2026-11-25', 5), (10, '2026-11-26', 5);

-- Pagos (2 Bs por comida; el pago 1 cubre 3 asistencias por adelantado)
INSERT INTO pago (id_pago, fecha_pago, monto, modalidad_pago, id_nino) VALUES
  (1, '2026-11-23', 6.00, 'Efectivo', 1),
  (2, '2026-11-23', 2.00, 'Efectivo', 2),
  (3, '2026-11-24', 2.00, 'Efectivo', 2),
  (4, '2026-11-23', 2.00, 'QR',       3),
  (5, '2026-11-26', 2.00, 'Efectivo', 5);

INSERT INTO pago_asistencia (id_pago, id_asistencia) VALUES
  (1, 1), (1, 2), (1, 3),
  (2, 4), (3, 5),
  (4, 6),
  (5, 10);
-- Quedan asistencias sin pago (7, 8, 9) para probar reportes de deudas.

-- Productos y donaciones
INSERT INTO producto (id_producto, nombre_producto) VALUES
  (1, 'Arroz (kg)'), (2, 'Fideo (kg)'), (3, 'Aceite (litro)'),
  (4, 'Leche en polvo (bolsa)'), (5, 'Azúcar (kg)');

INSERT INTO donacion (id_donacion, fecha_recepcion) VALUES
  (1, '2026-11-10'),
  (2, '2026-11-20');

INSERT INTO detalle_donacion
  (id_detalle, cantidad_recibida, cantidad_disponible, fecha_vencimiento, id_donacion, id_producto) VALUES
  (1, 50, 32, '2027-06-30', 1, 1),
  (2, 30, 18, '2027-03-15', 1, 2),
  (3, 20, 20, '2026-12-05', 1, 4),   -- vence pronto: sirve para probar alertas
  (4, 15,  9, '2027-01-20', 2, 3),
  (5, 25, 25, NULL,         2, 5);

-- ---------- CONSULTAS DE VERIFICACIÓN ----------

-- Asistencias con su estado de pago
SELECT n.nombre, n.apellido, a.fecha,
       IF(pa.id_pago IS NULL, 'PENDIENTE', 'PAGADO') AS estado
FROM asistencia a
JOIN nino n ON n.id_nino = a.id_nino
LEFT JOIN pago_asistencia pa ON pa.id_asistencia = a.id_asistencia
ORDER BY a.fecha, n.apellido;

-- Productos que vencen en los próximos 30 días
SELECT p.nombre_producto, d.cantidad_disponible, d.fecha_vencimiento
FROM detalle_donacion d
JOIN producto p ON p.id_producto = d.id_producto
WHERE d.fecha_vencimiento <= DATE_ADD('2026-11-26', INTERVAL 30 DAY);

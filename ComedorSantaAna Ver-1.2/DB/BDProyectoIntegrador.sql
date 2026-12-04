DROP DATABASE IF EXISTS comedor_santa_ana;
CREATE DATABASE comedor_santa_ana
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
USE comedor_santa_ana;


CREATE TABLE usuario (
  id_usuario       INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nombres          VARCHAR(60)  NOT NULL,
  apellidos        VARCHAR(80)  NOT NULL,
  nombre_usuario   VARCHAR(30)  NOT NULL,
  contrasena_hash  CHAR(64)     NOT NULL,
  rol              ENUM('administrador','encargado_asistencia','encargado_inventario') NOT NULL,
  activo           TINYINT(1)   NOT NULL DEFAULT 1,
  fecha_creacion   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT pk_usuario PRIMARY KEY (id_usuario),
  CONSTRAINT uq_usuario_nombre_usuario UNIQUE (nombre_usuario)
) ENGINE=InnoDB;

-- ---------- MODULO 1: NINOS, ASISTENCIA Y PAGOS ----------
CREATE TABLE nino (
  id_nino           INT UNSIGNED NOT NULL AUTO_INCREMENT,
  id_usuario        INT UNSIGNED NOT NULL,           -- quien lo registro
  nombres           VARCHAR(60)  NOT NULL,
  apellido_paterno  VARCHAR(40)  NOT NULL,
  apellido_materno  VARCHAR(40)  NULL,
  fecha_nacimiento  DATE         NOT NULL,
  curso             VARCHAR(30)  NOT NULL,
  fecha_registro    DATE         NOT NULL,
  activo            TINYINT(1)   NOT NULL DEFAULT 1,
  CONSTRAINT pk_nino PRIMARY KEY (id_nino),
  -- RN1: cada nino tiene un registro unico
  CONSTRAINT uq_nino_identidad UNIQUE (nombres, apellido_paterno, apellido_materno, fecha_nacimiento),
  CONSTRAINT fk_nino_usuario FOREIGN KEY (id_usuario) REFERENCES usuario (id_usuario)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE asistencia (
  id_asistencia  INT UNSIGNED NOT NULL AUTO_INCREMENT,
  id_nino        INT UNSIGNED NOT NULL,
  id_usuario     INT UNSIGNED NOT NULL,              -- quien registro la asistencia
  fecha          DATE         NOT NULL,              -- RN2
  CONSTRAINT pk_asistencia PRIMARY KEY (id_asistencia),
  CONSTRAINT uq_asistencia_nino_fecha UNIQUE (id_nino, fecha),  -- una asistencia por dia
  CONSTRAINT fk_asistencia_nino FOREIGN KEY (id_nino) REFERENCES nino (id_nino)
    ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_asistencia_usuario FOREIGN KEY (id_usuario) REFERENCES usuario (id_usuario)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE pago (
  id_pago     INT UNSIGNED  NOT NULL AUTO_INCREMENT,
  id_nino     INT UNSIGNED  NOT NULL,
  id_usuario  INT UNSIGNED  NOT NULL,                -- quien cobro
  fecha_pago  DATE          NOT NULL,
  monto       DECIMAL(8,2)  NOT NULL,
  modalidad   ENUM('diario','semanal','mensual') NOT NULL,   -- RN4
  CONSTRAINT pk_pago PRIMARY KEY (id_pago),
  CONSTRAINT ck_pago_monto CHECK (monto > 0),
  CONSTRAINT fk_pago_nino FOREIGN KEY (id_nino) REFERENCES nino (id_nino)
    ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_pago_usuario FOREIGN KEY (id_usuario) REFERENCES usuario (id_usuario)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- Tabla intermedia N:M entre PAGO y ASISTENCIA (un pago semanal/mensual cubre varias asistencias)
CREATE TABLE pago_asistencia (
  id_pago         INT UNSIGNED  NOT NULL,
  id_asistencia   INT UNSIGNED  NOT NULL,
  monto_aplicado  DECIMAL(6,2)  NOT NULL DEFAULT 2.00,    -- RN3: cuota de 2 Bs por comida
  CONSTRAINT pk_pago_asistencia PRIMARY KEY (id_pago, id_asistencia),
  CONSTRAINT ck_pa_monto CHECK (monto_aplicado > 0),
  CONSTRAINT fk_pa_pago FOREIGN KEY (id_pago) REFERENCES pago (id_pago)
    ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_pa_asistencia FOREIGN KEY (id_asistencia) REFERENCES asistencia (id_asistencia)
    ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB;

-- Regla extra: el pago y la asistencia vinculados deben ser del MISMO nino
DELIMITER $$
CREATE TRIGGER trg_pago_asistencia_mismo_nino
BEFORE INSERT ON pago_asistencia
FOR EACH ROW
BEGIN
  IF (SELECT id_nino FROM pago WHERE id_pago = NEW.id_pago)
     <> (SELECT id_nino FROM asistencia WHERE id_asistencia = NEW.id_asistencia) THEN
    SIGNAL SQLSTATE '45000'
      SET MESSAGE_TEXT = 'El pago y la asistencia deben pertenecer al mismo nino';
  END IF;
END$$
DELIMITER ;

-- ---------- MODULO 2: DONATIVOS E INVENTARIO ----------
CREATE TABLE categoria (
  id_categoria  INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nombre        VARCHAR(50)  NOT NULL,
  requiere_frio TINYINT(1)   NOT NULL DEFAULT 0,     -- va al freezer / refrigerador
  CONSTRAINT pk_categoria PRIMARY KEY (id_categoria),
  CONSTRAINT uq_categoria_nombre UNIQUE (nombre)
) ENGINE=InnoDB;

CREATE TABLE unidad_medida (
  id_unidad     INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nombre        VARCHAR(30)  NOT NULL,
  abreviatura   VARCHAR(10)  NOT NULL,
  CONSTRAINT pk_unidad_medida PRIMARY KEY (id_unidad),
  CONSTRAINT uq_unidad_nombre UNIQUE (nombre),
  CONSTRAINT uq_unidad_abrev UNIQUE (abreviatura)
) ENGINE=InnoDB;

CREATE TABLE producto (
  id_producto   INT UNSIGNED NOT NULL AUTO_INCREMENT,
  id_categoria  INT UNSIGNED NOT NULL,
  id_unidad     INT UNSIGNED NOT NULL,
  nombre        VARCHAR(80)  NOT NULL,
  perecedero    TINYINT(1)   NOT NULL DEFAULT 0,
  CONSTRAINT pk_producto PRIMARY KEY (id_producto),
  CONSTRAINT uq_producto_nombre UNIQUE (nombre),
  CONSTRAINT fk_producto_categoria FOREIGN KEY (id_categoria) REFERENCES categoria (id_categoria)
    ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_producto_unidad FOREIGN KEY (id_unidad) REFERENCES unidad_medida (id_unidad)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE donante (
  id_donante  INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nombre      VARCHAR(80)  NOT NULL,
  tipo        ENUM('empresa','comercio','parroquia','asociacion','persona') NOT NULL,
  telefono    VARCHAR(15)  NULL,
  CONSTRAINT pk_donante PRIMARY KEY (id_donante),
  CONSTRAINT uq_donante_nombre UNIQUE (nombre)
) ENGINE=InnoDB;

CREATE TABLE donacion (
  id_donacion    INT UNSIGNED NOT NULL AUTO_INCREMENT,
  id_donante     INT UNSIGNED NOT NULL,
  id_usuario     INT UNSIGNED NOT NULL,              -- quien recibio el donativo
  fecha_ingreso  DATE         NOT NULL,
  observacion    VARCHAR(150) NULL,
  CONSTRAINT pk_donacion PRIMARY KEY (id_donacion),
  CONSTRAINT fk_donacion_donante FOREIGN KEY (id_donante) REFERENCES donante (id_donante)
    ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_donacion_usuario FOREIGN KEY (id_usuario) REFERENCES usuario (id_usuario)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- Cada fila es un LOTE: la fecha de vencimiento depende del lote, no del producto
CREATE TABLE detalle_donacion (
  id_detalle         INT UNSIGNED  NOT NULL AUTO_INCREMENT,
  id_donacion        INT UNSIGNED  NOT NULL,
  id_producto        INT UNSIGNED  NOT NULL,
  cantidad           DECIMAL(10,2) NOT NULL,
  fecha_vencimiento  DATE          NULL,             -- RN6: cuando corresponda
  CONSTRAINT pk_detalle_donacion PRIMARY KEY (id_detalle),
  CONSTRAINT ck_detalle_cantidad CHECK (cantidad > 0),
  CONSTRAINT fk_detalle_donacion FOREIGN KEY (id_donacion) REFERENCES donacion (id_donacion)
    ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_detalle_producto FOREIGN KEY (id_producto) REFERENCES producto (id_producto)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- Salidas del deposito: permiten calcular cantidad disponible = recibida - salidas
CREATE TABLE salida_inventario (
  id_salida     INT UNSIGNED  NOT NULL AUTO_INCREMENT,
  id_detalle    INT UNSIGNED  NOT NULL,
  id_usuario    INT UNSIGNED  NOT NULL,
  fecha_salida  DATE          NOT NULL,
  cantidad      DECIMAL(10,2) NOT NULL,
  motivo        ENUM('consumo','vencido','merma') NOT NULL,
  CONSTRAINT pk_salida_inventario PRIMARY KEY (id_salida),
  CONSTRAINT ck_salida_cantidad CHECK (cantidad > 0),
  CONSTRAINT fk_salida_detalle FOREIGN KEY (id_detalle) REFERENCES detalle_donacion (id_detalle)
    ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_salida_usuario FOREIGN KEY (id_usuario) REFERENCES usuario (id_usuario)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- =====================================================================
-- 2. INSERCION DE DATOS (15 registros por tabla)
-- =====================================================================

-- ---------- usuario (15) ----------
-- Las contrasenas se guardan como hash SHA-256 (ejemplo academico; en la app real usar bcrypt)
INSERT INTO usuario (nombres, apellidos, nombre_usuario, contrasena_hash, rol) VALUES
('Teodora',   'Mamani Quispe',    'tmamani',    SHA2('Clave#01',256), 'administrador'),
('Marta',     'Condori Rojas',    'mcondori',   SHA2('Clave#02',256), 'encargado_asistencia'),
('Rosa',      'Flores Vargas',    'rflores',    SHA2('Clave#03',256), 'encargado_inventario'),
('Elena',     'Choque Mendoza',   'echoque',    SHA2('Clave#04',256), 'encargado_asistencia'),
('Juana',     'Gutierrez Pinto',  'jgutierrez', SHA2('Clave#05',256), 'encargado_inventario'),
('Carmen',    'Ticona Lara',      'cticona',    SHA2('Clave#06',256), 'encargado_asistencia'),
('Sofia',     'Aguilar Rocha',    'saguilar',   SHA2('Clave#07',256), 'encargado_inventario'),
('Lucia',     'Vargas Soria',     'lvargas',    SHA2('Clave#08',256), 'encargado_asistencia'),
('Paulina',   'Arce Vega',        'parce',      SHA2('Clave#09',256), 'encargado_inventario'),
('Nelly',     'Burgos Salinas',   'nburgos',    SHA2('Clave#10',256), 'encargado_asistencia'),
('Gladys',    'Terrazas Cruz',    'gterrazas',  SHA2('Clave#11',256), 'encargado_inventario'),
('Ana Maria', 'Zurita Paz',       'azurita',    SHA2('Clave#12',256), 'encargado_asistencia'),
('Delia',     'Montano Rios',     'dmontano',   SHA2('Clave#13',256), 'encargado_inventario'),
('Silvia',    'Camacho Pena',     'scamacho',   SHA2('Clave#14',256), 'encargado_asistencia'),
('Olga',      'Herbas Duran',     'oherbas',    SHA2('Clave#15',256), 'administrador');

-- ---------- nino (15) - datos ficticios ----------
INSERT INTO nino (id_usuario, nombres, apellido_paterno, apellido_materno, fecha_nacimiento, curso, fecha_registro) VALUES
(1,  'Luis Fernando',   'Quispe',    'Mamani',  '2014-03-12', '5to Primaria',    '2026-02-03'),
(1,  'Maria Alejandra', 'Condori',   'Flores',  '2015-07-21', '4to Primaria',    '2026-02-03'),
(2,  'Jose Miguel',     'Choque',    'Rojas',   '2013-11-05', '6to Primaria',    '2026-02-04'),
(2,  'Ana Lucia',       'Vargas',    'Pinto',   '2012-01-18', '1ro Secundaria',  '2026-02-04'),
(2,  'Carlos Andres',   'Gutierrez', 'Lara',    '2016-05-30', '3ro Primaria',    '2026-02-10'),
(4,  'Daniela',         'Ticona',    'Soria',   '2017-09-09', '2do Primaria',    '2026-02-10'),
(4,  'Diego Armando',   'Aguilar',   'Arce',    '2011-12-02', '2do Secundaria',  '2026-03-02'),
(4,  'Valeria',         'Rocha',     'Vega',    '2014-08-14', '5to Primaria',    '2026-03-02'),
(6,  'Kevin',           'Burgos',    'Terrazas','2015-02-27', '4to Primaria',    '2026-03-16'),
(6,  'Camila Fernanda', 'Cruz',      'Zurita',  '2017-04-04', '2do Primaria',    '2026-03-16'),
(6,  'Mateo',           'Paz',       'Montano', '2018-06-19', '1ro Primaria',    '2026-04-06'),
(8,  'Ximena',          'Rios',      'Camacho', '2013-10-23', '6to Primaria',    '2026-04-06'),
(8,  'Bruno',           'Pena',      'Herbas',  '2012-07-11', '1ro Secundaria',  '2026-05-04'),
(10, 'Sofia Isabel',    'Duran',     'Calle',   '2016-01-25', '3ro Primaria',    '2026-05-04'),
(10, 'Adrian',          'Salinas',   'Mendoza', '2011-09-16', '2do Secundaria',  '2026-06-01');

-- ---------- asistencia (15) - semana del 09/11 al 13/11/2026 ----------
INSERT INTO asistencia (id_nino, id_usuario, fecha) VALUES
(1,  2,  '2026-11-09'),   -- 1
(2,  2,  '2026-11-09'),   -- 2
(3,  2,  '2026-11-09'),   -- 3
(1,  4,  '2026-11-10'),   -- 4
(2,  4,  '2026-11-10'),   -- 5
(4,  4,  '2026-11-10'),   -- 6
(1,  6,  '2026-11-11'),   -- 7
(5,  6,  '2026-11-11'),   -- 8
(6,  6,  '2026-11-11'),   -- 9
(3,  8,  '2026-11-12'),   -- 10
(7,  8,  '2026-11-12'),   -- 11
(8,  8,  '2026-11-12'),   -- 12
(1,  10, '2026-11-13'),   -- 13
(9,  10, '2026-11-13'),   -- 14
(10, 10, '2026-11-13');   -- 15

-- ---------- pago (15) ----------
-- Pagos 1-10: cubren las 15 asistencias de la semana (diario / semanal)
-- Pagos 11-15: pagos mensuales o semanales anticipados / de periodos anteriores
INSERT INTO pago (id_nino, id_usuario, fecha_pago, monto, modalidad) VALUES
(1,  10, '2026-11-13',  8.00, 'semanal'),   -- 1  cubre 4 asistencias
(2,  4,  '2026-11-10',  4.00, 'semanal'),   -- 2  cubre 2 asistencias
(3,  8,  '2026-11-12',  4.00, 'semanal'),   -- 3  cubre 2 asistencias
(4,  4,  '2026-11-10',  2.00, 'diario'),    -- 4
(5,  6,  '2026-11-11',  2.00, 'diario'),    -- 5
(6,  6,  '2026-11-11',  2.00, 'diario'),    -- 6
(7,  8,  '2026-11-12',  2.00, 'diario'),    -- 7
(8,  8,  '2026-11-12',  2.00, 'diario'),    -- 8
(9,  10, '2026-11-13',  2.00, 'diario'),    -- 9
(10, 10, '2026-11-13',  2.00, 'diario'),    -- 10
(11, 2,  '2026-11-02', 40.00, 'mensual'),   -- 11
(12, 12, '2026-10-27', 30.00, 'mensual'),   -- 12 (reunion mensual de padres)
(13, 12, '2026-10-27', 36.00, 'mensual'),   -- 13 (reunion mensual de padres)
(14, 2,  '2026-11-09', 10.00, 'semanal'),   -- 14 (anticipado)
(15, 2,  '2026-11-09', 10.00, 'semanal');   -- 15 (anticipado)

-- ---------- pago_asistencia (15) ----------
INSERT INTO pago_asistencia (id_pago, id_asistencia, monto_aplicado) VALUES
(1, 1,  2.00), (1, 4,  2.00), (1, 7,  2.00), (1, 13, 2.00),   -- nino 1 (pago semanal)
(2, 2,  2.00), (2, 5,  2.00),                                  -- nino 2
(3, 3,  2.00), (3, 10, 2.00),                                  -- nino 3
(4, 6,  2.00),
(5, 8,  2.00),
(6, 9,  2.00),
(7, 11, 2.00),
(8, 12, 2.00),
(9, 14, 2.00),
(10,15, 2.00);

-- ---------- categoria (15) ----------
INSERT INTO categoria (nombre, requiere_frio) VALUES
('Cereales y granos',        0),   -- 1
('Harinas',                  0),   -- 2
('Azucares y endulzantes',   0),   -- 3
('Lacteos',                  1),   -- 4
('Carnes rojas',             1),   -- 5
('Aves',                     1),   -- 6
('Pescados y conservas',     0),   -- 7
('Verduras y hortalizas',    0),   -- 8
('Frutas',                   0),   -- 9
('Tuberculos',               0),   -- 10
('Legumbres',                0),   -- 11
('Aceites y grasas',         0),   -- 12
('Condimentos y sal',        0),   -- 13
('Bebidas y refrescos',      0),   -- 14
('Panaderia y galletas',     0);   -- 15

-- ---------- unidad_medida (15) ----------
INSERT INTO unidad_medida (nombre, abreviatura) VALUES
('Kilogramo',  'kg'),     -- 1
('Gramo',      'g'),      -- 2
('Litro',      'l'),      -- 3
('Mililitro',  'ml'),     -- 4
('Botella',    'bot'),    -- 5
('Lata',       'lata'),   -- 6
('Unidad',     'un'),     -- 7
('Caja',       'caja'),   -- 8
('Bolsa',      'bolsa'),  -- 9
('Paquete',    'paq'),    -- 10
('Docena',     'doc'),    -- 11
('Atado',      'atado'),  -- 12
('Quintal',    'qq'),     -- 13
('Arroba',     '@'),      -- 14
('Libra',      'lb');     -- 15

-- ---------- producto (15) ----------
INSERT INTO producto (id_categoria, id_unidad, nombre, perecedero) VALUES
(3,  1, 'Azucar blanca',        0),   -- 1
(4,  5, 'Yogurt 1L',            1),   -- 2
(7,  6, 'Atun en lata',         0),   -- 3
(2,  1, 'Harina de trigo',      0),   -- 4
(1,  1, 'Quinua real',          0),   -- 5
(5,  1, 'Carne molida de res',  1),   -- 6
(1,  1, 'Arroz',                0),   -- 7
(1,  1, 'Fideo',                0),   -- 8
(10, 1, 'Papa',                 0),   -- 9
(6,  1, 'Pollo',                1),   -- 10
(12, 3, 'Aceite comestible',    0),   -- 11
(11, 1, 'Lenteja',              0),   -- 12
(4,  3, 'Leche fresca',         1),   -- 13
(8,  1, 'Zanahoria',            1),   -- 14
(13, 1, 'Sal yodada',           0);   -- 15

-- ---------- donante (15) - telefonos ficticios ----------
INSERT INTO donante (nombre, tipo, telefono) VALUES
('Ingenio Azucarero',          'empresa',    '70010001'),   -- 1
('Lacteos del Valle',          'empresa',    '70010002'),   -- 2
('Empresa Constructora',       'empresa',    '70010003'),   -- 3
('Panaderia Central',          'comercio',   '70010004'),   -- 4
('Asociacion de Productores',  'asociacion', '70010005'),   -- 5
('Carniceria San Jose',        'comercio',   '70010006'),   -- 6
('Parroquia Santa Ana',        'parroquia',  '70010007'),   -- 7
('Avicola Los Andes',          'empresa',    '70010008'),   -- 8
('Molino Cochabamba',          'empresa',    '70010009'),   -- 9
('Distribuidora El Trebol',    'empresa',    '70010010'),   -- 10
('Verduras Dona Rosa',         'comercio',   '70010011'),   -- 11
('Familia Quiroga',            'persona',    '70010012'),   -- 12
('Supermercado Central',       'comercio',   '70010013'),   -- 13
('Aceitera del Valle',         'empresa',    '70010014'),   -- 14
('Comercial Sumaj',            'comercio',   '70010015');   -- 15

-- ---------- donacion (15) ----------
INSERT INTO donacion (id_donante, id_usuario, fecha_ingreso, observacion) VALUES
(1,  3,  '2026-11-12', 'Donativo de azucar'),
(2,  3,  '2026-11-13', 'Perecedero: usar esta semana'),
(3,  5,  '2026-11-14', 'Donativo de conservas'),
(4,  5,  '2026-11-15', 'Proximo a vencer'),
(5,  7,  '2026-11-16', 'Producto nacional'),
(6,  7,  '2026-11-17', 'Perecedero: va al freezer'),
(9,  9,  '2026-11-18', 'Donativo de arroz'),
(10, 9,  '2026-11-18', 'Donativo de fideo'),
(11, 11, '2026-11-19', 'Papa de la semana'),
(8,  11, '2026-11-20', 'Pollo congelado'),
(14, 13, '2026-11-20', 'Aceite en bidones'),
(15, 13, '2026-11-21', 'Lenteja seleccionada'),
(13, 3,  '2026-11-23', 'Leche proxima a vencer'),
(12, 5,  '2026-11-24', 'Donacion familiar'),
(7,  7,  '2026-11-25', 'Colecta de la misa dominical');

-- ---------- detalle_donacion (15) - los 6 primeros son los lotes del informe ----------
INSERT INTO detalle_donacion (id_donacion, id_producto, cantidad, fecha_vencimiento) VALUES
(1,  1,  100.00, '2027-09-20'),   -- 1  Azucar blanca (DON-047)
(2,  2,   30.00, '2026-11-21'),   -- 2  Yogurt 1L     (DON-048)
(3,  3,  120.00, '2028-11-15'),   -- 3  Atun en lata  (DON-049)
(4,  4,   75.00, '2026-12-05'),   -- 4  Harina        (DON-050)
(5,  5,   40.00, '2027-07-30'),   -- 5  Quinua        (DON-051)
(6,  6,   20.00, '2026-11-19'),   -- 6  Carne molida  (DON-052)
(7,  7,  150.00, '2027-06-30'),   -- 7  Arroz
(8,  8,   60.00, '2027-03-15'),   -- 8  Fideo
(9,  9,  200.00, '2026-12-20'),   -- 9  Papa
(10, 10,  40.00, '2026-12-01'),   -- 10 Pollo
(11, 11,  50.00, '2027-05-10'),   -- 11 Aceite
(12, 12,  35.00, '2027-08-01'),   -- 12 Lenteja
(13, 13,  80.00, '2026-11-30'),   -- 13 Leche
(14, 14,  45.00, '2026-12-03'),   -- 14 Zanahoria
(15, 15,  25.00, '2028-01-31');   -- 15 Sal

-- ---------- salida_inventario (15) ----------
INSERT INTO salida_inventario (id_detalle, id_usuario, fecha_salida, cantidad, motivo) VALUES
(1,  3,  '2026-11-16', 10.00, 'consumo'),
(2,  3,  '2026-11-18', 20.00, 'consumo'),
(2,  5,  '2026-11-22', 10.00, 'vencido'),
(3,  5,  '2026-11-18', 30.00, 'consumo'),
(4,  5,  '2026-11-19', 15.00, 'consumo'),
(5,  7,  '2026-11-20',  8.00, 'consumo'),
(6,  7,  '2026-11-18', 12.00, 'consumo'),
(6,  7,  '2026-11-20',  8.00, 'vencido'),
(7,  9,  '2026-11-19', 40.00, 'consumo'),
(8,  9,  '2026-11-20', 12.00, 'consumo'),
(9,  11, '2026-11-20', 50.00, 'consumo'),
(10, 11, '2026-11-23', 10.00, 'consumo'),
(11, 13, '2026-11-23',  6.00, 'consumo'),
(12, 13, '2026-11-23',  5.00, 'consumo'),
(13, 13, '2026-11-24', 20.00, 'consumo');

-- =====================================================================
-- 3. VISTAS (RF5 y reportes)
-- =====================================================================

-- Existencias por lote con alerta de vencimiento (compara con la fecha actual)
CREATE OR REPLACE VIEW vista_existencias AS
SELECT
  dd.id_detalle                                   AS lote,
  p.nombre                                        AS producto,
  c.nombre                                        AS categoria,
  dd.cantidad                                     AS cantidad_recibida,
  IFNULL(s.total_salidas, 0)                      AS cantidad_salida,
  dd.cantidad - IFNULL(s.total_salidas, 0)        AS cantidad_disponible,
  u.abreviatura                                   AS unidad,
  dd.fecha_vencimiento,
  CASE
    WHEN dd.fecha_vencimiento IS NULL                                  THEN 'Sin vencimiento'
    WHEN dd.fecha_vencimiento <  CURDATE()                             THEN 'Vencido'
    WHEN dd.fecha_vencimiento =  CURDATE()                             THEN 'Vence hoy'
    WHEN dd.fecha_vencimiento <= DATE_ADD(CURDATE(), INTERVAL 7 DAY)   THEN 'Proximo a vencer'
    ELSE 'Optimo'
  END                                             AS estado
FROM detalle_donacion dd
JOIN producto p       ON p.id_producto  = dd.id_producto
JOIN categoria c      ON c.id_categoria = p.id_categoria
JOIN unidad_medida u  ON u.id_unidad    = p.id_unidad
LEFT JOIN (
  SELECT id_detalle, SUM(cantidad) AS total_salidas
  FROM salida_inventario
  GROUP BY id_detalle
) s ON s.id_detalle = dd.id_detalle;

-- Resumen por nino: asistencias, total a pagar (2 Bs c/u), pagado y saldo
CREATE OR REPLACE VIEW vista_resumen_nino AS
SELECT
  n.id_nino,
  CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) AS nino,
  COUNT(a.id_asistencia)                                  AS total_asistencias,
  COUNT(a.id_asistencia) * 2.00                           AS total_a_pagar,
  IFNULL(SUM(pa.pagado), 0)                               AS total_pagado,
  COUNT(a.id_asistencia) * 2.00 - IFNULL(SUM(pa.pagado),0) AS saldo_pendiente
FROM nino n
LEFT JOIN asistencia a ON a.id_nino = n.id_nino
LEFT JOIN (
  SELECT id_asistencia, SUM(monto_aplicado) AS pagado
  FROM pago_asistencia
  GROUP BY id_asistencia
) pa ON pa.id_asistencia = a.id_asistencia
GROUP BY n.id_nino, n.nombres, n.apellido_paterno, n.apellido_materno;

-- =====================================================================
-- 4. CONSULTAS DE VERIFICACION
-- =====================================================================
SELECT 'usuario' AS tabla, COUNT(*) AS filas FROM usuario
UNION ALL SELECT 'nino', COUNT(*) FROM nino
UNION ALL SELECT 'asistencia', COUNT(*) FROM asistencia
UNION ALL SELECT 'pago', COUNT(*) FROM pago
UNION ALL SELECT 'pago_asistencia', COUNT(*) FROM pago_asistencia
UNION ALL SELECT 'categoria', COUNT(*) FROM categoria
UNION ALL SELECT 'unidad_medida', COUNT(*) FROM unidad_medida
UNION ALL SELECT 'producto', COUNT(*) FROM producto
UNION ALL SELECT 'donante', COUNT(*) FROM donante
UNION ALL SELECT 'donacion', COUNT(*) FROM donacion
UNION ALL SELECT 'detalle_donacion', COUNT(*) FROM detalle_donacion
UNION ALL SELECT 'salida_inventario', COUNT(*) FROM salida_inventario;

SELECT * FROM vista_existencias ORDER BY fecha_vencimiento;
SELECT * FROM vista_resumen_nino;
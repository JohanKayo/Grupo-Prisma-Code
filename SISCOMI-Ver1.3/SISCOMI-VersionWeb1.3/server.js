// API del Comedor Infantil Santa Ana  ·  Express + mysql2 + MySQL/MariaDB (XAMPP)
const path    = require('path');
require('dotenv').config({ path: path.join(__dirname, '.env') }); // el .env junto a este archivo
const express = require('express');
const mysql   = require('mysql2/promise');
const jwt     = require('jsonwebtoken');
const crypto  = require('crypto');

const app = express();
app.disable('x-powered-by');
app.use((req, res, next) => {            // cabeceras básicas de seguridad (OWASP)
  res.set({ 'X-Content-Type-Options': 'nosniff', 'X-Frame-Options': 'DENY', 'Referrer-Policy': 'no-referrer' });
  if (req.path.startsWith('/api')) res.set('Cache-Control', 'no-store');
  next();
});
app.use(express.json({ limit: '50kb' }));
app.use(express.static(path.join(__dirname, 'public')));

const CUOTA = 2; // Bs por comida (RN3)

const pool = mysql.createPool({
  host:     process.env.DB_HOST || 'localhost',
  port:     Number(process.env.DB_PORT) || 3306,
  user:     process.env.DB_USER,
  password: process.env.DB_PASSWORD,
  database: process.env.DB_NAME,
  waitForConnections: true,
  connectionLimit: 10,
  connectTimeout: 5000,        // si MySQL está apagado, falla rápido en vez de quedarse esperando
  dateStrings: true            // las fechas llegan como 'YYYY-MM-DD' (sin desfases de zona horaria)
});

// ---------- utilidades ----------
const sha256 = txt => crypto.createHash('sha256').update(txt).digest('hex');
const fail = (status, msg) => { const e = new Error(msg); e.status = status; throw e; };
const hoyLocal = () => new Date().toLocaleDateString('en-CA');          // 'YYYY-MM-DD' de hoy
const esFecha = s => {                                                  // fecha real del calendario
  if (typeof s !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(s)) return false;
  const d = new Date(s + 'T00:00:00Z');
  return !Number.isNaN(d.getTime()) && d.toISOString().slice(0, 10) === s;
};

// ---------- validación de entradas (el servidor nunca confía en lo que envía el navegador) ----------
const CURSOS = ['1ro Primaria','2do Primaria','3ro Primaria','4to Primaria','5to Primaria','6to Primaria',
                '1ro Secundaria','2do Secundaria','3ro Secundaria','4to Secundaria','5to Secundaria','6to Secundaria'];
const REGLAS = {
  nombre:   { re: /^\p{L}[\p{L} .'’-]*$/u,        msg: e => `«${e}» solo admite letras, espacios, punto, apóstrofo y guion (sin números ni símbolos)` },
  usuario:  { re: /^[A-Za-z0-9][A-Za-z0-9._-]*$/, msg: e => `«${e}» solo admite letras, números, punto, guion y guion bajo (sin espacios ni símbolos)` },
  texto:    { re: /^[^<>]*$/,                     msg: e => `«${e}» no puede contener los símbolos < ni >` },
  telefono: { re: /^[0-9+() -]+$/,                msg: e => `«${e}» solo admite números, espacios, + ( ) y guion` }
};
const limpiar = v => typeof v === 'string' ? v.replace(/\s+/g, ' ').trim() : '';   // quita espacios sobrantes
function texto(v, etiqueta, max, tipo = 'texto', obligatorio = true, min = 1) {
  const s = limpiar(v);
  if (!s) { if (obligatorio) fail(400, `Falta completar «${etiqueta}»`); return null; }
  if (s.length < min) fail(400, `«${etiqueta}» debe tener al menos ${min} caracteres`);
  if (s.length > max) fail(400, `«${etiqueta}» no puede tener más de ${max} caracteres`);
  if (!REGLAS[tipo].re.test(s)) fail(400, REGLAS[tipo].msg(etiqueta));
  return s;
}
function entero(v, etiqueta) {
  const n = Number(v);
  if (!Number.isInteger(n) || n <= 0) fail(400, `${etiqueta} no es válido`);
  return n;
}
function cantidad(v, etiqueta = 'La cantidad') {
  const c = Number(v);
  if (!(c > 0)) fail(400, `${etiqueta} debe ser mayor a 0`);
  if (c > 100000) fail(400, `${etiqueta} no puede pasar de 100000`);
  if (Math.abs(c * 100 - Math.round(c * 100)) > 1e-6) fail(400, `${etiqueta} admite como máximo 2 decimales`);
  return c;
}
function fechaPasada(v, etiqueta, obligatoria = true) {                 // fecha válida y no futura
  if (v == null || v === '') { if (obligatoria) fail(400, `Indica la ${etiqueta}`); return null; }
  if (!esFecha(v)) fail(400, `La ${etiqueta} no es válida`);
  if (v > hoyLocal()) fail(400, `La ${etiqueta} no puede ser una fecha futura`);
  return v;
}

// ---------- errores: siempre responden JSON y nunca muestran detalles internos ----------
const ERR_CONEXION = new Set(['ECONNREFUSED', 'ETIMEDOUT', 'ECONNRESET', 'EHOSTUNREACH', 'ENOTFOUND', 'EPIPE',
  'PROTOCOL_CONNECTION_LOST', 'PROTOCOL_ENQUEUE_AFTER_FATAL_ERROR', 'ER_CON_COUNT_ERROR', 'ER_SERVER_SHUTDOWN',
  'ER_ACCESS_DENIED_ERROR', 'ER_BAD_DB_ERROR', 'ER_HOST_NOT_PRIVILEGED', 'POOL_CLOSED']);
function responderError(res, err) {
  if (err.status) return res.status(err.status).json({ error: err.message });
  if (ERR_CONEXION.has(err.code) || err.fatal) {
    console.error('Base de datos no disponible:', err.code || err.message);
    return res.status(503).json({ error: 'No se pudo conectar con la base de datos. Verifica que MySQL esté encendido en XAMPP y vuelve a intentarlo.' });
  }
  switch (err.code) {
    case 'ER_DUP_ENTRY':
      return res.status(409).json({ error: 'Ya existe un registro igual (dato duplicado)' });
    case 'ER_DATA_TOO_LONG':
      return res.status(400).json({ error: 'Alguno de los textos es demasiado largo' });
    case 'ER_WARN_DATA_OUT_OF_RANGE': case 'ER_DATA_OUT_OF_RANGE':
    case 'ER_TRUNCATED_WRONG_VALUE': case 'ER_TRUNCATED_WRONG_VALUE_FOR_FIELD':
      return res.status(400).json({ error: 'Algún dato tiene un valor no válido' });
    case 'ER_NO_REFERENCED_ROW_2':
      return res.status(409).json({ error: 'Uno de los datos elegidos ya no existe. Actualiza la pantalla e inténtalo de nuevo' });
    case 'ER_ROW_IS_REFERENCED_2':
      return res.status(409).json({ error: 'No se puede eliminar: otros registros dependen de este dato' });
  }
  if (err.sqlState === '45000') return res.status(400).json({ error: err.sqlMessage });
  console.error(err);
  res.status(500).json({ error: 'Ocurrió un error inesperado. Inténtalo de nuevo; si se repite, avisa al administrador.' });
}
// Captura errores de cualquier ruta async y responde con JSON
const wrap = fn => (req, res) => fn(req, res).catch(err => responderError(res, err));

// Ejecuta varias consultas como una sola operación (todo o nada)
async function tx(fn) {
  const cn = await pool.getConnection();
  try {
    await cn.beginTransaction();
    const r = await fn(cn);
    await cn.commit();
    return r;
  } catch (e) {
    try { await cn.rollback(); } catch { /* si la conexión se cayó, se conserva el error original */ }
    throw e;
  } finally { cn.release(); }
}

// Seguridad: token + roles (el administrador siempre tiene permiso).
// Además se confirma en la base que el usuario sigue activo: si se desactiva, pierde el acceso de inmediato.
function auth(...roles) {
  return async (req, res, next) => {
    try {
      const token = (req.headers.authorization || '').replace(/^Bearer /, '');
      try { req.user = jwt.verify(token, process.env.JWT_SECRET); }
      catch { return res.status(401).json({ error: 'Sesión no válida' }); }
      const [rows] = await pool.query('SELECT activo, rol FROM usuario WHERE id_usuario = ?', [req.user.id]);
      if (!rows[0] || !rows[0].activo) return res.status(401).json({ error: 'Tu usuario ya no está activo' });
      req.user.rol = rows[0].rol;
      if (roles.length && req.user.rol !== 'administrador' && !roles.includes(req.user.rol))
        return res.status(403).json({ error: 'No tienes permiso para esta acción' });
      next();
    } catch (err) { responderError(res, err); }
  };
}

// Asistencias que todavía no tienen ningún pago asociado
const SIN_PAGO = `NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)`;

// =====================================================================
// 1. SALUD Y LOGIN
// =====================================================================
app.get('/api/salud', wrap(async (req, res) => {
  await pool.query('SELECT 1');
  res.json({ ok: true, mensaje: 'Conectado a MySQL' });
}));

app.post('/api/login', wrap(async (req, res) => {
  // Solo se aceptan textos: un objeto en lugar de texto podría alterar la consulta
  const usuario = limpiar(req.body?.usuario);
  const clave = typeof req.body?.clave === 'string' ? req.body.clave : '';
  if (!usuario || usuario.length > 100 || !clave || clave.length > 200)
    fail(401, 'Usuario o contraseña incorrectos');
  const [rows] = await pool.query('SELECT * FROM usuario WHERE nombre_usuario = ? AND activo = 1', [usuario]);
  const u = rows[0];
  if (!u || u.contrasena_hash !== sha256(clave))
    fail(401, 'Usuario o contraseña incorrectos');
  const token = jwt.sign({ id: u.id_usuario, usuario: u.nombre_usuario, rol: u.rol },
                         process.env.JWT_SECRET, { expiresIn: '8h' });
  res.json({ token, usuario: { nombres: `${u.nombres} ${u.apellidos}`.trim(), rol: u.rol } });
}));

// =====================================================================
// 2. PANEL
// =====================================================================
app.get('/api/panel', auth(), wrap(async (req, res) => {
  const [[n]] = await pool.query('SELECT COUNT(*) c FROM nino WHERE activo = 1');
  const [[h]] = await pool.query('SELECT COUNT(*) c FROM asistencia WHERE fecha = CURDATE()');
  const [[p]] = await pool.query(`SELECT COUNT(*) c FROM asistencia a WHERE ${SIN_PAGO}`);
  const [[t]] = await pool.query('SELECT IFNULL(SUM(monto),0) s FROM pago');
  const [stock] = await pool.query('SELECT * FROM vista_existencias WHERE cantidad_disponible > 0');
  res.json({
    ninos: n.c, presentes_hoy: h.c, por_cobrar: p.c * CUOTA, total_cobrado: Number(t.s),
    lotes_stock: stock.length,
    alertas: stock.filter(l => l.estado !== 'Optimo' && l.estado !== 'Sin vencimiento')
  });
}));

// =====================================================================
// 3. NIÑOS (RF1)
// =====================================================================
app.get('/api/ninos', auth(), wrap(async (req, res) => {
  const [rows] = await pool.query(
    `SELECT n.id_nino, n.nombres, n.apellido_paterno, n.apellido_materno, n.fecha_nacimiento, n.curso,
            (SELECT COUNT(*) FROM asistencia a WHERE a.id_nino = n.id_nino) AS asistencias
     FROM nino n WHERE n.activo = 1 ORDER BY n.apellido_paterno, n.nombres`);
  res.json(rows);
}));

app.post('/api/ninos', auth('encargado_asistencia'), wrap(async (req, res) => {
  const b = req.body || {};
  const nombres = texto(b.nombres, 'Nombres', 60, 'nombre', true, 2);
  const ap      = texto(b.apellido_paterno, 'Apellido paterno', 40, 'nombre', true, 2);
  const am      = texto(b.apellido_materno, 'Apellido materno', 40, 'nombre', false, 2);
  const nac     = fechaPasada(b.fecha_nacimiento, 'fecha de nacimiento');
  if (Number(nac.slice(0, 4)) < new Date().getFullYear() - 25)
    fail(400, 'La fecha de nacimiento no es válida para un niño del comedor (más de 25 años)');
  if (!CURSOS.includes(b.curso)) fail(400, 'Elige un curso de la lista');
  // RN1: un niño = un registro único (si existe, no se duplica)
  const [dup] = await pool.query(
    `SELECT id_nino FROM nino WHERE nombres = ? AND apellido_paterno = ?
       AND IFNULL(apellido_materno,'') = ? AND fecha_nacimiento = ?`,
    [nombres, ap, am || '', nac]);
  if (dup.length) fail(409, 'Ese niño ya está registrado (RN1)');
  try {
    const [r] = await pool.query(
      `INSERT INTO nino (id_usuario, nombres, apellido_paterno, apellido_materno, fecha_nacimiento, curso, fecha_registro)
       VALUES (?, ?, ?, ?, ?, ?, CURDATE())`,
      [req.user.id, nombres, ap, am, nac, b.curso]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ese niño ya está registrado (RN1)');
    throw e;
  }
}));

app.delete('/api/ninos/:id', auth('administrador'), wrap(async (req, res) => {
  const id = entero(req.params.id, 'El niño');
  const [r] = await pool.query('UPDATE nino SET activo = 0 WHERE id_nino = ?', [id]); // baja lógica
  if (!r.affectedRows) fail(404, 'Niño no encontrado');
  res.json({ ok: true });
}));

// =====================================================================
// 4. ASISTENCIA (RF2)
// =====================================================================
app.get('/api/asistencia', auth('encargado_asistencia'), wrap(async (req, res) => {
  const fecha = esFecha(req.query.fecha) ? req.query.fecha : null;
  const [rows] = await pool.query(
    `SELECT n.id_nino, CONCAT(n.nombres,' ',n.apellido_paterno,' ',IFNULL(n.apellido_materno,'')) AS nino,
            a.id_asistencia,
            IF(a.id_asistencia IS NULL, 0, EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)) AS pagada
     FROM nino n
     LEFT JOIN asistencia a ON a.id_nino = n.id_nino AND a.fecha = COALESCE(?, CURDATE())
     WHERE n.activo = 1 ORDER BY n.apellido_paterno, n.nombres`, [fecha]);
  res.json(rows);
}));

app.post('/api/asistencia', auth('encargado_asistencia'), wrap(async (req, res) => {
  const b = req.body || {};
  const idNino = entero(b.id_nino, 'El niño');
  const fecha = fechaPasada(b.fecha, 'fecha de asistencia');
  const [n] = await pool.query('SELECT activo FROM nino WHERE id_nino = ?', [idNino]);
  if (!n[0] || !n[0].activo) fail(404, 'Ese niño no está registrado o fue dado de baja');
  try {
    const [r] = await pool.query('INSERT INTO asistencia (id_nino, id_usuario, fecha) VALUES (?, ?, ?)',
      [idNino, req.user.id, fecha]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ese niño ya tiene asistencia en esa fecha');
    throw e;
  }
}));

app.delete('/api/asistencia/:id', auth('encargado_asistencia'), wrap(async (req, res) => {
  const id = entero(req.params.id, 'La asistencia');
  const [[c]] = await pool.query('SELECT COUNT(*) c FROM pago_asistencia WHERE id_asistencia = ?', [id]);
  if (c.c) fail(409, 'Esta asistencia ya tiene un pago asociado y no se puede quitar');
  await pool.query('DELETE FROM asistencia WHERE id_asistencia = ?', [id]);
  res.json({ ok: true });
}));

// =====================================================================
// 5. PAGOS (RF3)
// =====================================================================
app.get('/api/pendientes', auth('encargado_asistencia'), wrap(async (req, res) => {
  const [rows] = await pool.query(
    `SELECT n.id_nino, CONCAT(n.nombres,' ',n.apellido_paterno,' ',IFNULL(n.apellido_materno,'')) AS nino,
            a.id_asistencia, a.fecha
     FROM asistencia a JOIN nino n ON n.id_nino = a.id_nino
     WHERE ${SIN_PAGO} ORDER BY n.apellido_paterno, n.nombres, a.fecha`);
  res.json(rows);
}));

app.get('/api/pagos', auth('encargado_asistencia'), wrap(async (req, res) => {
  const [rows] = await pool.query(
    `SELECT p.id_pago, p.fecha_pago, p.monto, p.modalidad,
            CONCAT(n.nombres,' ',n.apellido_paterno) AS nino,
            CONCAT(u.nombres,' ',u.apellidos) AS cobrado_por,
            (SELECT COUNT(*) FROM pago_asistencia pa WHERE pa.id_pago = p.id_pago) AS asistencias
     FROM pago p JOIN nino n ON n.id_nino = p.id_nino JOIN usuario u ON u.id_usuario = p.id_usuario
     ORDER BY p.fecha_pago DESC, p.id_pago DESC LIMIT 100`);
  res.json(rows);
}));

app.post('/api/pagos', auth('encargado_asistencia'), wrap(async (req, res) => {
  const b = req.body || {};
  if (!['diario', 'semanal', 'mensual'].includes(b.modalidad)) fail(400, 'Modalidad de pago no válida');
  const idNino = entero(b.id_nino, 'El niño');
  if (!Array.isArray(b.asistencias) || !b.asistencias.length) fail(400, 'Selecciona al menos una asistencia');
  if (b.asistencias.length > 200) fail(400, 'Son demasiadas asistencias en un solo pago');
  const ids = [...new Set(b.asistencias.map(x => entero(x, 'Una de las asistencias')))];
  const id = await tx(async cn => {
    const [ok] = await cn.query(
      `SELECT a.id_asistencia FROM asistencia a WHERE a.id_nino = ? AND a.id_asistencia IN (?) AND ${SIN_PAGO}`,
      [idNino, ids]);
    if (ok.length !== ids.length) fail(409, 'Alguna asistencia ya fue cobrada o no pertenece a ese niño');
    const [p] = await cn.query(
      'INSERT INTO pago (id_nino, id_usuario, fecha_pago, monto, modalidad) VALUES (?, ?, CURDATE(), ?, ?)',
      [idNino, req.user.id, ids.length * CUOTA, b.modalidad]);
    await cn.query('INSERT INTO pago_asistencia (id_pago, id_asistencia, monto_aplicado) VALUES ?',
      [ids.map(i => [p.insertId, i, CUOTA])]);
    return p.insertId;
  });
  res.status(201).json({ ok: true, id, monto: ids.length * CUOTA });
}));

// =====================================================================
// 6. DONATIVOS E INVENTARIO (RF4, RF5)
// =====================================================================
app.get('/api/catalogos', auth(), wrap(async (req, res) => {
  const [categorias] = await pool.query('SELECT id_categoria, nombre FROM categoria ORDER BY nombre');
  const [unidades]   = await pool.query('SELECT id_unidad, nombre, abreviatura FROM unidad_medida ORDER BY nombre');
  const [donantes]   = await pool.query('SELECT id_donante, nombre, tipo FROM donante ORDER BY nombre');
  const [productos]  = await pool.query(
    `SELECT p.id_producto, p.nombre, p.perecedero, c.nombre AS categoria, u.abreviatura AS unidad
     FROM producto p JOIN categoria c ON c.id_categoria = p.id_categoria
     JOIN unidad_medida u ON u.id_unidad = p.id_unidad ORDER BY p.nombre`);
  res.json({ categorias, unidades, donantes, productos });
}));

app.post('/api/donantes', auth('encargado_inventario'), wrap(async (req, res) => {
  const b = req.body || {};
  const nombre = texto(b.nombre, 'Nombre', 80, 'texto', true, 2);
  if (!['empresa', 'comercio', 'parroquia', 'asociacion', 'persona'].includes(b.tipo)) fail(400, 'Elige el tipo de donante');
  const telefono = texto(b.telefono, 'Teléfono', 15, 'telefono', false, 6);
  try {
    const [r] = await pool.query('INSERT INTO donante (nombre, tipo, telefono) VALUES (?, ?, ?)', [nombre, b.tipo, telefono]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ya existe un donante con ese nombre');
    throw e;
  }
}));

app.post('/api/productos', auth('encargado_inventario'), wrap(async (req, res) => {
  const b = req.body || {};
  const nombre = texto(b.nombre, 'Nombre', 80, 'texto', true, 2);
  const idCat = entero(b.id_categoria, 'La categoría'), idUni = entero(b.id_unidad, 'La unidad');
  try {
    const [r] = await pool.query(
      'INSERT INTO producto (id_categoria, id_unidad, nombre, perecedero) VALUES (?, ?, ?, ?)',
      [idCat, idUni, nombre, b.perecedero === true || b.perecedero === 1 ? 1 : 0]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ya existe un producto con ese nombre');
    throw e;
  }
}));

app.get('/api/donaciones', auth('encargado_inventario'), wrap(async (req, res) => {
  const [rows] = await pool.query(
    `SELECT d.id_donacion, d.fecha_ingreso, d.observacion, dn.nombre AS donante,
            p.nombre AS producto, dd.cantidad, u.abreviatura AS unidad, dd.fecha_vencimiento,
            CONCAT(us.nombres,' ',us.apellidos) AS recibido_por
     FROM donacion d
     JOIN donante dn ON dn.id_donante = d.id_donante
     JOIN usuario us ON us.id_usuario = d.id_usuario
     JOIN detalle_donacion dd ON dd.id_donacion = d.id_donacion
     JOIN producto p ON p.id_producto = dd.id_producto
     JOIN unidad_medida u ON u.id_unidad = p.id_unidad
     ORDER BY d.fecha_ingreso DESC, d.id_donacion DESC, dd.id_detalle LIMIT 100`);
  res.json(rows);
}));

app.post('/api/donaciones', auth('encargado_inventario'), wrap(async (req, res) => {
  const b = req.body || {};
  const idDonante = entero(b.id_donante, 'El donante');
  if (!Array.isArray(b.lineas) || !b.lineas.length) fail(400, 'Agrega al menos un producto');
  if (b.lineas.length > 50) fail(400, 'Son demasiados productos en una sola donación (máximo 50)');
  const fechaIngreso = fechaPasada(b.fecha_ingreso, 'fecha de ingreso', false);
  const obs = texto(b.observacion, 'Observación', 150, 'texto', false);
  const lineas = b.lineas.map(l => {
    l = l || {};
    let venc = null;
    if (l.fecha_vencimiento != null && l.fecha_vencimiento !== '') {
      if (!esFecha(l.fecha_vencimiento)) fail(400, 'La fecha de vencimiento no es válida');
      venc = l.fecha_vencimiento;
    }
    return { id_producto: entero(l.id_producto, 'El producto'), cantidad: cantidad(l.cantidad, 'La cantidad de cada producto'), venc };
  });
  // RN6: un producto perecedero exige fecha de vencimiento (también se comprueba aquí, no solo en la pantalla)
  const idsProd = [...new Set(lineas.map(l => l.id_producto))];
  const [prods] = await pool.query('SELECT id_producto, nombre, perecedero FROM producto WHERE id_producto IN (?)', [idsProd]);
  if (prods.length !== idsProd.length) fail(400, 'Alguno de los productos no existe');
  for (const l of lineas) {
    const p = prods.find(x => x.id_producto === l.id_producto);
    if (p.perecedero && !l.venc) fail(400, `«${p.nombre}» es perecedero: indica su fecha de vencimiento (RN6)`);
  }
  const id = await tx(async cn => {
    const [d] = await cn.query(
      'INSERT INTO donacion (id_donante, id_usuario, fecha_ingreso, observacion) VALUES (?, ?, COALESCE(?, CURDATE()), ?)',
      [idDonante, req.user.id, fechaIngreso, obs]);
    await cn.query('INSERT INTO detalle_donacion (id_donacion, id_producto, cantidad, fecha_vencimiento) VALUES ?',
      [lineas.map(l => [d.insertId, l.id_producto, l.cantidad, l.venc])]);
    return d.insertId;
  });
  res.status(201).json({ ok: true, id });
}));

app.get('/api/existencias', auth('encargado_inventario'), wrap(async (req, res) => {
  const [rows] = await pool.query('SELECT * FROM vista_existencias ORDER BY fecha_vencimiento IS NULL, fecha_vencimiento');
  res.json(rows);
}));

app.get('/api/salidas', auth('encargado_inventario'), wrap(async (req, res) => {
  const [rows] = await pool.query(
    `SELECT s.id_salida, s.fecha_salida, s.cantidad, s.motivo, p.nombre AS producto, u.abreviatura AS unidad,
            CONCAT(us.nombres,' ',us.apellidos) AS registrado_por
     FROM salida_inventario s
     JOIN detalle_donacion dd ON dd.id_detalle = s.id_detalle
     JOIN producto p ON p.id_producto = dd.id_producto
     JOIN unidad_medida u ON u.id_unidad = p.id_unidad
     JOIN usuario us ON us.id_usuario = s.id_usuario
     ORDER BY s.fecha_salida DESC, s.id_salida DESC LIMIT 100`);
  res.json(rows);
}));

app.post('/api/salidas', auth('encargado_inventario'), wrap(async (req, res) => {
  const b = req.body || {};
  const idDetalle = entero(b.id_detalle, 'El lote');
  const c = cantidad(b.cantidad);
  if (!['consumo', 'vencido', 'merma'].includes(b.motivo)) fail(400, 'Motivo no válido');
  const fecha = fechaPasada(b.fecha_salida, 'fecha de salida', false);
  const id = await tx(async cn => {
    const [[lote]] = await cn.query('SELECT cantidad FROM detalle_donacion WHERE id_detalle = ? FOR UPDATE', [idDetalle]);
    if (!lote) fail(404, 'Lote no encontrado');
    const [[s]] = await cn.query('SELECT IFNULL(SUM(cantidad),0) t FROM salida_inventario WHERE id_detalle = ?', [idDetalle]);
    const disp = Math.round((Number(lote.cantidad) - Number(s.t)) * 100) / 100;
    if (c > disp + 1e-9) fail(409, `En ese lote solo quedan ${disp} disponibles`);
    const [r] = await cn.query(
      'INSERT INTO salida_inventario (id_detalle, id_usuario, fecha_salida, cantidad, motivo) VALUES (?, ?, COALESCE(?, CURDATE()), ?, ?)',
      [idDetalle, req.user.id, fecha, c, b.motivo]);
    return r.insertId;
  });
  res.status(201).json({ ok: true, id });
}));

// =====================================================================
// 7. REPORTES (solo datos generales: no se publican nombres de niños)
// =====================================================================
app.get('/api/reportes', auth('administrador'), wrap(async (req, res) => {
  for (const [k, et] of [['desde', 'Desde'], ['hasta', 'Hasta']])
    if (req.query[k] && !esFecha(req.query[k])) fail(400, `La fecha «${et}» no es válida`);
  const [[hoy]] = await pool.query('SELECT CURDATE() AS d, DATE_SUB(CURDATE(), INTERVAL 30 DAY) AS h30');
  const desde = esFecha(req.query.desde) ? req.query.desde : hoy.h30;
  const hasta = esFecha(req.query.hasta) ? req.query.hasta : hoy.d;
  if (desde > hasta) fail(400, 'La fecha «Desde» no puede ser posterior a «Hasta»');
  const [[ins]]  = await pool.query('SELECT COUNT(*) c FROM nino WHERE activo = 1');
  const [dias]   = await pool.query('SELECT fecha, COUNT(*) AS presentes FROM asistencia WHERE fecha BETWEEN ? AND ? GROUP BY fecha ORDER BY fecha', [desde, hasta]);
  const [[pag]]  = await pool.query('SELECT COUNT(*) n, IFNULL(SUM(monto),0) total FROM pago WHERE fecha_pago BETWEEN ? AND ?', [desde, hasta]);
  const [[don]]  = await pool.query('SELECT COUNT(*) n FROM donacion WHERE fecha_ingreso BETWEEN ? AND ?', [desde, hasta]);
  const [[ven]]  = await pool.query("SELECT COUNT(*) n FROM salida_inventario WHERE motivo = 'vencido' AND fecha_salida BETWEEN ? AND ?", [desde, hasta]);
  res.json({ desde, hasta, inscritos: ins.c, dias, pagos: pag.n, total_pagos: Number(pag.total), donaciones: don.n, salidas_vencido: ven.n });
}));

// =====================================================================
// 8. USUARIOS (RN8, solo administrador)
// =====================================================================
app.get('/api/usuarios', auth('administrador'), wrap(async (req, res) => {
  const [rows] = await pool.query('SELECT id_usuario, nombres, apellidos, nombre_usuario, rol, activo FROM usuario ORDER BY id_usuario');
  res.json(rows);
}));

app.post('/api/usuarios', auth('administrador'), wrap(async (req, res) => {
  const b = req.body || {};
  const nombres   = texto(b.nombres, 'Nombres', 60, 'nombre', true, 2);
  const apellidos = texto(b.apellidos, 'Apellidos', 80, 'nombre', true, 2);
  // CP-9: el usuario se valida estrictamente (letras, números, punto, guion): así no entran textos como ' OR '1'='1
  const usuario   = texto(b.nombre_usuario, 'Usuario', 30, 'usuario', true, 4);
  if (!['administrador', 'encargado_asistencia', 'encargado_inventario'].includes(b.rol)) fail(400, 'Elige el rol del usuario');
  if (typeof b.clave !== 'string' || b.clave.length < 6) fail(400, 'La contraseña debe tener al menos 6 caracteres');
  if (b.clave.length > 64) fail(400, 'La contraseña no puede tener más de 64 caracteres');
  try {
    const [r] = await pool.query(
      'INSERT INTO usuario (nombres, apellidos, nombre_usuario, contrasena_hash, rol) VALUES (?, ?, ?, ?, ?)',
      [nombres, apellidos, usuario, sha256(b.clave), b.rol]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ese nombre de usuario ya existe');
    throw e;
  }
}));

app.patch('/api/usuarios/:id', auth('administrador'), wrap(async (req, res) => {
  const id = entero(req.params.id, 'El usuario');
  if (typeof req.body?.activo !== 'boolean') fail(400, 'Indica si el usuario queda activo o inactivo');
  const activo = req.body.activo ? 1 : 0;
  if (id === req.user.id && !activo) fail(400, 'No puedes desactivar tu propio usuario');
  const [r] = await pool.query('UPDATE usuario SET activo = ? WHERE id_usuario = ?', [activo, id]);
  if (!r.affectedRows) fail(404, 'Usuario no encontrado');
  res.json({ ok: true });
}));

// ---------- rutas desconocidas y errores generales (siempre JSON, sin detalles internos) ----------
app.use('/api', (req, res) => res.status(404).json({ error: 'Ruta no encontrada' }));
app.use((err, req, res, next) => {
  if (err.type === 'entity.parse.failed') return res.status(400).json({ error: 'El formato de los datos enviados no es válido' });
  if (err.type === 'entity.too.large')    return res.status(413).json({ error: 'Los datos enviados son demasiado grandes' });
  console.error(err);
  res.status(500).json({ error: 'Ocurrió un error inesperado. Inténtalo de nuevo.' });
});
// Una falla no prevista en una consulta nunca debe apagar el servidor
process.on('unhandledRejection', err => console.error('Error no controlado (el servidor sigue encendido):', err));

// ---------- arranque ----------
// Comprueba la base al arrancar y explica los fallos típicos de XAMPP
async function verificarBD() {
  const host = process.env.DB_HOST || 'localhost';
  const puerto = Number(process.env.DB_PORT) || 3306;
  if (!process.env.JWT_SECRET)
    console.error('FALTA JWT_SECRET: no se encontró el archivo .env o está incompleto. El login fallará.');
  try {
    await pool.query('SELECT 1');
    console.log(`Base de datos OK: ${process.env.DB_NAME} en ${host}:${puerto}`);
  } catch (err) {
    const causas = {
      ECONNREFUSED:            `No se pudo conectar a MySQL en ${host}:${puerto}. Pulsa "Start" en MySQL dentro del panel de XAMPP y revisa que DB_PORT del .env sea el puerto que ahí aparece.`,
      ER_ACCESS_DENIED_ERROR:  'MySQL rechazó el usuario o la contraseña. XAMPP trae "root" SIN contraseña: deja la línea DB_PASSWORD= vacía en el .env.',
      ER_BAD_DB_ERROR:         `La base "${process.env.DB_NAME}" no existe. Importa BDProyectoIntegrador.sql en el MySQL de XAMPP (con DBeaver).`
    };
    console.error('ERROR DE BASE DE DATOS: ' + (causas[err.code] || err.message));
    console.error('(el servidor sigue encendido, pero la aplicación no podrá consultar datos hasta corregirlo)');
  }
}

const PORT = process.env.PORT || 3000;
const servidor = app.listen(PORT, () => {
  console.log(`Servidor listo en http://localhost:${PORT}`);
  verificarBD();
});
servidor.on('error', err => {
  if (err.code === 'EADDRINUSE')
    console.error(`El puerto ${PORT} ya está ocupado (¿hay otro servidor Node abierto?). Ciérralo o cambia PORT en el .env.`);
  else
    console.error(err);
  process.exit(1);
});

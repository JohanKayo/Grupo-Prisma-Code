// API del Comedor Infantil Santa Ana  ·  Express + mysql2 + MySQL (Workbench)
require('dotenv').config();
const express = require('express');
const mysql   = require('mysql2/promise');
const jwt     = require('jsonwebtoken');
const crypto  = require('crypto');
const path    = require('path');

const app = express();
app.use(express.json());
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
  dateStrings: true            // las fechas llegan como 'YYYY-MM-DD' (sin desfases de zona horaria)
});

// ---------- utilidades ----------
const sha256 = txt => crypto.createHash('sha256').update(txt).digest('hex');
const fail = (status, msg) => { const e = new Error(msg); e.status = status; throw e; };
const esFecha = s => /^\d{4}-\d{2}-\d{2}$/.test(s || '');

// Captura errores de cualquier ruta async y responde con JSON
const wrap = fn => (req, res) => fn(req, res).catch(err => {
  if (err.status)                    return res.status(err.status).json({ error: err.message });
  if (err.code === 'ER_DUP_ENTRY')   return res.status(409).json({ error: 'Ya existe un registro igual (dato duplicado)' });
  if (err.sqlState === '45000')      return res.status(400).json({ error: err.sqlMessage });
  console.error(err);
  res.status(500).json({ error: 'Error del servidor: ' + err.message });
});

// Ejecuta varias consultas como una sola operación (todo o nada)
async function tx(fn) {
  const cn = await pool.getConnection();
  try {
    await cn.beginTransaction();
    const r = await fn(cn);
    await cn.commit();
    return r;
  } catch (e) { await cn.rollback(); throw e; }
  finally { cn.release(); }
}

// Seguridad: token + roles (el administrador siempre tiene permiso)
function auth(...roles) {
  return (req, res, next) => {
    try {
      const token = (req.headers.authorization || '').replace('Bearer ', '');
      req.user = jwt.verify(token, process.env.JWT_SECRET);
    } catch { return res.status(401).json({ error: 'Sesión no válida' }); }
    if (roles.length && req.user.rol !== 'administrador' && !roles.includes(req.user.rol))
      return res.status(403).json({ error: 'No tienes permiso para esta acción' });
    next();
  };
}

// Asistencias que todavía no tienen ningún pago asociado
const SIN_PAGO = `NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)`;


// 1. SALUD Y LOGIN

app.get('/api/salud', wrap(async (req, res) => {
  await pool.query('SELECT 1');
  res.json({ ok: true, mensaje: 'Conectado a MySQL' });
}));

app.post('/api/login', wrap(async (req, res) => {
  const { usuario, clave } = req.body;
  const [rows] = await pool.query('SELECT * FROM usuario WHERE nombre_usuario = ? AND activo = 1', [usuario]);
  const u = rows[0];
  if (!u || u.contrasena_hash !== sha256(clave || ''))
    fail(401, 'Usuario o contraseña incorrectos');
  const token = jwt.sign({ id: u.id_usuario, usuario: u.nombre_usuario, rol: u.rol },
                         process.env.JWT_SECRET, { expiresIn: '8h' });
  res.json({ token, usuario: { nombres: `${u.nombres} ${u.apellidos}`.trim(), rol: u.rol } });
}));


// 2. PANEL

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


// 3. NIÑOS (RF1)

app.get('/api/ninos', auth(), wrap(async (req, res) => {
  const [rows] = await pool.query(
    `SELECT n.id_nino, n.nombres, n.apellido_paterno, n.apellido_materno, n.fecha_nacimiento, n.curso,
            (SELECT COUNT(*) FROM asistencia a WHERE a.id_nino = n.id_nino) AS asistencias
     FROM nino n WHERE n.activo = 1 ORDER BY n.apellido_paterno, n.nombres`);
  res.json(rows);
}));

app.post('/api/ninos', auth('encargado_asistencia'), wrap(async (req, res) => {
  const { nombres, apellido_paterno, apellido_materno, fecha_nacimiento, curso } = req.body;
  if (!nombres || !apellido_paterno || !esFecha(fecha_nacimiento) || !curso)
    fail(400, 'Completa nombres, apellido paterno, fecha de nacimiento y curso');
  // RN1: un niño = un registro único (si existe, no se duplica)
  const [dup] = await pool.query(
    `SELECT id_nino FROM nino WHERE nombres = ? AND apellido_paterno = ?
       AND IFNULL(apellido_materno,'') = ? AND fecha_nacimiento = ?`,
    [nombres.trim(), apellido_paterno.trim(), (apellido_materno || '').trim(), fecha_nacimiento]);
  if (dup.length) fail(409, 'Ese niño ya está registrado (RN1)');
  const [r] = await pool.query(
    `INSERT INTO nino (id_usuario, nombres, apellido_paterno, apellido_materno, fecha_nacimiento, curso, fecha_registro)
     VALUES (?, ?, ?, ?, ?, ?, CURDATE())`,
    [req.user.id, nombres.trim(), apellido_paterno.trim(), (apellido_materno || '').trim() || null, fecha_nacimiento, curso]);
  res.status(201).json({ ok: true, id: r.insertId });
}));

app.delete('/api/ninos/:id', auth('administrador'), wrap(async (req, res) => {
  await pool.query('UPDATE nino SET activo = 0 WHERE id_nino = ?', [req.params.id]); // baja lógica
  res.json({ ok: true });
}));


// 4. ASISTENCIA (RF2)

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
  const { id_nino, fecha } = req.body;
  if (!id_nino || !esFecha(fecha)) fail(400, 'Datos de asistencia incompletos');
  const [[f]] = await pool.query('SELECT (? <= CURDATE()) AS ok', [fecha]);
  if (!f.ok) fail(400, 'No se puede registrar asistencia en una fecha futura');
  try {
    const [r] = await pool.query('INSERT INTO asistencia (id_nino, id_usuario, fecha) VALUES (?, ?, ?)',
      [id_nino, req.user.id, fecha]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ese niño ya tiene asistencia en esa fecha');
    throw e;
  }
}));

app.delete('/api/asistencia/:id', auth('encargado_asistencia'), wrap(async (req, res) => {
  const [[c]] = await pool.query('SELECT COUNT(*) c FROM pago_asistencia WHERE id_asistencia = ?', [req.params.id]);
  if (c.c) fail(409, 'Esta asistencia ya tiene un pago asociado y no se puede quitar');
  await pool.query('DELETE FROM asistencia WHERE id_asistencia = ?', [req.params.id]);
  res.json({ ok: true });
}));


// 5. PAGOS (RF3)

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
  const { id_nino, modalidad, asistencias } = req.body;
  if (!['diario', 'semanal', 'mensual'].includes(modalidad)) fail(400, 'Modalidad de pago no válida');
  if (!id_nino || !Array.isArray(asistencias) || !asistencias.length) fail(400, 'Selecciona al menos una asistencia');
  const ids = [...new Set(asistencias.map(Number))];
  const id = await tx(async cn => {
    const [ok] = await cn.query(
      `SELECT a.id_asistencia FROM asistencia a WHERE a.id_nino = ? AND a.id_asistencia IN (?) AND ${SIN_PAGO}`,
      [id_nino, ids]);
    if (ok.length !== ids.length) fail(409, 'Alguna asistencia ya fue cobrada o no pertenece a ese niño');
    const [p] = await cn.query(
      'INSERT INTO pago (id_nino, id_usuario, fecha_pago, monto, modalidad) VALUES (?, ?, CURDATE(), ?, ?)',
      [id_nino, req.user.id, ids.length * CUOTA, modalidad]);
    await cn.query('INSERT INTO pago_asistencia (id_pago, id_asistencia, monto_aplicado) VALUES ?',
      [ids.map(i => [p.insertId, i, CUOTA])]);
    return p.insertId;
  });
  res.status(201).json({ ok: true, id, monto: ids.length * CUOTA });
}));


// 6. DONATIVOS E INVENTARIO (RF4, RF5)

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
  const { nombre, tipo, telefono } = req.body;
  if (!nombre || !['empresa', 'comercio', 'parroquia', 'asociacion', 'persona'].includes(tipo))
    fail(400, 'Completa el nombre y el tipo de donante');
  const [r] = await pool.query('INSERT INTO donante (nombre, tipo, telefono) VALUES (?, ?, ?)',
    [nombre.trim(), tipo, (telefono || '').trim() || null]);
  res.status(201).json({ ok: true, id: r.insertId });
}));

app.post('/api/productos', auth('encargado_inventario'), wrap(async (req, res) => {
  const { nombre, id_categoria, id_unidad, perecedero } = req.body;
  if (!nombre || !id_categoria || !id_unidad) fail(400, 'Completa nombre, categoría y unidad');
  const [r] = await pool.query(
    'INSERT INTO producto (id_categoria, id_unidad, nombre, perecedero) VALUES (?, ?, ?, ?)',
    [id_categoria, id_unidad, nombre.trim(), perecedero ? 1 : 0]);
  res.status(201).json({ ok: true, id: r.insertId });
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
  const { id_donante, fecha_ingreso, observacion, lineas } = req.body;
  if (!id_donante) fail(400, 'Elige el donante');
  if (!Array.isArray(lineas) || !lineas.length) fail(400, 'Agrega al menos un producto');
  for (const l of lineas)
    if (!l.id_producto || !(Number(l.cantidad) > 0)) fail(400, 'Cada producto necesita una cantidad mayor a 0');
  const id = await tx(async cn => {
    const [d] = await cn.query(
      'INSERT INTO donacion (id_donante, id_usuario, fecha_ingreso, observacion) VALUES (?, ?, COALESCE(?, CURDATE()), ?)',
      [id_donante, req.user.id, esFecha(fecha_ingreso) ? fecha_ingreso : null, (observacion || '').trim() || null]);
    await cn.query('INSERT INTO detalle_donacion (id_donacion, id_producto, cantidad, fecha_vencimiento) VALUES ?',
      [lineas.map(l => [d.insertId, l.id_producto, Number(l.cantidad), esFecha(l.fecha_vencimiento) ? l.fecha_vencimiento : null])]);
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
  const { id_detalle, cantidad, motivo, fecha_salida } = req.body;
  const c = Number(cantidad);
  if (!id_detalle || !(c > 0)) fail(400, 'Elige el lote y una cantidad mayor a 0');
  if (!['consumo', 'vencido', 'merma'].includes(motivo)) fail(400, 'Motivo no válido');
  const id = await tx(async cn => {
    const [[lote]] = await cn.query('SELECT cantidad FROM detalle_donacion WHERE id_detalle = ? FOR UPDATE', [id_detalle]);
    if (!lote) fail(404, 'Lote no encontrado');
    const [[s]] = await cn.query('SELECT IFNULL(SUM(cantidad),0) t FROM salida_inventario WHERE id_detalle = ?', [id_detalle]);
    const disp = Number(lote.cantidad) - Number(s.t);
    if (c > disp + 1e-9) fail(409, `En ese lote solo quedan ${disp} disponibles`);
    const [r] = await cn.query(
      'INSERT INTO salida_inventario (id_detalle, id_usuario, fecha_salida, cantidad, motivo) VALUES (?, ?, COALESCE(?, CURDATE()), ?, ?)',
      [id_detalle, req.user.id, esFecha(fecha_salida) ? fecha_salida : null, c, motivo]);
    return r.insertId;
  });
  res.status(201).json({ ok: true, id });
}));


// 7. REPORTES (solo datos generales: no se publican nombres de niños)

app.get('/api/reportes', auth('administrador'), wrap(async (req, res) => {
  const [[hoy]] = await pool.query('SELECT CURDATE() AS d, DATE_SUB(CURDATE(), INTERVAL 30 DAY) AS h30');
  const desde = esFecha(req.query.desde) ? req.query.desde : hoy.h30;
  const hasta = esFecha(req.query.hasta) ? req.query.hasta : hoy.d;
  const [[ins]]  = await pool.query('SELECT COUNT(*) c FROM nino WHERE activo = 1');
  const [dias]   = await pool.query('SELECT fecha, COUNT(*) AS presentes FROM asistencia WHERE fecha BETWEEN ? AND ? GROUP BY fecha ORDER BY fecha', [desde, hasta]);
  const [[pag]]  = await pool.query('SELECT COUNT(*) n, IFNULL(SUM(monto),0) total FROM pago WHERE fecha_pago BETWEEN ? AND ?', [desde, hasta]);
  const [[don]]  = await pool.query('SELECT COUNT(*) n FROM donacion WHERE fecha_ingreso BETWEEN ? AND ?', [desde, hasta]);
  const [[ven]]  = await pool.query("SELECT COUNT(*) n FROM salida_inventario WHERE motivo = 'vencido' AND fecha_salida BETWEEN ? AND ?", [desde, hasta]);
  res.json({ desde, hasta, inscritos: ins.c, dias, pagos: pag.n, total_pagos: Number(pag.total), donaciones: don.n, salidas_vencido: ven.n });
}));


// 8. USUARIOS (RN8, solo administrador)

app.get('/api/usuarios', auth('administrador'), wrap(async (req, res) => {
  const [rows] = await pool.query('SELECT id_usuario, nombres, apellidos, nombre_usuario, rol, activo FROM usuario ORDER BY id_usuario');
  res.json(rows);
}));

app.post('/api/usuarios', auth('administrador'), wrap(async (req, res) => {
  const { nombres, apellidos, nombre_usuario, clave, rol } = req.body;
  if (!nombres || !apellidos || !nombre_usuario || !['administrador', 'encargado_asistencia', 'encargado_inventario'].includes(rol))
    fail(400, 'Completa todos los datos del usuario');
  if (!clave || clave.length < 6) fail(400, 'La contraseña debe tener al menos 6 caracteres');
  try {
    const [r] = await pool.query(
      'INSERT INTO usuario (nombres, apellidos, nombre_usuario, contrasena_hash, rol) VALUES (?, ?, ?, ?, ?)',
      [nombres.trim(), apellidos.trim(), nombre_usuario.trim(), sha256(clave), rol]);
    res.status(201).json({ ok: true, id: r.insertId });
  } catch (e) {
    if (e.code === 'ER_DUP_ENTRY') fail(409, 'Ese nombre de usuario ya existe');
    throw e;
  }
}));

app.patch('/api/usuarios/:id', auth('administrador'), wrap(async (req, res) => {
  const activo = req.body.activo ? 1 : 0;
  if (Number(req.params.id) === req.user.id && !activo) fail(400, 'No puedes desactivar tu propio usuario');
  await pool.query('UPDATE usuario SET activo = ? WHERE id_usuario = ?', [activo, req.params.id]);
  res.json({ ok: true });
}));

// ---------- arranque ----------
const PORT = process.env.PORT || 3000;
app.listen(PORT, () => console.log(`Servidor listo en http://localhost:${PORT}`));
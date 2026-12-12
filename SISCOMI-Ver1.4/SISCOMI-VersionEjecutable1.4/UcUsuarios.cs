// ARCHIVO: UcUsuarios.cs
// La pestaña «Usuarios» (solo para el administrador): permite crear usuarios nuevos con su rol y activar o desactivar
// a los existentes.
// Cada persona debe tener su propio usuario; así se sabe quién hizo cada registro.
using System.Data;
using MySql.Data.MySqlClient;

namespace ComedorSantaAna;

// Pantalla del administrador para crear usuarios nuevos y activar o desactivar a los existentes.
public class UcUsuarios : UcBase
{
    readonly TextBox txtNombres = new TextBox();
    readonly TextBox txtApellidos = new TextBox();
    readonly TextBox txtUsuario = new TextBox();
    readonly TextBox txtClave = new TextBox { UseSystemPasswordChar = true };
    readonly ComboBox cmbRol = Ui.Combo();
    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla: lista de usuarios, formulario para crear uno y botón de activar / desactivar.
    public UcUsuarios()
    {
        cmbRol.Items.Add(new Item(Roles.Admin, "Administrador"));
        cmbRol.Items.Add(new Item(Roles.Asis, "Encargado de asistencia"));
        cmbRol.Items.Add(new Item(Roles.Inv, "Encargado de inventario"));
        cmbRol.SelectedIndex = 1;
        txtNombres.MaxLength = 60; txtApellidos.MaxLength = 80; txtUsuario.MaxLength = 30; txtClave.MaxLength = 64;

        grid.DataBindingComplete += (s, e) =>
        {
            if (grid.Columns.Contains("Id")) grid.Columns["Id"].Visible = false;
        };

        Controls.Add(grid);
        Controls.Add(Ui.Fila(Ui.Campo("", Ui.Btn("Activar / desactivar el usuario seleccionado", CambiarEstado))));
        Controls.Add(Ui.Fila(
            Ui.Campo("Nombres", txtNombres, 140),
            Ui.Campo("Apellidos", txtApellidos, 140),
            Ui.Campo("Usuario", txtUsuario, 120),
            Ui.Campo("Contraseña (mín. 8)", txtClave, 130),
            Ui.Campo("Rol", cmbRol, 170),
            Ui.Campo("", Ui.Btn("Crear usuario", Crear))));
        Controls.Add(Ui.Titulo("Usuarios"));
    }

    // Muestra todos los usuarios con su nombre, rol y si están activos.
    public override void Cargar() => Ui.Seguro(() =>
    {
        grid.DataSource = Db.Tabla(
            @"SELECT id_usuario AS Id, CONCAT(nombres, ' ', apellidos) AS Nombre, nombre_usuario AS Usuario,
                     CASE rol WHEN 'administrador' THEN 'Administrador' WHEN 'encargado_asistencia' THEN 'Encargado de asistencia' WHEN 'encargado_inventario' THEN 'Encargado de inventario' ELSE rol END AS Rol,
                     IF(activo = 1, 'Activo', 'Inactivo') AS Estado
              FROM usuario ORDER BY id_usuario");
    });

    // Botón «Crear usuario»: revisa los datos y guarda el usuario nuevo.
    void Crear()
    {
        string error = Validar.Nombre("Nombres", txtNombres.Text, 60)
                    ?? Validar.Nombre("Apellidos", txtApellidos.Text, 80)
                    ?? Validar.Usuario(txtUsuario.Text);
        if (error != null)
        {
            Ui.Error(error);
            return;
        }
        string errorClave = Seguridad.ValidarClave(txtClave.Text);
        if (errorClave != null)
        {
            Ui.Error(errorClave);
            return;
        }
        if (txtClave.Text.Length > 64)
        {
            Ui.Error("La contraseña no puede tener más de 64 caracteres.");
            return;
        }

        try
        {
            Db.Ejecutar(
                "INSERT INTO usuario (nombres, apellidos, nombre_usuario, contrasena_hash, rol) VALUES (@n, @a, @u, @h, @r)",
                ("@n", txtNombres.Text.Trim()), ("@a", txtApellidos.Text.Trim()), ("@u", txtUsuario.Text.Trim()),
                ("@h", Seguridad.Sha256(txtClave.Text)), ("@r", ((Item)cmbRol.SelectedItem).Id));
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            Ui.Error("Ese nombre de usuario ya existe.");
            return;
        }

        txtNombres.Clear(); txtApellidos.Clear(); txtUsuario.Clear(); txtClave.Clear();
        Ui.Info("Usuario creado.");
        Cargar();
    }

    // Botón «Activar / desactivar»: cambia el estado del usuario seleccionado. Un usuario inactivo ya no puede
    // ingresar.
    void CambiarEstado()
    {
        if (grid.CurrentRow == null) { Ui.Error("Selecciona un usuario de la lista."); return; }
        int id = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
        bool estabaActivo = grid.CurrentRow.Cells["Estado"].Value.ToString() == "Activo";

        if (id == Sesion.Id && estabaActivo)
        {
            Ui.Error("No puedes desactivar tu propio usuario.");
            return;
        }
        Db.Ejecutar("UPDATE usuario SET activo = @a WHERE id_usuario = @id", ("@a", estabaActivo ? 0 : 1), ("@id", id));
        Cargar();
    }
}

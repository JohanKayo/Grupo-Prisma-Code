using System.Data;
using MySql.Data.MySqlClient;

namespace ComedorSantaAna;

public class UcUsuarios : UcBase
{
    readonly TextBox txtNombres = new TextBox();
    readonly TextBox txtApellidos = new TextBox();
    readonly TextBox txtUsuario = new TextBox();
    readonly TextBox txtClave = new TextBox { UseSystemPasswordChar = true };
    readonly ComboBox cmbRol = Ui.Combo();
    readonly DataGridView grid = Ui.Grid();

    public UcUsuarios()
    {
        cmbRol.Items.Add(new Item(Roles.Admin, "Administrador"));
        cmbRol.Items.Add(new Item(Roles.Asis, "Encargado de asistencia"));
        cmbRol.Items.Add(new Item(Roles.Inv, "Encargado de inventario"));
        cmbRol.SelectedIndex = 1;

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
            Ui.Campo("Contraseña (mín. 6)", txtClave, 130),
            Ui.Campo("Rol", cmbRol, 170),
            Ui.Campo("", Ui.Btn("Crear usuario", Crear))));
        Controls.Add(Ui.Titulo("Usuarios"));
    }

    public override void Cargar() => Ui.Seguro(() =>
    {
        grid.DataSource = Db.Tabla(
            @"SELECT id_usuario AS Id, CONCAT(nombres, ' ', apellidos) AS Nombre, nombre_usuario AS Usuario,
                     rol AS Rol, IF(activo = 1, 'Activo', 'Inactivo') AS Estado
              FROM usuario ORDER BY id_usuario");
    });

    void Crear()
    {
        if (txtNombres.Text.Trim() == "" || txtApellidos.Text.Trim() == "" || txtUsuario.Text.Trim() == "")
        {
            Ui.Error("Completa nombres, apellidos y usuario.");
            return;
        }
        if (txtClave.Text.Length < 6)
        {
            Ui.Error("La contraseña debe tener al menos 6 caracteres.");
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
